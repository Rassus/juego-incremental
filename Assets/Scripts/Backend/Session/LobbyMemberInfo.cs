using UnityEngine;

namespace Incremental.Backend.Session
{
    public sealed class LobbyMemberInfo
    {
        public LobbyMemberInfo(
            ulong steamId,
            string displayName,
            bool isHost,
            bool isReady,
            Sprite avatar)
        {
            SteamId = steamId;
            DisplayName = displayName;
            IsHost = isHost;
            IsReady = isReady;
            Avatar = avatar;
        }

        public ulong SteamId { get; }
        public string DisplayName { get; }
        public bool IsHost { get; }
        public bool IsReady { get; }
        public Sprite Avatar { get; }
    }
}
