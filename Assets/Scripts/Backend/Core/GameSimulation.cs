using System;
using System.Collections.Generic;
using Incremental.Backend.Api;
using Incremental.Backend.Definitions;
using Incremental.Backend.Planting;
using Incremental.Backend.Player;
using Incremental.Backend.Session;
using Incremental.Backend.World;
using UnityEngine;

namespace Incremental.Backend.Core
{
    /// <summary>
    /// Simulación host-authoritative de Forestation Amazorra.
    /// </summary>
    public sealed class GameSimulation : IGameApi
    {
        private readonly AmazorraCatalog catalog;
        private readonly Dictionary<string, TreeDefinition> treesById = new();
        private readonly Dictionary<string, ToolDefinition> toolsById = new();
        private readonly Dictionary<ToolId, ToolDefinition> toolsByEnum = new();
        private readonly Dictionary<string, ScrapDefinition> scrapsById = new();
        private readonly Dictionary<string, ShopItemDefinition> shopById = new();
        private readonly Dictionary<string, SeedDefinition> seedsById = new();
        private readonly Dictionary<string, RobotPartDefinition> partsById = new();
        private readonly Dictionary<string, RobotDefinition> robotsById = new();
        private readonly List<BiomeDefinition> biomesSorted = new();

        private readonly WorldState world = new();
        private readonly List<PlayerState> players = new();
        private readonly List<IPlayerView> playerViews = new();
        private readonly WorldView worldView;
        private readonly System.Random rng = new();

        private LobbyState lobby = LobbyState.Inactive();
        private PlayerId localPlayerId = new(0);

        public IWorldView World => worldView;
        public IPlayerView LocalPlayer => GetPlayerView(localPlayerId);
        public ILobbyView Lobby => lobby;
        public IReadOnlyList<IPlayerView> Players => playerViews;
        public AmazorraCatalog Catalog => catalog;
        public bool IsHost => lobby.IsHost;

        public event Action StateChanged;
        public event Action LobbyChanged;

        public GameSimulation(AmazorraCatalog catalog)
        {
            this.catalog = catalog != null ? catalog : BuiltinCatalog.Create();
            worldView = new WorldView(world);
            IndexCatalog();
        }

        public void BootstrapLocalHost(string displayName = "Jugador")
        {
            CreateLobby(displayName);
            EnsureStarterSeeds(players[0]);
            RaiseChanged();
        }

        public void LoadOrStartFresh(string displayName = "Jugador")
        {
            if (SaveSystem.TryLoad(out var data))
            {
                CreateLobby(displayName);
                ApplySave(data);
            }
            else
            {
                BootstrapLocalHost(displayName);
                return;
            }

            RaiseChanged();
        }

        public void Tick(double deltaSeconds)
        {
            if (deltaSeconds <= 0d) return;
            var dt = (float)deltaSeconds;
            var dirty = false;

            foreach (var player in players)
                dirty |= TickPlayerJobs(player, dt);

            dirty |= TickTreeGrowth(dt);
            dirty |= TickRobotSystems(dt);
            dirty |= TickBioElectric(dt);
            dirty |= UpdateBiomeUnlocks();
            if (dirty) RaiseChanged();
        }

        public bool CreateLobby(string hostDisplayName = "Host")
        {
            players.Clear();
            playerViews.Clear();
            world.Trees.Clear();
            world.HighestUnlockedBiomeIndex = 0;
            world.TotalOxygen = 0d;
            world.TotalTreesPlanted = 0d;
            world.BioElectricEnergy = 0d;
            world.BioElectricGeneratorOwned = false;

            var host = CreatePlayer(new PlayerId(0), hostDisplayName);
            players.Add(host);
            playerViews.Add(new PlayerView(host));
            localPlayerId = host.Id;

            lobby = LobbyState.HostLobby(host.Id, host.DisplayName);
            LobbyChanged?.Invoke();
            RaiseChanged();
            return true;
        }

