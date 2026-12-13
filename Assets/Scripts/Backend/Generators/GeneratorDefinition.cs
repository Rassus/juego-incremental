using UnityEngine;

namespace Incremental.Backend.Generators
{
    [CreateAssetMenu(fileName = "Generator", menuName = "Incremental/Backend/Generator")]
    public class GeneratorDefinition : ScriptableObject
    {
        [SerializeField] private string displayName = "Generador";
        [SerializeField] private string description = "Produce recurso por segundo.";
        [SerializeField] private double baseCost = 15d;
        [SerializeField] private float costGrowth = 1.15f;
        [SerializeField] private double baseProductionPerSecond = 1d;

        public string DisplayName => displayName;
        public string Description => description;
        public double BaseCost => baseCost;
        public float CostGrowth => costGrowth;
        public double BaseProductionPerSecond => baseProductionPerSecond;

        public double CostForOwned(int owned)
        {
            if (owned <= 0) return baseCost;
            return baseCost * System.Math.Pow(costGrowth, owned);
        }

        public double ProductionForOwned(int owned, double multiplier = 1d)
        {
            if (owned <= 0) return 0d;
            return baseProductionPerSecond * owned * multiplier;
        }
    }
}
