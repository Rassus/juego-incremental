using UnityEngine;

namespace Incremental.Backend.Definitions
{
    [CreateAssetMenu(fileName = "Biome", menuName = "Amazorra/Backend/Biome")]
    public class BiomeDefinition : ScriptableObject
    {
        [SerializeField] private int index;
        [SerializeField] private string displayName = "Bioma";
        [SerializeField] private double oxygenRequiredToEnter = 0d;
        [SerializeField] private ScrapDefinition scrapType;

        public int Index => index;
        public string DisplayName => displayName;
        public double OxygenRequiredToEnter => oxygenRequiredToEnter;
        public ScrapDefinition ScrapType => scrapType;

        public void ApplyRuntime(int biomeIndex, string name, double oxygenRequired, ScrapDefinition scrap)
        {
            index = biomeIndex;
            displayName = name;
            oxygenRequiredToEnter = oxygenRequired;
            scrapType = scrap;
        }
    }
}
