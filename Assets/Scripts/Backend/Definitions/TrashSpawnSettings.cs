using UnityEngine;

namespace Incremental.Backend.Definitions
{
    [CreateAssetMenu(fileName = "TrashSpawnSettings", menuName = "Amazorra/Backend/Trash Spawn Settings")]
    public class TrashSpawnSettings : ScriptableObject
    {
        [Header("Lotes")]
        [SerializeField, Min(1)] private int batchCountMin = 3;
        [SerializeField, Min(1)] private int batchCountMax = 6;
        [SerializeField, Min(1)] private int pilesPerBatchMin = 2;
        [SerializeField, Min(1)] private int pilesPerBatchMax = 5;
        [SerializeField, Min(1)] private int trashPerPileMin = 1;
        [SerializeField, Min(1)] private int trashPerPileMax = 4;

        [Header("Apariencia")]
        [SerializeField, Range(0f, 1f)] private float buriedChance = 0.55f;
        [SerializeField, Min(0.1f)] private float batchRadius = 2.4f;
        [SerializeField, Min(0.1f)] private float pileSpacing = 0.85f;
        [SerializeField, Min(0f)] private float respawnSeconds = 45f;
        [SerializeField] private int randomSeed;
        [SerializeField] private bool useRandomSeed = true;

        public int BatchCountMin => batchCountMin;
        public int BatchCountMax => Mathf.Max(batchCountMin, batchCountMax);
        public int PilesPerBatchMin => pilesPerBatchMin;
        public int PilesPerBatchMax => Mathf.Max(pilesPerBatchMin, pilesPerBatchMax);
        public int TrashPerPileMin => trashPerPileMin;
        public int TrashPerPileMax => Mathf.Max(trashPerPileMin, trashPerPileMax);
        public float BuriedChance => buriedChance;
        public float BatchRadius => batchRadius;
        public float PileSpacing => pileSpacing;
        public float RespawnSeconds => respawnSeconds;
        public int RandomSeed => randomSeed;
        public bool UseRandomSeed => useRandomSeed;

        public void ApplyRuntime(
            int batchesMin,
            int batchesMax,
            int pilesMin,
            int pilesMax,
            int trashMin,
            int trashMax,
            float buried,
            float radius,
            float spacing,
            float respawn)
        {
            batchCountMin = batchesMin;
            batchCountMax = batchesMax;
            pilesPerBatchMin = pilesMin;
            pilesPerBatchMax = pilesMax;
            trashPerPileMin = trashMin;
            trashPerPileMax = trashMax;
            buriedChance = buried;
            batchRadius = radius;
            pileSpacing = spacing;
            respawnSeconds = respawn;
            useRandomSeed = true;
        }
    }
}
