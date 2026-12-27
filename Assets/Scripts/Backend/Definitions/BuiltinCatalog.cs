using System.Collections.Generic;
using UnityEngine;

namespace Incremental.Backend.Definitions
{
    /// <summary>
    /// Catálogo mínimo en memoria si no hay asset asignado.
    /// </summary>
    public static class BuiltinCatalog
    {
        public static AmazorraCatalog Create()
        {
            var scrapBasic = CreateScrap("scrap_basic", "Chatarra básica", 0, 1d, 3d, 1f, 1d, 1, 1f, 0.55f, 1f, 5f);
            var scrapRust = CreateScrap("scrap_rust", "Chatarra oxidada", 2, 2d, 5d, 1.2f, 2d, 1, 0.6f, 0.4f, 1.15f, 6f);

            var biomes = new[]
            {
                CreateBiome(0, "Orilla del Amazonas", 0d, scrapBasic),
                CreateBiome(1, "Matorral seco", 25d, scrapBasic),
                CreateBiome(2, "Cañón de chatarra", 80d, scrapRust),
            };

            var tools = new[]
            {
                CreateTool(ToolId.CleanHands, "Manos limpias",
                    "Hoyo, semilla, cierre y riego a mano.", 1.4f, false, false, 0f, 0d, 0),
                CreateTool(ToolId.Shovel, "Pala",
                    "Más rápida que las manos.", 0.9f, false, false, 0f, 25d, 0),
                CreateTool(ToolId.SeedShovel, "Pala semillera",
                    "Carga semillas y elimina el paso de plantarlas a mano.", 0.7f, true, false, 0f, 80d, 0),
                CreateTool(ToolId.ForesterMachine, "Máquina forestadora",
                    "Hoyo, semilla, cierre y riego en un solo ciclo.", 0f, true, true, 2.2f, 250d, 0),
            };

            var trees = new[]
            {
                CreateTree("ceiba_joven", "Ceiba joven", "ceiba_joven", 0, 1f, 2f, 20f, 0.25f, 5d, 2f),
                CreateTree("ipe_amarillo", "Ipê amarillo", "ipe_amarillo", 0, 1.2f, 3f, 35f, 0.25f, 12d, 2.4f),
                CreateTree("castana", "Castaña de Brasil", "castana", 0, 1.5f, 4f, 50f, 0.25f, 20d, 2.8f),
            };

            var seeds = new[]
            {
                CreateSeed("ceiba_joven", "Semilla de ceiba joven", "ceiba_joven", 0, 3d, 1d, 3, 30, 2f),
                CreateSeed("ipe_amarillo", "Semilla de ipê amarillo", "ipe_amarillo", 0, 8d, 2d, 2, 20, 2.4f),
                CreateSeed("castana", "Semilla de castaña", "castana", 0, 12d, 3d, 1, 12, 2.8f),
            };

            var parts = CreateRobotParts();
            var robots = CreateRobots();

            var shop = new List<ShopItemDefinition>
            {
                CreateShopTool("buy_shovel", "Comprar pala", ToolId.Shovel, 25d, 0),
                CreateShopTool("buy_seed_shovel", "Comprar pala semillera", ToolId.SeedShovel, 80d, 0),
                CreateShopTool("buy_forester", "Comprar máquina forestadora", ToolId.ForesterMachine, 250d, 0),
                CreateShopSeed("buy_seed_ceiba", "Semillas de ceiba joven", "ceiba_joven", 3d, 0, 3),
                CreateShopSeed("buy_seed_ipe", "Semillas de ipê amarillo", "ipe_amarillo", 8d, 0, 2),
                CreateShopSeed("buy_seed_castana", "Semillas de castaña", "castana", 12d, 0, 1),
                CreateShopBio("buy_biogen", "Generador bioeléctrico", 500d, 0),
            };

            foreach (var part in parts)
            {
                if (part.Tier <= 1) continue;
                var item = ScriptableObject.CreateInstance<ShopItemDefinition>();
                item.name = "buy_" + part.Id;
                item.ApplyUnlockOrRobot(
                    "buy_" + part.Id,
                    "Comprar " + part.DisplayName,
                    ShopItemKind.RobotPart,
                    part.ShopCostScrap,
                    part.UnlockBiomeIndex,
                    part.Id);
                shop.Add(item);
            }

            var helperItem = ScriptableObject.CreateInstance<ShopItemDefinition>();
            helperItem.name = "buy_helper_cleaner";
            helperItem.ApplyUnlockOrRobot(
                "buy_helper_cleaner",
                "Desbloquear robot limpiador",
                ShopItemKind.Unlock,
                35d,
                0,
                grantedUnlockId: "helper_cleaner");
            shop.Add(helperItem);

            var planterItem = ScriptableObject.CreateInstance<ShopItemDefinition>();
            planterItem.name = "buy_helper_planter";
            planterItem.ApplyUnlockOrRobot(
                "buy_helper_planter",
                "Desbloquear robot plantador",
                ShopItemKind.Unlock,
                45d,
                0,
                grantedUnlockId: "helper_planter");
            shop.Add(planterItem);

            var trashSpawn = ScriptableObject.CreateInstance<TrashSpawnSettings>();
            trashSpawn.name = "BuiltinTrashSpawn";
            trashSpawn.ApplyRuntime(3, 6, 2, 5, 1, 4, 0.55f, 2.4f, 0.85f, 45f);

            var stations = ScriptableObject.CreateInstance<StationSettings>();
            stations.name = "BuiltinStations";
            stations.ApplyRuntime(2f, 40d, 4, 1d, 20d, 35d, 25f, 0d, 2.5f, 1f, 8f);

            var catalog = ScriptableObject.CreateInstance<AmazorraCatalog>();
            catalog.ApplyRuntime(
                tools,
                trees,
                seeds,
                new[] { scrapBasic, scrapRust },
                biomes,
                shop.ToArray(),
                parts,
                robots,
                trashSpawn,
                stations);
            catalog.name = "BuiltinAmazorraCatalog";
            return catalog;
        }