        public bool LeaveLobby()
        {
            Persist();
            lobby = LobbyState.Inactive();
            players.Clear();
            playerViews.Clear();
            LobbyChanged?.Invoke();
            RaiseChanged();
            return true;
        }

        /// <summary>Usado por la capa de red para unir un cliente al host.</summary>
        public PlayerId TryAddPlayer(string displayName)
        {
            if (players.Count >= SessionConfig.MaxPlayers) return PlayerId.Invalid;

            var id = new PlayerId(NextFreePlayerSlot());
            if (!id.IsValid) return PlayerId.Invalid;

            var player = CreatePlayer(id, displayName);
            EnsureStarterSeeds(player);
            players.Add(player);
            playerViews.Add(new PlayerView(player));
            lobby.AddPlayer(id, displayName);
            LobbyChanged?.Invoke();
            RaiseChanged();
            return id;
        }

        public bool RemovePlayer(PlayerId id)
        {
            var idx = players.FindIndex(p => p.Id == id);
            if (idx < 0) return false;
            players.RemoveAt(idx);
            playerViews.RemoveAt(idx);
            lobby.RemovePlayer(id);
            LobbyChanged?.Invoke();
            RaiseChanged();
            return true;
        }

        public bool TryCleanScrap(PlayerId playerId)
        {
            var player = FindPlayer(playerId);
            if (player == null) return false;
            if (player.ActivePlanting is { IsActive: true }) return false;
            if (player.ActiveClean is { IsActive: true }) return false;

            var scrap = GetActiveScrap();
            if (scrap == null) return false;

            player.ActiveClean = ScrapCleanJob.Start(scrap);
            var rightArm = GetPart(player, RobotSlot.RightArm);
            if (rightArm != null && rightArm.DigDurationSeconds > 0f)
                player.ActiveClean.Duration = Math.Min(player.ActiveClean.Duration, rightArm.DigDurationSeconds);
            RaiseChanged();
            return true;
        }

        public bool TryStartPlant(PlayerId playerId, string treeDefId, float worldX, float worldZ)
        {
            var player = FindPlayer(playerId);
            if (player == null) return false;
            if (player.ActivePlanting is { IsActive: true }) return false;
            if (player.ActiveClean is { IsActive: true }) return false;
            if (!treesById.TryGetValue(treeDefId, out var treeDef)) return false;
            if (treeDef.BiomeIndex > world.HighestUnlockedBiomeIndex) return false;
            if (!toolsByEnum.TryGetValue(player.EquippedTool, out var tool)) return false;
            if (!player.OwnsTool(tool.ToolId)) return false;

            var seedBelt = GetPart(player, RobotSlot.SeedBelt);
            var seedCapacity = seedBelt != null ? seedBelt.SeedCapacity : int.MaxValue;
            if (player.GetSeedCount(treeDefId) > seedCapacity) return false;
            if (!player.TryConsumeSeed(treeDefId)) return false;

            player.ActivePlanting = PlantingJob.Start(treeDefId, worldX, worldZ, tool);
            var plantMultiplier = seedBelt != null ? Math.Max(0.1f, seedBelt.PlantSpeedMultiplier) : 1f;
            player.ActivePlanting.StepDuration /= plantMultiplier;
            RaiseChanged();
            return true;
        }

