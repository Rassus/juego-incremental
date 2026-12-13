using System.Collections.Generic;
using Incremental.Backend.Api;

namespace Incremental.Backend.Session
{
    public sealed class LobbyState : ILobbyView
    {
        private readonly List<LobbyPlayer> players = new();

        public bool IsActive { get; private set; }
        public bool IsHost { get; private set; }
        public PlayerId HostId { get; private set; }
        public int PlayerCount => players.Count;
        public int MaxPlayers => SessionConfig.MaxPlayers;
        public IReadOnlyList<ILobbyPlayerView> Players => players;

        public static LobbyState Inactive() => new() { IsActive = false, IsHost = false };

        public static LobbyState HostLobby(PlayerId hostId, string hostName)
        {
            var lobby = new LobbyState
            {
                IsActive = true,
                IsHost = true,
                HostId = hostId
            };
            lobby.players.Add(new LobbyPlayer(hostId, hostName, isHost: true));
            return lobby;
        }

        public void AddPlayer(PlayerId id, string displayName)
        {
            if (!IsActive) return;
            if (players.Exists(p => p.Id == id)) return;
            players.Add(new LobbyPlayer(id, displayName, isHost: false));
        }

        public void RemovePlayer(PlayerId id)
        {
            players.RemoveAll(p => p.Id == id);
        }

        private sealed class LobbyPlayer : ILobbyPlayerView
        {
            public LobbyPlayer(PlayerId id, string displayName, bool isHost)
            {
                Id = id;
                DisplayName = displayName;
                IsHost = isHost;
            }

            public PlayerId Id { get; }
            public string DisplayName { get; }
            public bool IsHost { get; }
        }
    }
}