        private static RobotPartDefinition[] CreateRobotParts()
        {
            var list = new List<RobotPartDefinition>();
            list.Add(CreateArm("right_arm_mk1", "Brazo derecho Mk1", RobotSlot.RightArm, 1, 5f, 1f, 1, 1f, 1f, true, "right_arm_mk2", 0d, 0d, 12d));
            list.Add(CreateArm("right_arm_mk2", "Brazo derecho Mk2", RobotSlot.RightArm, 2, 3.6f, 0.8f, 1, 1.6f, 0.8f, false, "right_arm_mk3", 18d, 14d, 22d));
            list.Add(CreateArm("right_arm_mk3", "Brazo derecho Mk3", RobotSlot.RightArm, 3, 2.4f, 0.6f, 2, 2.4f, 0.6f, false, null, 36d, 28d, 0d));
            list.Add(CreateArm("left_arm_mk1", "Brazo izquierdo Mk1", RobotSlot.LeftArm, 1, 5f, 1f, 1, 1f, 1f, true, "left_arm_mk2", 0d, 0d, 12d));
            list.Add(CreateArm("left_arm_mk2", "Brazo izquierdo Mk2", RobotSlot.LeftArm, 2, 4.2f, 0.7f, 2, 1.4f, 0.8f, false, "left_arm_mk3", 18d, 14d, 22d));
            list.Add(CreateArm("left_arm_mk3", "Brazo izquierdo Mk3", RobotSlot.LeftArm, 3, 3.4f, 0.45f, 3, 2f, 0.6f, false, null, 36d, 28d, 0d));

            list.Add(CreateChest("chest_mk1", "Batería Mk1", 1, 100f, 10f, 25f, true, "chest_mk2", 0d, 0d, 14d));
            list.Add(CreateChest("chest_mk2", "Batería Mk2", 2, 150f, 16f, 40f, false, "chest_mk3", 20d, 16d, 24d));
            list.Add(CreateChest("chest_mk3", "Batería Mk3", 3, 220f, 24f, 60f, false, null, 40d, 32d, 0d));

            list.Add(CreateHead("head_mk1", "Cabeza oxígeno Mk1", 1, 0.05f, 1f, true, "head_mk2", 0d, 0d, 14d));
            list.Add(CreateHead("head_mk2", "Cabeza oxígeno Mk2", 2, 0.12f, 1.25f, false, "head_mk3", 20d, 16d, 24d));
            list.Add(CreateHead("head_mk3", "Cabeza oxígeno Mk3", 3, 0.22f, 1.6f, false, null, 40d, 32d, 0d));

            list.Add(CreateLegs("legs_mk1", "Piernas Mk1", 1, 5f, true, "legs_mk2", 0d, 0d, 12d));
            list.Add(CreateLegs("legs_mk2", "Piernas Mk2", 2, 6.5f, false, "legs_mk3", 16d, 12d, 20d));
            list.Add(CreateLegs("legs_mk3", "Piernas Mk3", 3, 8.2f, false, null, 32d, 24d, 0d));

            list.Add(CreateInventory("inventory_mk1", "Inventario Mk1", 1, 10, 20, true, "inventory_mk2", 0d, 0d, 12d));
            list.Add(CreateInventory("inventory_mk2", "Inventario Mk2", 2, 18, 36, false, "inventory_mk3", 16d, 12d, 20d));
            list.Add(CreateInventory("inventory_mk3", "Inventario Mk3", 3, 28, 56, false, null, 32d, 24d, 0d));

            list.Add(CreateRefiner("portable_refiner_mk1", "Refinador portátil Mk1", 1, 4, 4f, 1, true, "portable_refiner_mk2", 0d, 0d, 14d));
            list.Add(CreateRefiner("portable_refiner_mk2", "Refinador portátil Mk2", 2, 7, 2.8f, 1, false, "portable_refiner_mk3", 22d, 18d, 26d));
            list.Add(CreateRefiner("portable_refiner_mk3", "Refinador portátil Mk3", 3, 10, 1.8f, 2, false, null, 42d, 34d, 0d));

            list.Add(CreateSeedBelt("seed_belt_mk1", "Cinturón de semillas Mk1", 1, 10, 1f, true, "seed_belt_mk2", 0d, 0d, 12d));
            list.Add(CreateSeedBelt("seed_belt_mk2", "Cinturón de semillas Mk2", 2, 20, 1.35f, false, "seed_belt_mk3", 16d, 12d, 20d));
            list.Add(CreateSeedBelt("seed_belt_mk3", "Cinturón de semillas Mk3", 3, 36, 1.8f, false, null, 32d, 24d, 0d));
            return list.ToArray();
        }

