using System;
using System.Collections.Generic;
using Incremental.Generators;
using UnityEngine;

namespace Incremental.Core
{
    /// <summary>
    /// Orquesta el loop idle: clic manual, producción por segundo y guardado.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Progresión")]
        [SerializeField] private double manualClickGain = 1d;
        [SerializeField] private GeneratorDefinition[] generatorCatalog;
        [SerializeField] private float autosaveSeconds = 10f;

        private readonly ResourceWallet wallet = new();
        private readonly List<GeneratorState> generators = new();
        private double totalEarned;
        private float autosaveTimer;

        public ResourceWallet Wallet => wallet;
        public IReadOnlyList<GeneratorState> Generators => generators;
        public double TotalEarned => totalEarned;
        public double ProductionPerSecond { get; private set; }

        public event Action StateChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            BuildGenerators();
            LoadOrStartFresh();
        }

        private void Update()
        {
            var dt = Time.deltaTime;
            TickProduction(dt);

            autosaveTimer += dt;
            if (autosaveTimer >= autosaveSeconds)
            {
                autosaveTimer = 0f;
                Persist();
            }
        }

        private void OnApplicationQuit() => Persist();
        private void OnApplicationPause(bool pause)
        {
            if (pause) Persist();
        }

        public void ManualClick()
        {
            Grant(manualClickGain);
        }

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

        private void BuildGenerators()
        {
            generators.Clear();
            if (generatorCatalog == null) return;
            foreach (var def in generatorCatalog)
            {
                if (def == null) continue;
                generators.Add(new GeneratorState(def));
            }
        }

        private void LoadOrStartFresh()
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

        private void ApplySave(SaveData data)
        {
            wallet.Set(data.resourceAmount);
            totalEarned = Math.Max(0d, data.totalEarned);

            if (data.generators == null) return;
            foreach (var entry in data.generators)
            {
                if (string.IsNullOrEmpty(entry.id)) continue;
                var match = generators.Find(g => g.Definition != null && g.Definition.name == entry.id);
                match?.SetOwned(entry.owned);
            }
        }

        private void ApplyOfflineProgress(long savedUnixMs)
        {
            if (savedUnixMs <= 0) return;
            var elapsed = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - savedUnixMs;
            if (elapsed <= 0) return;

            var seconds = Math.Min(elapsed / 1000d, 8d * 60d * 60d); // tope 8h offline
            RecalculateProduction();
            Grant(ProductionPerSecond * seconds);
        }

        private void TickProduction(float dt)
        {
            if (ProductionPerSecond <= 0d) return;
            Grant(ProductionPerSecond * dt);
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
                sum += g.ProductionPerSecond();
            ProductionPerSecond = sum;
        }

        private void Persist()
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
                    id = g.Definition.name,
                    owned = g.Owned
                });
            }

            SaveSystem.Save(data);
        }

        private void RaiseChanged() => StateChanged?.Invoke();
    }
}