        public bool TryBuy(PlayerId playerId, string shopItemId)
        {
            var player = FindPlayer(playerId);
            if (player == null) return false;
            if (!shopById.TryGetValue(shopItemId, out var item)) return false;
            if (item.UnlockBiomeIndex > world.HighestUnlockedBiomeIndex) return false;
            if (!TrySpend(player, item.CostScrap)) return false;

            switch (item.Kind)
            {
                case ShopItemKind.Tool:
                    player.GrantTool(item.GrantsTool);
                    break;
                case ShopItemKind.Seed:
                    player.AddSeeds(
                        string.IsNullOrEmpty(item.GrantsTreeId) ? item.Id : item.GrantsTreeId,
                        Math.Max(1, item.GrantsSeedCount));
                    break;
                case ShopItemKind.Machine:
                    if (item.GrantsBioElectricGenerator)
                    {
                        player.HasBioElectricGenerator = true;
                        world.BioElectricGeneratorOwned = true;
                    }
                    break;
                case ShopItemKind.RobotPart:
                    if (string.IsNullOrEmpty(item.GrantsPartId) ||
                        !partsById.TryGetValue(item.GrantsPartId, out var boughtPart))
                    {
                        Refund(player, item.CostScrap);
                        return false;
                    }
                    player.GrantPart(boughtPart.Id);
                    player.Unlock(boughtPart.Id);
                    break;
                case ShopItemKind.Robot:
                    if (!string.IsNullOrEmpty(item.GrantsRobotId))
                        player.Unlock(item.GrantsRobotId);
                    break;
                case ShopItemKind.Unlock:
                    player.Unlock(string.IsNullOrEmpty(item.UnlockId) ? item.Id : item.UnlockId);
                    break;
            }

            RaiseChanged();
            return true;
        }

        public bool TryEquipTool(PlayerId playerId, ToolId toolId)
        {
            var player = FindPlayer(playerId);
            if (player == null || !player.OwnsTool(toolId)) return false;
            player.EquippedTool = toolId;
            RaiseChanged();
            return true;
        }

        public bool TryRefineScrap(PlayerId playerId, string scrapId)
        {
            var player = FindPlayer(playerId);
            if (player == null) return false;
            if (!scrapsById.TryGetValue(scrapId, out _)) return false;
            if (player.Scrap < 5d) return false;

            // Refinado básico: 5 chatarra → 1 mineral del tipo de chatarra.
            player.Scrap -= 5d;
            player.AddMineral($"mineral_{scrapId}", 1d);
            RaiseChanged();
            return true;
        }

        public bool TrySellScrap(PlayerId playerId, double amount)
        {
            var player = FindPlayer(playerId);
            if (player == null || amount <= 0d || player.Scrap < amount) return false;

            var scrap = GetActiveScrap();
            var unitPrice = scrap != null ? scrap.SellPrice : 1d;
            var multiplier = catalog.Stations != null ? catalog.Stations.ScrapSellMultiplier : 1d;
            player.Scrap -= amount;
            player.Credits += amount * Math.Max(0d, unitPrice) * Math.Max(0d, multiplier);
            RaiseChanged();
            return true;
        }

        public bool TryUnlock(PlayerId playerId, string unlockId)
        {
            var player = FindPlayer(playerId);
            if (player == null || string.IsNullOrEmpty(unlockId)) return false;
            if (player.IsUnlocked(unlockId)) return true;

            var cost = catalog.Stations != null ? catalog.Stations.UnlockPartCostScrap : 20d;
            if (robotsById.ContainsKey(unlockId) && catalog.Stations != null)
                cost = catalog.Stations.UnlockRobotCostScrap;
            if (!TrySpend(player, cost)) return false;

            player.Unlock(unlockId);
            RaiseChanged();
            return true;
        }

        public bool TryCraftPart(PlayerId playerId, string partId)
        {
            var player = FindPlayer(playerId);
            if (player == null || !partsById.TryGetValue(partId, out var part)) return false;
            if (part.UnlockBiomeIndex > world.HighestUnlockedBiomeIndex) return false;
            if (!part.UnlockedByDefault && !player.IsUnlocked(part.Id)) return false;
            if (player.OwnsPart(part.Id)) return true;
            if (!TrySpend(player, part.CraftCostScrap)) return false;
            player.GrantPart(part.Id);
            RaiseChanged();
            return true;
        }

