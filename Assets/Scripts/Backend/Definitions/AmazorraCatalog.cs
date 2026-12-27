using UnityEngine;

namespace Incremental.Backend.Definitions
{
    [CreateAssetMenu(fileName = "AmazorraCatalog", menuName = "Amazorra/Backend/Catalog")]
    public class AmazorraCatalog : ScriptableObject
    {
        [SerializeField] private ToolDefinition[] tools;
        [SerializeField] private TreeDefinition[] trees;
        [SerializeField] private SeedDefinition[] seeds;
        [SerializeField] private ScrapDefinition[] scraps;
        [SerializeField] private BiomeDefinition[] biomes;
        [SerializeField] private ShopItemDefinition[] shopItems;
        [SerializeField] private RobotPartDefinition[] robotParts;
        [SerializeField] private RobotDefinition[] robots;
        [SerializeField] private TrashSpawnSettings trashSpawn;
        [SerializeField] private StationSettings stations;

        public ToolDefinition[] Tools => tools;
        public TreeDefinition[] Trees => trees;
        public SeedDefinition[] Seeds => seeds;
        public ScrapDefinition[] Scraps => scraps;
        public BiomeDefinition[] Biomes => biomes;
        public ShopItemDefinition[] ShopItems => shopItems;
        public RobotPartDefinition[] RobotParts => robotParts;
        public RobotDefinition[] Robots => robots;
        public TrashSpawnSettings TrashSpawn => trashSpawn;
        public StationSettings Stations => stations;

        public void ApplyRuntime(
            ToolDefinition[] toolDefs,
            TreeDefinition[] treeDefs,
            SeedDefinition[] seedDefs,
            ScrapDefinition[] scrapDefs,
            BiomeDefinition[] biomeDefs,
            ShopItemDefinition[] shopDefs,
            RobotPartDefinition[] partDefs,
            RobotDefinition[] robotDefs,
            TrashSpawnSettings trashSpawnSettings,
            StationSettings stationSettings)
        {
            tools = toolDefs;
            trees = treeDefs;
            seeds = seedDefs;
            scraps = scrapDefs;
            biomes = biomeDefs;
            shopItems = shopDefs;
            robotParts = partDefs;
            robots = robotDefs;
            trashSpawn = trashSpawnSettings;
            stations = stationSettings;
        }
    }
}
