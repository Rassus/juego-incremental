using System;
using System.Collections.Generic;
using Incremental.Backend.Definitions;
using Incremental.Backend.Planting;
using Incremental.Backend.Session;

namespace Incremental.Backend.Player
{
    [Serializable]
    public class PlayerState
    {
        public PlayerId Id;
        public string DisplayName = "Jugador";
        public double Scrap;
        public double Credits;
        public Dictionary<string, double> Minerals = new();
        public Dictionary<string, int> Seeds = new();
        public HashSet<ToolId> OwnedTools = new() { ToolId.CleanHands };
        public ToolId EquippedTool = ToolId.CleanHands;
        public bool HasBioElectricGenerator;
        public PlantingJob ActivePlanting;
        public ScrapCleanJob ActiveClean;
        public RobotLoadout Robot = new();
        public HashSet<string> OwnedPartIds = new();
        public HashSet<string> UnlockedIds = new();
        public List<ConstructedRobotState> HelperRobots = new();

        public int GetSeedCount(string treeId)
        {
            if (string.IsNullOrEmpty(treeId)) return 0;
            return Seeds.TryGetValue(treeId, out var n) ? n : 0;
        }

        public void AddSeeds(string treeId, int count)
        {
            if (string.IsNullOrEmpty(treeId) || count <= 0) return;
            Seeds.TryGetValue(treeId, out var n);
            Seeds[treeId] = n + count;
        }

        public bool TryConsumeSeed(string treeId)
        {
            if (!Seeds.TryGetValue(treeId, out var n) || n <= 0) return false;
            n--;
            if (n <= 0) Seeds.Remove(treeId);
            else Seeds[treeId] = n;
            return true;
        }

        public bool OwnsTool(ToolId tool) => OwnedTools.Contains(tool);

        public void GrantTool(ToolId tool) => OwnedTools.Add(tool);

        public bool OwnsPart(string partId) =>
            !string.IsNullOrEmpty(partId) && OwnedPartIds.Contains(partId);

        public void GrantPart(string partId)
        {
            if (!string.IsNullOrEmpty(partId))
                OwnedPartIds.Add(partId);
        }

        public bool IsUnlocked(string unlockId) =>
            !string.IsNullOrEmpty(unlockId) && UnlockedIds.Contains(unlockId);

        public void Unlock(string unlockId)
        {
            if (!string.IsNullOrEmpty(unlockId))
                UnlockedIds.Add(unlockId);
        }

        public void AddMineral(string mineralId, double amount)
        {
            if (string.IsNullOrEmpty(mineralId) || amount <= 0d) return;
            Minerals.TryGetValue(mineralId, out var n);
            Minerals[mineralId] = n + amount;
        }
    }
}