        public bool TryEquipPart(PlayerId playerId, RobotSlot slot, string partId)
        {
            var player = FindPlayer(playerId);
            if (player == null || !partsById.TryGetValue(partId, out var part)) return false;
            if (part.Slot != slot || !player.OwnsPart(partId)) return false;

            player.Robot.SetPartId(slot, partId);
            if (slot == RobotSlot.Chest)
                player.Robot.Battery = Math.Min(player.Robot.Battery, part.BatteryCapacity);
            RaiseChanged();
            return true;
        }

        public bool TryUpgradePart(PlayerId playerId, RobotSlot slot)
        {
            var player = FindPlayer(playerId);
            var current = GetPart(player, slot);
            if (player == null || current == null || string.IsNullOrEmpty(current.NextTierPartId))
                return false;
            if (!partsById.TryGetValue(current.NextTierPartId, out var next)) return false;

            var multiplier = catalog.Stations != null ? catalog.Stations.UpgradeCostMultiplier : 1f;
            var cost = current.UpgradeCostScrap * Math.Max(0.1f, multiplier);
            if (!TrySpend(player, cost)) return false;

            player.GrantPart(next.Id);
            player.Unlock(next.Id);
            player.Robot.SetPartId(slot, next.Id);
            RaiseChanged();
            return true;
        }

        public bool TryRecharge(PlayerId playerId, float deltaSeconds)
        {
            var player = FindPlayer(playerId);
            var chest = GetPart(player, RobotSlot.Chest);
            if (player == null || chest == null || deltaSeconds <= 0f) return false;

            var rate = catalog.Stations != null
                ? Math.Max(chest.RechargePerSecond, catalog.Stations.RechargePerSecond)
                : chest.RechargePerSecond;
            player.Robot.Battery = Math.Min(chest.BatteryCapacity, player.Robot.Battery + rate * deltaSeconds);
            RaiseChanged();
            return true;
        }

        public bool TryBuildHelperRobot(PlayerId playerId, string robotId)
        {
            var player = FindPlayer(playerId);
            if (player == null || !robotsById.TryGetValue(robotId, out var robot)) return false;
            if (robot.IsPlayerChassis) return false;
            if (!robot.UnlockedByDefault && !player.IsUnlocked(robot.Id)) return false;

            var maxHelpers = catalog.Stations != null ? catalog.Stations.MaxHelperRobots : 4;
            if (player.HelperRobots.Count >= maxHelpers) return false;

            var cost = catalog.Stations != null
                ? Math.Max(robot.BuildCostScrap, catalog.Stations.HelperRobotBuildCostScrap)
                : robot.BuildCostScrap;
            if (!TrySpend(player, cost)) return false;

            player.HelperRobots.Add(new ConstructedRobotState
            {
                InstanceId = Guid.NewGuid().ToString("N"),
                DefinitionId = robot.Id,
                Loadout = RobotLoadout.FromDefinition(robot)
            });
            RaiseChanged();
            return true;
        }

        public bool TryEquipHelperPart(
            PlayerId playerId,
            string helperInstanceId,
            RobotSlot slot,
            string partId)
        {
            var player = FindPlayer(playerId);
            if (player == null || !partsById.TryGetValue(partId, out var part) || part.Slot != slot)
                return false;
            if (!player.OwnsPart(partId)) return false;

            var helper = player.HelperRobots.Find(r => r.InstanceId == helperInstanceId);
            if (helper == null) return false;

            helper.Loadout.SetPartId(slot, partId);
            RaiseChanged();
            return true;
        }

        public void ResetProgress()
        {
            SaveSystem.Delete();
            var name = players.Count > 0 ? players[0].DisplayName : "Jugador";
            CreateLobby(name);
            EnsureStarterSeeds(players[0]);
            RaiseChanged();
        }

