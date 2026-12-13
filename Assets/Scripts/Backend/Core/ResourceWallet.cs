using System;
using UnityEngine;

namespace Incremental.Backend.Core
{
    /// <summary>
    /// Monedero del recurso principal. Usa double para números grandes del idle.
    /// </summary>
    [Serializable]
    public class ResourceWallet
    {
        [SerializeField] private double amount;

        public double Amount => amount;

        public event Action<double> Changed;

        public void Set(double value)
        {
            amount = Math.Max(0d, value);
            Changed?.Invoke(amount);
        }

        public void Add(double value)
        {
            if (value <= 0d) return;
            amount += value;
            Changed?.Invoke(amount);
        }

        public bool TrySpend(double cost)
        {
            if (cost < 0d || amount < cost) return false;
            amount -= cost;
            Changed?.Invoke(amount);
            return true;
        }

        public bool CanAfford(double cost) => cost >= 0d && amount >= cost;
    }
}
