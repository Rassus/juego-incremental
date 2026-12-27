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
        [SerializeField] private double sellPrice = 1d;
        [SerializeField, Min(1)] private int scrapPerTrash = 1;
        [SerializeField, Min(0f)] private float spawnWeight = 1f;
        [SerializeField, Range(0f, 1f)] private float buriedChance = 0.55f;
        [SerializeField, Min(0.1f)] private float visualScale = 1f;
        [SerializeField, Min(0.1f)] private float digDurationSeconds = 5f;

        public string Id => string.IsNullOrEmpty(id) ? name : id;
        public string DisplayName => displayName;
        public int UnlockBiomeIndex => unlockBiomeIndex;
        public double CleanYieldMin => cleanYieldMin;
        public double CleanYieldMax => cleanYieldMax;
        public float CleanDurationSeconds => cleanDurationSeconds;
        public double SellPrice => sellPrice;
        public int ScrapPerTrash => scrapPerTrash;
        public float SpawnWeight => spawnWeight;
        public float BuriedChance => buriedChance;
        public float VisualScale => visualScale;
        public float DigDurationSeconds => digDurationSeconds;

        public void ApplyRuntime(
            string scrapId,
            string name,
            int unlockBiome,
            double yieldMin,
            double yieldMax,
            float duration)
        {
            ApplyRuntime(scrapId, name, unlockBiome, yieldMin, yieldMax, duration, 1d, 1, 1f, 0.55f, 1f, 5f);
        }

        public void ApplyRuntime(
            string scrapId,
            string name,
            int unlockBiome,
            double yieldMin,
            double yieldMax,
            float duration,
            double sell,
            int scrapYield,
            float weight,
            float buried,
            float scale,
            float digDuration)
        {
            id = scrapId;
            displayName = name;
            unlockBiomeIndex = unlockBiome;
            cleanYieldMin = yieldMin;
            cleanYieldMax = yieldMax;
            cleanDurationSeconds = duration;
            sellPrice = sell;
            scrapPerTrash = scrapYield;
            spawnWeight = weight;
            buriedChance = buried;
            visualScale = scale;
            digDurationSeconds = digDuration;
        }
    }
}