        public void Persist()
        {
            var data = new AmazorraSaveData
            {
                world = new WorldSaveData
                {
                    highestUnlockedBiomeIndex = world.HighestUnlockedBiomeIndex,
                    totalOxygen = world.TotalOxygen,
                    totalTreesPlanted = world.TotalTreesPlanted,
                    bioElectricEnergy = world.BioElectricEnergy,
                    bioElectricGeneratorOwned = world.BioElectricGeneratorOwned,
                    robotOxygen = world.RobotOxygen,
                    trees = new List<PlantedTree>(world.Trees)
                }
            };

            foreach (var p in players)
            {
                var save = new PlayerSaveData
                {
                    id = p.Id.Value,
                    displayName = p.DisplayName,
                    scrap = p.Scrap,
                    credits = p.Credits,
                    equippedTool = (int)p.EquippedTool,
                    hasBioElectricGenerator = p.HasBioElectricGenerator,
                    robot = ToSave(p.Robot)
                };

                foreach (var partId in p.OwnedPartIds)
                    save.ownedPartIds.Add(partId);
                foreach (var unlockId in p.UnlockedIds)
                    save.unlockedIds.Add(unlockId);
                foreach (var helper in p.HelperRobots)
                {
                    save.helperRobots.Add(new ConstructedRobotSave
                    {
                        instanceId = helper.InstanceId,
                        definitionId = helper.DefinitionId,
                        loadout = ToSave(helper.Loadout),
                        workElapsed = helper.WorkElapsed
                    });
                }

                foreach (var kv in p.Minerals)
                    save.minerals.Add(new StringDoubleEntry { key = kv.Key, value = kv.Value });
                foreach (var kv in p.Seeds)
                    save.seeds.Add(new StringIntEntry { key = kv.Key, value = kv.Value });
                foreach (var tool in p.OwnedTools)
                    save.ownedTools.Add((int)tool);

                data.players.Add(save);
            }

            SaveSystem.Save(data);
        }

        private bool TickPlayerJobs(PlayerState player, float dt)
        {
            var dirty = false;

            if (player.ActiveClean is { IsActive: true })
            {
                dirty = true;
                if (player.ActiveClean.Tick(dt))
                {
                    if (scrapsById.TryGetValue(player.ActiveClean.ScrapDefId, out var scrap))
                    {
                        var yield = Lerp(scrap.CleanYieldMin, scrap.CleanYieldMax, rng.NextDouble());
                        player.Scrap += yield;
                    }
                    player.ActiveClean = null;
                }
            }

            if (player.ActivePlanting is { IsActive: true })
            {
                dirty = true;
                if (!toolsByEnum.TryGetValue(player.ActivePlanting.ToolUsed, out var tool))
                {
                    player.ActivePlanting = null;
                    return true;
                }

                if (player.ActivePlanting.Tick(dt, tool))
                {
                    CompletePlant(player, player.ActivePlanting);
                    player.ActivePlanting = null;
                }
            }

            return dirty;
        }

        private void CompletePlant(PlayerState player, PlantingJob job)
        {
            if (!treesById.TryGetValue(job.TreeDefId, out var def)) return;
            var planted = PlantedTree.Create(def, player.Id.Value, job.WorldX, job.WorldZ);
            world.Trees.Add(planted);
            world.TotalTreesPlanted += 1d;
            world.RecalculateOxygen();
        }

        private bool TickTreeGrowth(float dt)
        {
            if (world.Trees.Count == 0) return false;

            var matured = false;
            var growing = false;
            foreach (var tree in world.Trees)
            {
                if (!treesById.TryGetValue(tree.TreeDefId, out var def)) continue;
                if (tree.Stage == TreeGrowthStage.Growing) growing = true;
                if (tree.TickGrowth(dt, def.GrowthSeconds))
                    matured = true;
            }

            if (matured || growing)
                world.RecalculateOxygen();

            return matured || growing;
        }

