using UnityEngine;

namespace Incremental.Backend.Definitions
{
    [CreateAssetMenu(fileName = "AmazorraCatalog", menuName = "Amazorra/Backend/Catalog")]
    public class AmazorraCatalog : ScriptableObject
    {
        [SerializeField] private ToolDefinition[] tools;
        [SerializeField] private TreeDefinition[] trees;
        [SerializeField] private ScrapDefinition[] scraps;
        [SerializeField] private BiomeDefinition[] biomes;
        [SerializeField] private ShopItemDefinition[] shopItems;

        public ToolDefinition[] Tools => tools;
        public TreeDefinition[] Trees => trees;
        public ScrapDefinition[] Scraps => scraps;
        public BiomeDefinition[] Biomes => biomes;
        public ShopItemDefinition[] ShopItems => shopItems;

        public void ApplyRuntime(
            ToolDefinition[] toolDefs,
            TreeDefinition[] treeDefs,
            ScrapDefinition[] scrapDefs,
            BiomeDefinition[] biomeDefs,
            ShopItemDefinition[] shopDefs)
        {
            tools = toolDefs;
            trees = treeDefs;
            scraps = scrapDefs;
            biomes = biomeDefs;
            shopItems = shopDefs;
        }
    }
}
