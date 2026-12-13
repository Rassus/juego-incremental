using UnityEngine;

namespace Incremental.Backend.Definitions
{
    [CreateAssetMenu(fileName = "Tree", menuName = "Amazorra/Backend/Tree")]
    public class TreeDefinition : ScriptableObject
    {
        [SerializeField] private string id = "tree";
        [SerializeField] private string displayName = "Árbol";
        [SerializeField] private int biomeIndex;
        [SerializeField] private float size = 1f;
        [SerializeField] private float oxygenArea = 1f;
        [SerializeField] private float growthSeconds = 30f;
        [SerializeField] private double shopSeedCostScrap = 5d;

        public string Id => string.IsNullOrEmpty(id) ? name : id;
        public string DisplayName => displayName;
        public int BiomeIndex => biomeIndex;
        public float Size => size;
        public float OxygenArea => oxygenArea;
        public float GrowthSeconds => growthSeconds;
        public double ShopSeedCostScrap => shopSeedCostScrap;

        public void ApplyRuntime(
            string treeId,
            string name,
            int biome,
            float treeSize,
            float oxygen,
            float growth,
            double seedCost)
        {
            id = treeId;
            displayName = name;
            biomeIndex = biome;
            size = treeSize;
            oxygenArea = oxygen;
            growthSeconds = growth;
            shopSeedCostScrap = seedCost;
        }
    }
}