        private bool TickRobotSystems(float dt)
        {
            var dirty = false;
            foreach (var player in players)
            {
                EnsureStarterLoadout(player);
                var chest = GetPart(player, RobotSlot.Chest);
                if (chest != null && player.Robot.Battery < chest.BatteryCapacity)
                {
                    player.Robot.Battery = Math.Min(
                        chest.BatteryCapacity,
                        player.Robot.Battery + chest.BatteryRegenPerSecond * dt);
                    dirty = true;
                }

                var head = GetPart(player, RobotSlot.Head);
                if (head != null && head.OxygenPerSecond > 0f)
                {
                    world.RobotOxygen += head.OxygenPerSecond * dt;
                    dirty = true;
                }

                foreach (var helper in player.HelperRobots)
                {
                    if (!robotsById.TryGetValue(helper.DefinitionId, out var def)) continue;
                    helper.WorkElapsed += dt;
                    world.RobotOxygen += def.HelperOxygenPerSecond * dt;
                    dirty = true;
                    if (helper.WorkElapsed < def.HelperWorkIntervalSeconds) continue;

                    helper.WorkElapsed = 0f;
                    if (def.HelperTrashPerCycle > 0)
                        player.Scrap += def.HelperTrashPerCycle;
                    if (def.HelperTreesPerCycle > 0)
                    {
                        world.TotalTreesPlanted += def.HelperTreesPerCycle;
                    }
                }
            }

            if (dirty)
                world.RecalculateOxygen();
            return dirty;
        }

        private static bool TrySpend(PlayerState player, double cost)
        {
            if (player == null || cost <= 0d) return player != null;
            if (player.Credits >= cost)
            {
                player.Credits -= cost;
                return true;
            }

            if (player.Scrap >= cost)
            {
                player.Scrap -= cost;
                return true;
            }

            return false;
        }

        private static void Refund(PlayerState player, double cost)
        {
            if (player == null || cost <= 0d) return;
            player.Credits += cost;
        }

        private RobotPartDefinition GetPart(PlayerState player, RobotSlot slot)
        {
            if (player?.Robot == null) return null;
            partsById.TryGetValue(player.Robot.GetPartId(slot) ?? string.Empty, out var part);
            return part;
        }

        private static RobotLoadoutSave ToSave(RobotLoadout loadout)
        {
            loadout ??= new RobotLoadout();
            return new RobotLoadoutSave
            {
                chassisId = loadout.ChassisId,
                rightArmId = loadout.RightArmId,
                leftArmId = loadout.LeftArmId,
                chestId = loadout.ChestId,
                headId = loadout.HeadId,
                legsId = loadout.LegsId,
                inventoryId = loadout.InventoryId,
                portableRefinerId = loadout.PortableRefinerId,
                seedBeltId = loadout.SeedBeltId,
                battery = loadout.Battery
            };
        }

        private static RobotLoadout FromSave(RobotLoadoutSave save)
        {
            if (save == null) return new RobotLoadout();
            return new RobotLoadout
            {
                ChassisId = string.IsNullOrEmpty(save.chassisId) ? "player_chassis" : save.chassisId,
                RightArmId = save.rightArmId,
                LeftArmId = save.leftArmId,
                ChestId = save.chestId,
                HeadId = save.headId,
                LegsId = save.legsId,
                InventoryId = save.inventoryId,
                PortableRefinerId = save.portableRefinerId,
                SeedBeltId = save.seedBeltId,
                Battery = save.battery
            };
        }

        private bool TickBioElectric(float dt)
        {
            if (!world.BioElectricGeneratorOwned || world.TotalOxygen <= 0d) return false;
            world.BioElectricEnergy += world.TotalOxygen * 0.01d * dt;
            return true;
        }

        private bool UpdateBiomeUnlocks()
        {
            var changed = false;
            foreach (var biome in biomesSorted)
            {
                if (biome.Index <= world.HighestUnlockedBiomeIndex) continue;
                if (world.TotalOxygen < biome.OxygenRequiredToEnter) continue;
                world.HighestUnlockedBiomeIndex = biome.Index;
                changed = true;
            }
            return changed;
        }