        private static RobotDefinition[] CreateRobots()
        {
            var player = ScriptableObject.CreateInstance<RobotDefinition>();
            player.name = "player_chassis";
            player.ApplyRuntime("player_chassis", "Robot del jugador",
                "Chasis principal. Todas las mejoras acortan el tiempo para terminar.",
                true, 0, true, 0d, 0d, 4f, 0, 0, 0f);

            var cleaner = ScriptableObject.CreateInstance<RobotDefinition>();
            cleaner.name = "helper_cleaner";
            cleaner.ApplyRuntime("helper_cleaner", "Robot limpiador",
                "Ayudante que recoge y refina chatarra.",
                false, 0, false, 35d, 40d, 3.5f, 2, 0, 0.03f);

            var planter = ScriptableObject.CreateInstance<RobotDefinition>();
            planter.name = "helper_planter";
            planter.ApplyRuntime("helper_planter", "Robot plantador",
                "Ayudante que planta semillas y acelera la reforestación.",
                false, 0, false, 45d, 50d, 4f, 0, 1, 0.05f);

            return new[] { player, cleaner, planter };
        }

        private static RobotPartDefinition CreateArm(
            string id, string name, RobotSlot slot, int tier,
            float dig, float pickupCadence, int pickupAmount,
            float damage, float cadence, bool unlocked, string nextId,
            double shop, double craft, double upgrade)
        {
            var part = CreatePartBase(id, name, slot, tier, unlocked, nextId, shop, craft, upgrade);
            part.ApplyArmStats(dig, pickupCadence, pickupAmount, damage, cadence, 10f, 0.75f, 1);
            return part;
        }

        private static RobotPartDefinition CreateChest(
            string id, string name, int tier, float capacity, float regen, float recharge,
            bool unlocked, string nextId, double shop, double craft, double upgrade)
        {
            var part = CreatePartBase(id, name, RobotSlot.Chest, tier, unlocked, nextId, shop, craft, upgrade);
            part.ApplyChestStats(capacity, regen, recharge);
            return part;
        }

        private static RobotPartDefinition CreateHead(
            string id, string name, int tier, float oxygen, float treeMul,
            bool unlocked, string nextId, double shop, double craft, double upgrade)
        {
            var part = CreatePartBase(id, name, RobotSlot.Head, tier, unlocked, nextId, shop, craft, upgrade);
            part.ApplyHeadStats(oxygen, treeMul);
            return part;
        }

        private static RobotPartDefinition CreateLegs(
            string id, string name, int tier, float speed,
            bool unlocked, string nextId, double shop, double craft, double upgrade)
        {
            var part = CreatePartBase(id, name, RobotSlot.Legs, tier, unlocked, nextId, shop, craft, upgrade);
            part.ApplyLegStats(speed);
            return part;
        }

