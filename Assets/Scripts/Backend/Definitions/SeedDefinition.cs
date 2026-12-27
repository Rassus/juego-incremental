using UnityEngine;

namespace Incremental.Backend.Definitions
{
    [CreateAssetMenu(fileName = "Seed", menuName = "Amazorra/Backend/Seed")]
    public class SeedDefinition : ScriptableObject
    {
        [SerializeField] private string id = "seed";
        [SerializeField] private string displayName = "Semilla";
        [SerializeField] private string treeId = "ceiba_joven";
        [SerializeField] private int unlockBiomeIndex;
        [SerializeField] private double shopCostScrap = 3d;
        [SerializeField] private double sellValueScrap = 1d;
        [SerializeField, Min(1)] private int seedsPerPurchase = 3;
        [SerializeField, Min(1)] private int maxStack = 30;
        [SerializeField, Min(0.1f)] private float plantDurationSeconds = 2f;

        public string Id => string.IsNullOrEmpty(id) ? name : id;
        public string DisplayName => displayName;
        public string TreeId => treeId;
        public int UnlockBiomeIndex => unlockBiomeIndex;
        public double ShopCostScrap => shopCostScrap;
        public double SellValueScrap => sellValueScrap;
        public int SeedsPerPurchase => seedsPerPurchase;
        public int MaxStack => maxStack;
        public float PlantDurationSeconds => plantDurationSeconds;

        public void ApplyRuntime(
            string seedId,
            string name,
            string linkedTreeId,
            int unlockBiome,
            double cost,
            double sellValue,
            int purchaseCount,
            int stack,
            float plantDuration)
        {
            id = seedId;
            displayName = name;
            treeId = linkedTreeId;
            unlockBiomeIndex = unlockBiome;
            shopCostScrap = cost;
            sellValueScrap = sellValue;
            seedsPerPurchase = purchaseCount;
            maxStack = stack;
            plantDurationSeconds = plantDuration;
        }
    }
}