        private ScrapDefinition GetActiveScrap()
        {
            ScrapDefinition best = null;
            foreach (var scrap in scrapsById.Values)
            {
                if (scrap.UnlockBiomeIndex > world.HighestUnlockedBiomeIndex) continue;
                if (best == null || scrap.UnlockBiomeIndex > best.UnlockBiomeIndex)
                    best = scrap;
            }
            return best;
        }

        private void IndexCatalog()
        {
            treesById.Clear();
            toolsById.Clear();
            toolsByEnum.Clear();
            scrapsById.Clear();
            shopById.Clear();
            seedsById.Clear();
            partsById.Clear();
            robotsById.Clear();
            biomesSorted.Clear();

            if (catalog.Trees != null)
            {
                foreach (var t in catalog.Trees)
                {
                    if (t == null) continue;
                    treesById[t.Id] = t;
                }
            }

            if (catalog.Tools != null)
            {
                foreach (var t in catalog.Tools)
                {
                    if (t == null) continue;
                    toolsById[t.name] = t;
                    toolsByEnum[t.ToolId] = t;
                }
            }

            if (catalog.Scraps != null)
            {
                foreach (var s in catalog.Scraps)
                {
                    if (s == null) continue;
                    scrapsById[s.Id] = s;
                }
            }

            if (catalog.ShopItems != null)
            {
                foreach (var i in catalog.ShopItems)
                {
                    if (i == null) continue;
                    shopById[i.Id] = i;
                }
            }

            if (catalog.Seeds != null)
            {
                foreach (var s in catalog.Seeds)
                {
                    if (s == null) continue;
                    seedsById[s.Id] = s;
                }
            }

            if (catalog.RobotParts != null)
            {
                foreach (var p in catalog.RobotParts)
                {
                    if (p == null) continue;
                    partsById[p.Id] = p;
                }
            }

            if (catalog.Robots != null)
            {
                foreach (var r in catalog.Robots)
                {
                    if (r == null) continue;
                    robotsById[r.Id] = r;
                }
            }

            if (catalog.Biomes != null)
            {
                foreach (var b in catalog.Biomes)
                {
                    if (b == null) continue;
                    biomesSorted.Add(b);
                }
                biomesSorted.Sort((a, b) => a.Index.CompareTo(b.Index));
            }
        }

        private static PlayerState CreatePlayer(PlayerId id, string displayName)
        {
            return new PlayerState
            {
                Id = id,
                DisplayName = string.IsNullOrWhiteSpace(displayName) ? $"Jugador {id.Value}" : displayName,
                Scrap = 0d,
                EquippedTool = ToolId.CleanHands,
                OwnedTools = new HashSet<ToolId> { ToolId.CleanHands }
            };
        }

        private void EnsureStarterSeeds(PlayerState player)
        {
            EnsureStarterLoadout(player);
            if (player.GetSeedCount("ceiba_joven") > 0) return;
            player.AddSeeds("ceiba_joven", 5);
        }

        private void EnsureStarterLoadout(PlayerState player)
        {
            if (player.Robot == null)
                player.Robot = new RobotLoadout();

            var chassis = CatalogLookup.FindPlayerChassis(catalog);
            if (chassis != null && string.IsNullOrEmpty(player.Robot.ChassisId))
                player.Robot = RobotLoadout.FromDefinition(chassis);
            else if (chassis != null && player.Robot.ChassisId == "player_chassis" &&
                     string.IsNullOrEmpty(player.Robot.RightArmId))
                player.Robot = RobotLoadout.FromDefinition(chassis);

            if (chassis != null)
            {
                player.Robot.ChassisId = chassis.Id;
                for (var i = 0; i < RobotSlotNames.Count; i++)
                {
                    var slot = (RobotSlot)i;
                    var partId = player.Robot.GetPartId(slot);
                    if (string.IsNullOrEmpty(partId))
                        partId = chassis.GetDefaultPartId(slot);
                    player.Robot.SetPartId(slot, partId);
                    player.GrantPart(partId);
                    player.Unlock(partId);
                }
            }

            var chest = GetPart(player, RobotSlot.Chest);
            if (chest != null && player.Robot.Battery <= 0f)
                player.Robot.Battery = chest.BatteryCapacity;
        }