        private static RobotPartDefinition CreateInventory(
            string id, string name, int tier, int trash, int materials,
            bool unlocked, string nextId, double shop, double craft, double upgrade)
        {
            var part = CreatePartBase(id, name, RobotSlot.Inventory, tier, unlocked, nextId, shop, craft, upgrade);
            part.ApplyInventoryStats(trash, materials);
            return part;
        }

        private static RobotPartDefinition CreateRefiner(
            string id, string name, int tier, int batch, float duration, int yield,
            bool unlocked, string nextId, double shop, double craft, double upgrade)
        {
            var part = CreatePartBase(id, name, RobotSlot.PortableRefiner, tier, unlocked, nextId, shop, craft, upgrade);
            part.ApplyRefinerStats(batch, duration, yield);
            return part;
        }

        private static RobotPartDefinition CreateSeedBelt(
            string id, string name, int tier, int capacity, float plantMul,
            bool unlocked, string nextId, double shop, double craft, double upgrade)
        {
            var part = CreatePartBase(id, name, RobotSlot.SeedBelt, tier, unlocked, nextId, shop, craft, upgrade);
            part.ApplySeedBeltStats(capacity, plantMul);
            return part;
        }

        private static RobotPartDefinition CreatePartBase(
            string id, string name, RobotSlot slot, int tier, bool unlocked, string nextId,
            double shop, double craft, double upgrade)
        {
            var part = ScriptableObject.CreateInstance<RobotPartDefinition>();
            part.name = id;
            part.ApplyRuntime(
                id, name, "Mejora para terminar más rápido.", slot, tier, 0, unlocked,
                shop, craft, upgrade, nextId);
            return part;
        }

        private static ToolDefinition CreateTool(
            ToolId id, string name, string desc, float step, bool skipSeed, bool allInOne,
            float allInOneDuration, double cost, int unlock)
        {
            var t = ScriptableObject.CreateInstance<ToolDefinition>();
            t.name = id.ToString();
            t.ApplyRuntime(id, name, desc, step, skipSeed, allInOne, allInOneDuration, cost, unlock);
            return t;
        }

        private static TreeDefinition CreateTree(
            string id, string name, string seedId, int biome, float size, float oxygen,
            float growth, float growingFactor, double cost, float plantDuration)
        {
            var t = ScriptableObject.CreateInstance<TreeDefinition>();
            t.name = id;
            t.ApplyRuntime(id, name, seedId, biome, size, oxygen, growth, growingFactor, cost, plantDuration);
            return t;
        }

        private static SeedDefinition CreateSeed(
            string id, string name, string treeId, int biome, double cost, double sell,
            int purchaseCount, int stack, float plantDuration)
        {
            var s = ScriptableObject.CreateInstance<SeedDefinition>();
            s.name = id;
            s.ApplyRuntime(id, name, treeId, biome, cost, sell, purchaseCount, stack, plantDuration);
            return s;
        }

        private static ScrapDefinition CreateScrap(
            string id, string name, int unlock, double min, double max, float duration,
            double sell, int scrapYield, float weight, float buried, float scale, float dig)
        {
            var s = ScriptableObject.CreateInstance<ScrapDefinition>();
            s.name = id;
            s.ApplyRuntime(id, name, unlock, min, max, duration, sell, scrapYield, weight, buried, scale, dig);
            return s;
        }

        private static BiomeDefinition CreateBiome(int index, string name, double oxygen, ScrapDefinition scrap)
        {
            var b = ScriptableObject.CreateInstance<BiomeDefinition>();
            b.name = $"biome_{index}";
            b.ApplyRuntime(index, name, oxygen, scrap);
            return b;
        }

        private static ShopItemDefinition CreateShopTool(string id, string name, ToolId tool, double cost, int biome)
        {
            var i = ScriptableObject.CreateInstance<ShopItemDefinition>();
            i.name = id;
            i.ApplyRuntime(id, name, ShopItemKind.Tool, cost, biome, tool);
            return i;
        }

        private static ShopItemDefinition CreateShopSeed(
            string id, string name, string treeId, double cost, int biome, int count)
        {
            var i = ScriptableObject.CreateInstance<ShopItemDefinition>();
            i.name = id;
            i.ApplyRuntime(id, name, ShopItemKind.Seed, cost, biome, treeId: treeId, seedCount: count);
            return i;
        }

        private static ShopItemDefinition CreateShopBio(string id, string name, double cost, int biome)
        {
            var i = ScriptableObject.CreateInstance<ShopItemDefinition>();
            i.name = id;
            i.ApplyRuntime(id, name, ShopItemKind.Machine, cost, biome, bioGen: true);
            return i;
        }
    }
}
