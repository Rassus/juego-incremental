using UnityEngine;

namespace Incremental.Backend.Definitions
{
    [CreateAssetMenu(fileName = "Tree", menuName = "Amazorra/Backend/Tree")]
    public class TreeDefinition : ScriptableObject
    {
        [SerializeField] private string id = "tree";
        [SerializeField] private string displayName = "Árbol";
        [SerializeField] private string seedId = "ceiba_joven";
        [SerializeField] private int biomeIndex;
        [SerializeField] private float size = 1f;
        [SerializeField] private float oxygenArea = 1f;
        [SerializeField] private float growthSeconds = 30f;
        [SerializeField, Range(0f, 1f)] private float growingOxygenFactor = 0.25f;
        [SerializeField] private double shopSeedCostScrap = 5d;
        [SerializeField, Min(0.1f)] private float plantDurationSeconds = 2f;

        public string Id => string.IsNullOrEmpty(id) ? name : id;
        public string DisplayName => displayName;
        public string SeedId => string.IsNullOrEmpty(seedId) ? Id : seedId;
        public int BiomeIndex => biomeIndex;
        public float Size => size;
        public float OxygenArea => oxygenArea;
        public float GrowthSeconds => growthSeconds;
        public float GrowingOxygenFactor => growingOxygenFactor;
        public double ShopSeedCostScrap => shopSeedCostScrap;
        public float PlantDurationSeconds => plantDurationSeconds;

        public void ApplyRuntime(
            string treeId,
            string name,
            int biome,
            float treeSize,
            float oxygen,
            float growth,
            double seedCost)
        {
            ApplyRuntime(treeId, name, treeId, biome, treeSize, oxygen, growth, 0.25f, seedCost, 2f);
        }

        public void ApplyRuntime(
            string treeId,
            string name,
            string linkedSeedId,
            int biome,
            float treeSize,
            float oxygen,
            float growth,
            float growingFactor,
            double seedCost,
            float plantDuration)
        {
            id = treeId;
            displayName = name;
            seedId = linkedSeedId;
            biomeIndex = biome;
            size = treeSize;
            oxygenArea = oxygen;
            growthSeconds = growth;
            growingOxygenFactor = growingFactor;
            shopSeedCostScrap = seedCost;
            plantDurationSeconds = plantDuration;
        }
    }
}
