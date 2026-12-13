using System;
using Incremental.Backend.Api;
using UnityEngine;

namespace Incremental.Backend.Generators
{
    [Serializable]
    public class GeneratorState : IGeneratorView
    {
        [SerializeField] private GeneratorDefinition definition;
        [SerializeField] private int owned;

        public GeneratorDefinition Definition => definition;
        public int Owned => owned;

        public string Id => definition != null ? definition.name : string.Empty;
        public string DisplayName => definition != null ? definition.DisplayName : string.Empty;
        public string Description => definition != null ? definition.Description : string.Empty;
        public double NextCost => definition != null ? definition.CostForOwned(owned) : double.PositiveInfinity;
        public double ProductionPerSecond => ProductionPerSecondWithMultiplier(1d);

        public GeneratorState(GeneratorDefinition definition, int owned = 0)
        {
            this.definition = definition;
            this.owned = Math.Max(0, owned);
        }

        public double ProductionPerSecondWithMultiplier(double multiplier = 1d)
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
