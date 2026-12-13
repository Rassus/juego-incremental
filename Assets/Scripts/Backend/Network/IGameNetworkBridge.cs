using System;
using Incremental.Backend.Core;

namespace Incremental.Backend.Network
{
    /// <summary>
    /// Puente de red host-authoritative. Local = singleplayer / loopback.
    /// Mirror + FizzySteamworks implementará el bridge online.
    /// </summary>
    public interface IGameNetworkBridge
    {
        bool IsServer { get; }
        bool IsClient { get; }
        int ConnectedPlayers { get; }

        event Action<GameCommand> CommandReceived;

        void BindSimulation(GameSimulation simulation);
        void StartHost();
        void Stop();
        void SendCommandToServer(GameCommand command);
        bool ApplyCommandOnServer(GameCommand command);
    }

    public sealed class LocalLoopbackBridge : IGameNetworkBridge
    {
        private GameSimulation simulation;

        public bool IsServer { get; private set; }
        public bool IsClient => IsServer;
        public int ConnectedPlayers => simulation?.Lobby.PlayerCount ?? 0;

        public event Action<GameCommand> CommandReceived;

        public void BindSimulation(GameSimulation simulation) => this.simulation = simulation;

        public void StartHost() => IsServer = true;

        public void Stop() => IsServer = false;

        public void SendCommandToServer(GameCommand command)
        {
            if (!IsServer) return;
            ApplyCommandOnServer(command);
            CommandReceived?.Invoke(command);
        }

        public bool ApplyCommandOnServer(GameCommand command)
        {
            if (simulation == null || !IsServer) return false;
            var playerId = new Session.PlayerId(command.PlayerId);

            return command.Type switch
            {
                GameCommandType.CleanScrap => simulation.TryCleanScrap(playerId),
                GameCommandType.StartPlant => simulation.TryStartPlant(
                    playerId, command.StringArg, command.X, command.Z),
                GameCommandType.Buy => simulation.TryBuy(playerId, command.StringArg),
                GameCommandType.EquipTool => simulation.TryEquipTool(
                    playerId, (Definitions.ToolId)command.IntArg),
                GameCommandType.RefineScrap => simulation.TryRefineScrap(playerId, command.StringArg),
                _ => false
            };
        }
    }
}
