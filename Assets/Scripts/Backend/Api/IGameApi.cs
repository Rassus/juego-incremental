using System;
using System.Collections.Generic;
using Incremental.Backend.Definitions;
using Incremental.Backend.Session;

namespace Incremental.Backend.Api
{
    /// <summary>
    /// Contrato público del backend Amazorra. El front solo habla con esto.
    /// </summary>
    public interface IGameApi
    {
        IWorldView World { get; }
        IPlayerView LocalPlayer { get; }
        ILobbyView Lobby { get; }
        IReadOnlyList<IPlayerView> Players { get; }
        AmazorraCatalog Catalog { get; }

        event Action StateChanged;
        event Action LobbyChanged;

        // --- Sesión / lobby ---
        bool IsHost { get; }
        bool CreateLobby(string hostDisplayName = "Host");
        bool LeaveLobby();

        // --- Acciones de juego (player local en SP; en MP el host valida) ---
        bool TryCleanScrap(PlayerId playerId);
        bool TryStartPlant(PlayerId playerId, string treeDefId, float worldX, float worldZ);
        bool TryBuy(PlayerId playerId, string shopItemId);
        bool TryEquipTool(PlayerId playerId, ToolId toolId);
        bool TryRefineScrap(PlayerId playerId, string scrapId);

        void ResetProgress();
    }
}