        private void ApplySave(AmazorraSaveData data)
        {
            if (data.world != null)
            {
                world.HighestUnlockedBiomeIndex = data.world.highestUnlockedBiomeIndex;
                world.TotalOxygen = data.world.totalOxygen;
                world.TotalTreesPlanted = data.world.totalTreesPlanted;
                world.BioElectricEnergy = data.world.bioElectricEnergy;
                world.BioElectricGeneratorOwned = data.world.bioElectricGeneratorOwned;
                world.RobotOxygen = data.world.robotOxygen;
                world.Trees = data.world.trees ?? new List<PlantedTree>();
            }

            if (data.players == null || data.players.Count == 0) return;

            players.Clear();
            playerViews.Clear();
            lobby = LobbyState.HostLobby(new PlayerId(data.players[0].id), data.players[0].displayName);

            foreach (var save in data.players)
            {
                var p = CreatePlayer(new PlayerId(save.id), save.displayName);
                p.Scrap = save.scrap;
                p.Credits = save.credits;
                p.EquippedTool = (ToolId)save.equippedTool;
                p.HasBioElectricGenerator = save.hasBioElectricGenerator;
                p.Robot = FromSave(save.robot);
                EnsureStarterLoadout(p);
                if (save.ownedPartIds != null)
                {
                    foreach (var partId in save.ownedPartIds)
                        p.GrantPart(partId);
                }
                if (save.unlockedIds != null)
                {
                    foreach (var unlockId in save.unlockedIds)
                        p.Unlock(unlockId);
                }
                p.HelperRobots.Clear();
                if (save.helperRobots != null)
                {
                    foreach (var helper in save.helperRobots)
                    {
                        p.HelperRobots.Add(new ConstructedRobotState
                        {
                            InstanceId = helper.instanceId,
                            DefinitionId = helper.definitionId,
                            Loadout = FromSave(helper.loadout),
                            WorkElapsed = helper.workElapsed
                        });
                    }
                }
                p.OwnedTools.Clear();
                if (save.ownedTools != null)
                {
                    foreach (var t in save.ownedTools)
                        p.OwnedTools.Add((ToolId)t);
                }
                if (p.OwnedTools.Count == 0) p.OwnedTools.Add(ToolId.CleanHands);

                if (save.seeds != null)
                {
                    foreach (var s in save.seeds)
                        p.Seeds[s.key] = s.value;
                }

                if (save.minerals != null)
                {
                    foreach (var m in save.minerals)
                        p.Minerals[m.key] = m.value;
                }

                players.Add(p);
                playerViews.Add(new PlayerView(p));
                if (save.id != 0) lobby.AddPlayer(p.Id, p.DisplayName);
            }

            localPlayerId = players[0].Id;
            EnsureStarterSeeds(players[0]);
        }

        private PlayerState FindPlayer(PlayerId id) => players.Find(p => p.Id == id);

        private IPlayerView GetPlayerView(PlayerId id)
        {
            foreach (var v in playerViews)
                if (v.Id == id) return v;
            return playerViews.Count > 0 ? playerViews[0] : null;
        }

        private int NextFreePlayerSlot()
        {
            for (var i = 0; i < SessionConfig.MaxPlayers; i++)
            {
                if (players.Exists(p => p.Id.Value == i)) continue;
                return i;
            }
            return -1;
        }

        private static double Lerp(double a, double b, double t) => a + (b - a) * t;

        private void RaiseChanged() => StateChanged?.Invoke();
    }
}
