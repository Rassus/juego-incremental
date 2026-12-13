using System;
using System.Collections.Generic;
using Incremental.Backend.Api;
using Incremental.Backend.Generators;

namespace Incremental.Backend.Core
{
    /// <summary>
    /// Simulación idle pura (sin MonoBehaviour). El host de Unity solo la tickea.
    /// </summary>
    public sealed class IdleGame : IGameApi
    {
        private readonly ResourceWallet wallet = new();
        private readonly List<GeneratorState> generators = new();
        private readonly double manualClickGain;
        private double totalEarned;

        public double ResourceAmount => wallet.Amount;
        public double ProductionPerSecond { get; private set; }
        public double TotalEarned => totalEarned;
        public IReadOnlyList<IGeneratorView> Generators => generators;

        public event Action StateChanged;

        public IdleGame(IEnumerable<GeneratorDefinition> catalog, double manualClickGain = 1d)
        {
            this.manualClickGain = Math.Max(0d, manualClickGain);
            if (catalog == null) return;
            foreach (var def in catalog)
            {
                if (def == null) continue;
                generators.Add(new GeneratorState(def));
            }
        }

        public void LoadOrStartFresh()
        {
            if (SaveSystem.TryLoad(out var data))
            {
                ApplySave(data);
                ApplyOfflineProgress(data.savedUnixMs);
            }
            else
            {
                wallet.Set(0d);
                totalEarned = 0d;
            }

            RecalculateProduction();
            RaiseChanged();
        }

        public void Tick(double deltaSeconds)
        {
            if (deltaSeconds <= 0d || ProductionPerSecond <= 0d) return;
            Grant(ProductionPerSecond * deltaSeconds);
        }

        public void ManualClick() => Grant(manualClickGain);

        public bool TryBuyGenerator(int index, int count = 1)
        {
            if (index < 0 || index >= generators.Count || count <= 0) return false;

            var state = generators[index];
            double totalCost = 0d;
            for (var i = 0; i < count; i++)
                totalCost += state.Definition.CostForOwned(state.Owned + i);

            if (!wallet.TrySpend(totalCost)) return false;

            state.AddOwned(count);
            RecalculateProduction();
            RaiseChanged();
            return true;
        }

        public void ResetProgress()
        {
            SaveSystem.Delete();
            wallet.Set(0d);
            totalEarned = 0d;
            foreach (var g in generators) g.SetOwned(0);
            RecalculateProduction();
            RaiseChanged();
        }

        public void Persist()
        {
            var data = new SaveData
            {
                resourceAmount = wallet.Amount,
                totalEarned = totalEarned,
                generators = new List<GeneratorSaveEntry>()
            };

            foreach (var g in generators)
            {
                if (g.Definition == null) continue;
                data.generators.Add(new GeneratorSaveEntry
                {
                    id = g.Id,
                    owned = g.Owned
                });
            }

            SaveSystem.Save(data);
        }

        private void ApplySave(SaveData data)
        {
            wallet.Set(data.resourceAmount);
            totalEarned = Math.Max(0d, data.totalEarned);

            if (data.generators == null) return;
            foreach (var entry in data.generators)
            {
                if (string.IsNullOrEmpty(entry.id)) continue;
                var match = generators.Find(g => g.Id == entry.id);
                match?.SetOwned(entry.owned);
            }
        }

        private void ApplyOfflineProgress(long savedUnixMs)
        {
            if (savedUnixMs <= 0) return;
            var elapsed = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - savedUnixMs;
            if (elapsed <= 0) return;

            var seconds = Math.Min(elapsed / 1000d, 8d * 60d * 60d);
            RecalculateProduction();
            Grant(ProductionPerSecond * seconds);
        }

        private void Grant(double amount)
        {
            if (amount <= 0d) return;
            wallet.Add(amount);
            totalEarned += amount;
            RaiseChanged();
        }

        private void RecalculateProduction()
        {
            double sum = 0d;
            foreach (var g in generators)
                sum += g.ProductionPerSecondWithMultiplier();
            ProductionPerSecond = sum;
        }

        private void RaiseChanged() => StateChanged?.Invoke();
    }
}
