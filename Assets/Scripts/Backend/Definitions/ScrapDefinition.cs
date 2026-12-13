using UnityEngine;

namespace Incremental.Backend.Definitions
{
    [CreateAssetMenu(fileName = "Scrap", menuName = "Amazorra/Backend/Scrap")]
    public class ScrapDefinition : ScriptableObject
    {
        [SerializeField] private string id = "scrap_basic";
        [SerializeField] private string displayName = "Chatarra básica";
        [SerializeField] private int unlockBiomeIndex;
        [SerializeField] private double cleanYieldMin = 1d;
        [SerializeField] private double cleanYieldMax = 3d;
        [SerializeField] private float cleanDurationSeconds = 1f;

        public string Id => string.IsNullOrEmpty(id) ? name : id;
        public string DisplayName => displayName;
        public int UnlockBiomeIndex => unlockBiomeIndex;
        public double CleanYieldMin => cleanYieldMin;
        public double CleanYieldMax => cleanYieldMax;
        public float CleanDurationSeconds => cleanDurationSeconds;

        public void ApplyRuntime(
            string scrapId,
            string name,
            int unlockBiome,
            double yieldMin,
            double yieldMax,
            float duration)
        {
            id = scrapId;
            displayName = name;
            unlockBiomeIndex = unlockBiome;
            cleanYieldMin = yieldMin;
            cleanYieldMax = yieldMax;
            cleanDurationSeconds = duration;
        }
    }
}
