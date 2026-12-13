using UnityEngine;

namespace Incremental.Backend.Definitions
{
    public enum ToolId
    {
        CleanHands = 0,
        Shovel = 1,
        SeedShovel = 2,
        ForesterMachine = 3
    }

    [CreateAssetMenu(fileName = "Tool", menuName = "Amazorra/Backend/Tool")]
    public class ToolDefinition : ScriptableObject
    {
        [SerializeField] private ToolId toolId = ToolId.CleanHands;
        [SerializeField] private string displayName = "Manos limpias";
        [SerializeField] private string description = "Hoyo, semilla, cierre y riego a mano.";
        [SerializeField] private float stepDurationSeconds = 1.2f;
        [SerializeField] private bool skipsSeparateSeedStep;
        [SerializeField] private bool isAllInOne;
        [SerializeField] private float allInOneDurationSeconds = 2.5f;
        [SerializeField] private double shopCostScrap = 0d;
        [SerializeField] private int unlockBiomeIndex;

        public ToolId ToolId => toolId;
        public string DisplayName => displayName;
        public string Description => description;
        public float StepDurationSeconds => stepDurationSeconds;
        public bool SkipsSeparateSeedStep => skipsSeparateSeedStep;
        public bool IsAllInOne => isAllInOne;
        public float AllInOneDurationSeconds => allInOneDurationSeconds;
        public double ShopCostScrap => shopCostScrap;
        public int UnlockBiomeIndex => unlockBiomeIndex;

        public void ApplyRuntime(
            ToolId id,
            string name,
            string desc,
            float stepDuration,
            bool skipSeed,
            bool allInOne,
            float allInOneDuration,
            double cost,
            int unlockBiome)
        {
            toolId = id;
            displayName = name;
            description = desc;
            stepDurationSeconds = stepDuration;
            skipsSeparateSeedStep = skipSeed;
            isAllInOne = allInOne;
            allInOneDurationSeconds = allInOneDuration;
            shopCostScrap = cost;
            unlockBiomeIndex = unlockBiome;
        }
    }
}
