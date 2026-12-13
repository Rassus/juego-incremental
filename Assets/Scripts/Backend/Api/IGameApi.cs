using System;
using System.Collections.Generic;

namespace Incremental.Backend.Api
{
    /// <summary>
    /// Contrato público del backend. El front solo habla con esto.
    /// </summary>
    public interface IGameApi
    {
        double ResourceAmount { get; }
        double ProductionPerSecond { get; }
        double TotalEarned { get; }
        IReadOnlyList<IGeneratorView> Generators { get; }

        /// <summary>Se dispara cuando cambia recurso, producción u ownership.</summary>
        event Action StateChanged;

        void ManualClick();
        bool TryBuyGenerator(int index, int count = 1);
        void ResetProgress();
    }

    public interface IGeneratorView
    {
        string Id { get; }
        string DisplayName { get; }
        string Description { get; }
        int Owned { get; }
        double NextCost { get; }
        double ProductionPerSecond { get; }
    }
}
