using System;
using UnityEngine;

namespace Incremental.Generators
{
    [Serializable]
    public class GeneratorState
    {
        [SerializeField] private GeneratorDefinition definition;
        [SerializeField] private int owned;

        public GeneratorDefinition Definition => definition;
        public int Owned => owned;

        public GeneratorState(GeneratorDefinition definition, int owned = 0)
        {
            this.definition = definition;
            this.owned = Math.Max(0, owned);
        }

        public double NextCost => definition != null ? definition.CostForOwned(owned) : double.PositiveInfinity;

        public double ProductionPerSecond(double multiplier = 1d)
        {
            return definition != null ? definition.ProductionForOwned(owned, multiplier) : 0d;
        }

        public void AddOwned(int count = 1)
        {
            if (count <= 0) return;
            owned += count;
        }

        public void SetOwned(int count) => owned = Math.Max(0, count);
    }
}
