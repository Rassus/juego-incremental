using System;
using System.Collections.Generic;
using Steamworks;
using UnityEngine;

namespace Incremental.Backend.Session
{
    public sealed class SteamLobbyService : ILobbyService
    {
        private const string GameMetadataKey = "game";
        private const string GameMetadataValue = "forestation_amazorra";
        private const string GameStartedLobbyDataKey = "game_started";
        private const string ReadyMemberDataKey = "ready";
        private readonly SteamworksRuntime steamRuntime;
        private readonly List<LobbyMemberInfo> lobbyMembers = new List<LobbyMemberInfo>();
        private readonly Dictionary<ulong, Sprite> avatarSprites = new Dictionary<ulong, Sprite>();
        private readonly HashSet<ulong> pendingAvatarRequests = new HashSet<ulong>();
        private CallResult<LobbyCreated_t> createLobbyResult;
        private CallResult<LobbyEnter_t> joinLobbyResult;
        private Callback<GameLobbyJoinRequested_t> lobbyJoinRequestedCallback;
        private Callback<LobbyChatUpdate_t> lobbyChatUpdateCallback;
        private Callback<LobbyDataUpdate_t> lobbyDataUpdateCallback;
        private Callback<AvatarImageLoaded_t> avatarImageLoadedCallback;
        private Callback<PersonaStateChange_t> personaStateChangeCallback;
        private CSteamID currentLobby;
        private string statusMessage;
        private bool gameStartedNotificationSent;

        public SteamLobbyService(SteamworksRuntime steamRuntime)
        {
            this.steamRuntime = steamRuntime;
            State = IsAvailable ? LobbyServiceState.Ready : LobbyServiceState.Unavailable;
            statusMessage = IsAvailable
                ? "Steam está conectado; todavía no hay una sala."
                : steamRuntime != null
                    ? steamRuntime.StatusMessage
                    : "Falta SteamworksRuntime en el objeto GameBackendHost.";

            if (IsAvailable)
            {
                lobbyJoinRequestedCallback = Callback<GameLobbyJoinRequested_t>.Create(OnLobbyJoinRequested);
                lobbyChatUpdateCallback = Callback<LobbyChatUpdate_t>.Create(OnLobbyChatUpdated);
                lobbyDataUpdateCallback = Callback<LobbyDataUpdate_t>.Create(OnLobbyDataUpdated);
                avatarImageLoadedCallback = Callback<AvatarImageLoaded_t>.Create(OnAvatarImageLoaded);
                personaStateChangeCallback = Callback<PersonaStateChange_t>.Create(OnPersonaStateChanged);
                TryJoinLobbyFromLaunchArguments();
            }
        }

        public bool IsAvailable => steamRuntime != null && steamRuntime.IsInitialized;
        public bool SupportsOnlineReadiness => IsAvailable;
        public bool IsInLobby => currentLobby.m_SteamID != 0;
        public bool IsGameStarted =>
            IsAvailable && IsInLobby &&
            SteamMatchmaking.GetLobbyData(currentLobby, GameStartedLobbyDataKey) == "1";
        public bool IsOwner =>
            IsAvailable && IsInLobby &&
            SteamMatchmaking.GetLobbyOwner(currentLobby).m_SteamID == SteamUser.GetSteamID().m_SteamID;
        public bool IsLocalMemberReady =>
            IsAvailable && IsInLobby &&
            SteamMatchmaking.GetLobbyMemberData(
                currentLobby,
                SteamUser.GetSteamID(),
                ReadyMemberDataKey) == "1";
        public bool AreAllMembersReady
        {
            get
            {
                if (!IsInLobby || lobbyMembers.Count == 0)
                    return false;

                for (var index = 0; index < lobbyMembers.Count; index++)
                {
                    if (!lobbyMembers[index].IsReady)
                        return false;
                }

                return true;
            }
        }
        public string LobbyId => IsInLobby ? currentLobby.m_SteamID.ToString() : string.Empty;
        public string StatusMessage => statusMessage;
        public LobbyServiceState State { get; private set; }
        public IReadOnlyList<LobbyMemberInfo> Members => lobbyMembers;

        public event Action StateChanged;
        public event Action MembersChanged;
        public event Action<string> InviteReceived;

        public bool CreateLobby()
        {
            if (!IsAvailable)
            {
                SetState(
                    LobbyServiceState.Failed,
                    steamRuntime != null
                        ? steamRuntime.StatusMessage
                        : "Falta SteamworksRuntime en el objeto GameBackendHost.");
                Debug.LogError($"[Amazorra][Steam] No se puede crear el lobby: {StatusMessage}");
                return false;
            }

            if (IsInLobby)
            {
                SetState(LobbyServiceState.InLobby, $"Ya estás en la sala Steam {LobbyId}.");
                Debug.LogWarning($"[Amazorra][Steam] Ya existe una sala activa: {LobbyId}.");
                return false;
            }

            if (State == LobbyServiceState.Creating)
            {
                Debug.LogWarning("[Amazorra][Steam] Ya hay una solicitud de creación en curso.");
                return false;
            }

            SetState(LobbyServiceState.Creating, "Solicitando una sala a Steam...");
            Debug.Log(
                $"[Amazorra][Steam] Solicitando lobby FriendsOnly para {SessionConfig.MaxPlayers} jugadores.");

            createLobbyResult = CallResult<LobbyCreated_t>.Create(OnLobbyCreated);
            createLobbyResult.Set(
                SteamMatchmaking.CreateLobby(
                    ELobbyType.k_ELobbyTypeFriendsOnly,
                    SessionConfig.MaxPlayers));
            return true;
        }

        public bool LeaveLobby()
        {
            if (!IsInLobby)
                return false;

            var lobbyId = LobbyId;
            var isLobbyOwner = SteamMatchmaking.GetLobbyOwner(currentLobby).m_SteamID ==
                               SteamUser.GetSteamID().m_SteamID;
            if (isLobbyOwner && !SteamMatchmaking.SetLobbyJoinable(currentLobby, false))
                Debug.LogWarning($"[Amazorra][Steam] No se pudo cerrar el lobby {lobbyId} antes de salir.");

            SteamMatchmaking.LeaveLobby(currentLobby);
            Debug.Log($"[Amazorra][Steam] Se abandonó el lobby {lobbyId}.");
            currentLobby = new CSteamID(0);
            gameStartedNotificationSent = false;
            SetState(LobbyServiceState.Ready, "Sala Steam cerrada.");
            ClearLobbyMembers();
            return true;
        }

        public bool OpenInviteFriends()
        {
            if (!IsAvailable || !IsInLobby)
            {
                Debug.LogWarning("[Amazorra][Steam] No se puede abrir invitaciones sin Steam y un lobby activo.");
                return false;
            }

            if (lobbyJoinRequestedCallback == null ||
                lobbyChatUpdateCallback == null ||
                lobbyDataUpdateCallback == null ||
                avatarImageLoadedCallback == null ||
                personaStateChangeCallback == null)
            {
                Debug.LogError("[Amazorra][Steam] Faltan callbacks de Steam necesarios para lobby e invitaciones.");
                return false;
            }

            Debug.Log($"[Amazorra][Steam] Solicitando el diálogo de invitación para el lobby {LobbyId}.");
            SteamFriends.ActivateGameOverlayInviteDialog(currentLobby);
            return true;
        }

        public bool SetLocalMemberReady(bool isReady)
        {
            if (!IsAvailable || !IsInLobby)
            {
                Debug.LogWarning("[Amazorra][Steam] No se puede cambiar el estado de listo sin un lobby activo.");
                return false;
            }

            if (IsGameStarted)
            {
                Debug.LogWarning("[Amazorra][Steam] El lobby ya inició la partida; no se puede cambiar el estado de listo.");
                return false;
            }

            SteamMatchmaking.SetLobbyMemberData(
                currentLobby,
                ReadyMemberDataKey,
                isReady ? "1" : "0");
            RefreshLobbyMembers();
            return true;
        }

        public bool RequestGameStart()
        {
            if (!IsAvailable || !IsInLobby || !IsOwner)
            {
                Debug.LogWarning("[Amazorra][Steam] Solo el host de un lobby activo puede iniciar la partida.");
                return false;
            }

            if (!AreAllMembersReady)
            {
                Debug.LogWarning("[Amazorra][Steam] No se puede iniciar: falta que algún miembro esté listo.");
                return false;
            }

            if (!SteamMatchmaking.SetLobbyData(currentLobby, GameStartedLobbyDataKey, "1"))
            {
                Debug.LogError("[Amazorra][Steam] No se pudo publicar el inicio de la partida en el lobby.");
                return false;
            }

            if (!SteamMatchmaking.SetLobbyJoinable(currentLobby, false))
                Debug.LogWarning("[Amazorra][Steam] La partida inició, pero Steam no cerró el lobby a nuevos miembros.");

            gameStartedNotificationSent = true;
            return true;
        }

        private void OnLobbyCreated(LobbyCreated_t result, bool ioFailure)
        {
            if (ioFailure || result.m_eResult != EResult.k_EResultOK || result.m_ulSteamIDLobby == 0)
            {
                var reason = ioFailure
                    ? "Steam no respondió a la solicitud de creación."
                    : $"Steam rechazó la creación del lobby (resultado {result.m_eResult}).";
                SetState(LobbyServiceState.Failed, reason);
                Debug.LogError($"[Amazorra][Steam] {reason}");
                return;
            }

            currentLobby = new CSteamID(result.m_ulSteamIDLobby);
            gameStartedNotificationSent = false;
            SteamMatchmaking.SetLobbyMemberData(currentLobby, ReadyMemberDataKey, "0");
            if (!SteamMatchmaking.SetLobbyJoinable(currentLobby, true))
                Debug.LogWarning($"[Amazorra][Steam] El lobby {LobbyId} se creó pero no quedó marcado como unible.");

            if (!SteamMatchmaking.SetLobbyData(currentLobby, GameMetadataKey, GameMetadataValue))
                Debug.LogWarning("[Amazorra][Steam] No se pudo asignar metadata de identificación al lobby.");

            if (!SteamMatchmaking.SetLobbyData(
                    currentLobby,
                    "build",
                    Application.version))
            {
                Debug.LogWarning("[Amazorra][Steam] No se pudo asignar la versión del juego al lobby.");
            }

            if (!SteamMatchmaking.SetLobbyData(currentLobby, GameStartedLobbyDataKey, "0"))
                Debug.LogWarning("[Amazorra][Steam] No se pudo marcar el lobby como esperando jugadores.");

            SetState(
                LobbyServiceState.InLobby,
                $"Sala Steam creada correctamente. ID: {LobbyId}. " +
                "El host puede iniciar cuando todos estén listos.");
            RefreshLobbyMembers();
            Debug.Log(
                $"[Amazorra][Steam] Lobby creado. ID={LobbyId}; " +
                $"miembros máximos={SessionConfig.MaxPlayers}; estado={result.m_eResult}.");
        }

        private void OnLobbyJoinRequested(GameLobbyJoinRequested_t request)
        {
            var requestedLobbyId = request.m_steamIDLobby.m_SteamID.ToString();
            Debug.Log($"[Amazorra][Steam] Steam notificó una solicitud para unirse al lobby {requestedLobbyId}.");
            InviteReceived?.Invoke(requestedLobbyId);

            if (IsInLobby)
            {
                Debug.LogWarning("[Amazorra][Steam] No se puede aceptar la invitación: ya estás en otro lobby.");
                return;
            }

            BeginJoinLobby(request.m_steamIDLobby);
        }

        private void TryJoinLobbyFromLaunchArguments()
        {
            var arguments = Environment.GetCommandLineArgs();
            for (var index = 0; index < arguments.Length - 1; index++)
            {
                if (!string.Equals(arguments[index], "+connect_lobby", StringComparison.OrdinalIgnoreCase))
                    continue;

                if (!ulong.TryParse(arguments[index + 1], out var lobbyId) || lobbyId == 0)
                {
                    Debug.LogWarning("[Amazorra][Steam] El argumento +connect_lobby no contiene un ID válido.");
                    return;
                }

                BeginJoinLobby(new CSteamID(lobbyId));
                return;
            }
        }

        private void BeginJoinLobby(CSteamID lobbyId)
        {
            if (!IsAvailable || lobbyId.m_SteamID == 0)
            {
                Debug.LogWarning("[Amazorra][Steam] No se pudo iniciar la unión: Steam o el Lobby ID no es válido.");
                return;
            }

            if (IsInLobby || State == LobbyServiceState.Joining)
            {
                Debug.LogWarning("[Amazorra][Steam] Ya estás en una sala o uniéndote a otra.");
                return;
            }

            SetState(LobbyServiceState.Joining, $"Uniéndote al lobby Steam {lobbyId.m_SteamID}...");
            Debug.Log($"[Amazorra][Steam] Solicitando unirse al lobby {lobbyId.m_SteamID}.");
            joinLobbyResult = CallResult<LobbyEnter_t>.Create(OnLobbyEntered);
            joinLobbyResult.Set(SteamMatchmaking.JoinLobby(lobbyId));
        }

        private void OnLobbyEntered(LobbyEnter_t result, bool ioFailure)
        {
            var response = (EChatRoomEnterResponse)result.m_EChatRoomEnterResponse;
            if (ioFailure || response != EChatRoomEnterResponse.k_EChatRoomEnterResponseSuccess ||
                result.m_ulSteamIDLobby == 0)
            {
                var reason = ioFailure
                    ? "Steam no respondió a la solicitud para unirse al lobby."
                    : $"No se pudo entrar al lobby Steam (resultado {response}).";
                SetState(LobbyServiceState.Failed, reason);
                Debug.LogError($"[Amazorra][Steam] {reason}");
                return;
            }

            currentLobby = new CSteamID(result.m_ulSteamIDLobby);
            gameStartedNotificationSent = false;
            SteamMatchmaking.SetLobbyMemberData(currentLobby, ReadyMemberDataKey, "0");
            SetState(
                LobbyServiceState.InLobby,
                $"Te uniste al lobby Steam {LobbyId}. " +
                "Marca Estoy listo; te conectarás cuando el host inicie la partida.");
            RefreshLobbyMembers();
            NotifyGameStartedIfNeeded();
            Debug.Log($"[Amazorra][Steam] Unión al lobby completada. ID={LobbyId}.");
        }

        private void OnLobbyChatUpdated(LobbyChatUpdate_t update)
        {
            if (!IsInLobby || update.m_ulSteamIDLobby != currentLobby.m_SteamID)
                return;

            Debug.Log(
                $"[Amazorra][Steam] Cambió la lista de miembros del lobby {LobbyId}; " +
                $"miembro={update.m_ulSteamIDUserChanged}.");
            RefreshLobbyMembers();
        }

        private void OnLobbyDataUpdated(LobbyDataUpdate_t update)
        {
            if (!IsInLobby || update.m_ulSteamIDLobby != currentLobby.m_SteamID)
                return;

            RefreshLobbyMembers();
            if (update.m_ulSteamIDMember == currentLobby.m_SteamID)
                NotifyGameStartedIfNeeded();
        }

        private void NotifyGameStartedIfNeeded()
        {
            if (!IsGameStarted || gameStartedNotificationSent)
                return;

            gameStartedNotificationSent = true;
            StateChanged?.Invoke();
        }

        private void OnPersonaStateChanged(PersonaStateChange_t change)
        {
            if (!IsInLobby || !ContainsLobbyMember(change.m_ulSteamID))
                return;

            RefreshLobbyMembers();
        }

        private void OnAvatarImageLoaded(AvatarImageLoaded_t avatar)
        {
            pendingAvatarRequests.Remove(avatar.m_steamID.m_SteamID);
            if (!IsInLobby || !ContainsLobbyMember(avatar.m_steamID.m_SteamID))
                return;

            if (!TryCreateAvatarSprite(avatar.m_iImage, out var sprite))
                return;

            ReplaceAvatarSprite(avatar.m_steamID.m_SteamID, sprite);
            RefreshLobbyMembers();
        }

        private void RefreshLobbyMembers()
        {
            lobbyMembers.Clear();
            if (!IsInLobby)
            {
                MembersChanged?.Invoke();
                return;
            }

            var ownerId = SteamMatchmaking.GetLobbyOwner(currentLobby).m_SteamID;
            var memberCount = SteamMatchmaking.GetNumLobbyMembers(currentLobby);
            var activeMemberIds = new HashSet<ulong>();
            for (var index = 0; index < memberCount; index++)
            {
                var memberId = SteamMatchmaking.GetLobbyMemberByIndex(currentLobby, index);
                if (memberId.m_SteamID == 0)
                    continue;

                activeMemberIds.Add(memberId.m_SteamID);
                var displayName = SteamFriends.GetFriendPersonaName(memberId);
                if (string.IsNullOrWhiteSpace(displayName))
                    displayName = "Cargando nombre...";

                lobbyMembers.Add(new LobbyMemberInfo(
                    memberId.m_SteamID,
                    displayName,
                    memberId.m_SteamID == ownerId,
                    SteamMatchmaking.GetLobbyMemberData(
                        currentLobby,
                        memberId,
                        ReadyMemberDataKey) == "1",
                    GetAvatarSprite(memberId)));
            }

            RemoveInactiveAvatars(activeMemberIds);
            MembersChanged?.Invoke();
        }

        private Sprite GetAvatarSprite(CSteamID memberId)
        {
            if (avatarSprites.TryGetValue(memberId.m_SteamID, out var cachedSprite))
                return cachedSprite;

            if (pendingAvatarRequests.Contains(memberId.m_SteamID))
                return null;

            var imageHandle = SteamFriends.GetLargeFriendAvatar(memberId);
            if (imageHandle == -1)
            {
                pendingAvatarRequests.Add(memberId.m_SteamID);
                return null;
            }

            if (imageHandle <= 0 || !TryCreateAvatarSprite(imageHandle, out var sprite))
                return null;

            avatarSprites.Add(memberId.m_SteamID, sprite);
            return sprite;
        }

        private bool TryCreateAvatarSprite(int imageHandle, out Sprite sprite)
        {
            sprite = null;
            if (imageHandle <= 0 ||
                !SteamUtils.GetImageSize(imageHandle, out var width, out var height) ||
                width == 0 || height == 0 ||
                width > 1024 || height > 1024)
            {
                Debug.LogWarning("[Amazorra][Steam] Steam devolvió dimensiones de avatar no válidas.");
                return false;
            }

            var pixelData = new byte[checked((int)(width * height * 4))];
            if (!SteamUtils.GetImageRGBA(imageHandle, pixelData, pixelData.Length))
            {
                Debug.LogWarning("[Amazorra][Steam] No se pudieron leer los píxeles del avatar.");
                return false;
            }

            var unityPixelData = FlipRgbaRows(pixelData, (int)width, (int)height);
            var texture = new Texture2D((int)width, (int)height, TextureFormat.RGBA32, false);
            texture.LoadRawTextureData(unityPixelData);
            texture.Apply(false, true);
            sprite = Sprite.Create(
                texture,
                new Rect(0, 0, width, height),
                new Vector2(0.5f, 0.5f));
            return true;
        }

        private static byte[] FlipRgbaRows(byte[] pixels, int width, int height)
        {
            var rowLength = checked(width * 4);
            var flippedPixels = new byte[pixels.Length];
            for (var sourceRow = 0; sourceRow < height; sourceRow++)
            {
                var sourceOffset = sourceRow * rowLength;
                var destinationOffset = (height - sourceRow - 1) * rowLength;
                Buffer.BlockCopy(
                    pixels,
                    sourceOffset,
                    flippedPixels,
                    destinationOffset,
                    rowLength);
            }

            return flippedPixels;
        }

        private bool ContainsLobbyMember(ulong steamId)
        {
            for (var index = 0; index < lobbyMembers.Count; index++)
            {
                if (lobbyMembers[index].SteamId == steamId)
                    return true;
            }

            return false;
        }

        private void ReplaceAvatarSprite(ulong steamId, Sprite sprite)
        {
            if (avatarSprites.TryGetValue(steamId, out var previousSprite))
            {
                UnityEngine.Object.Destroy(previousSprite.texture);
                UnityEngine.Object.Destroy(previousSprite);
                avatarSprites[steamId] = sprite;
                return;
            }

            avatarSprites.Add(steamId, sprite);
        }

        private void ClearLobbyMembers()
        {
            lobbyMembers.Clear();
            MembersChanged?.Invoke();

            foreach (var avatarSprite in avatarSprites.Values)
            {
                UnityEngine.Object.Destroy(avatarSprite.texture);
                UnityEngine.Object.Destroy(avatarSprite);
            }

            avatarSprites.Clear();
            pendingAvatarRequests.Clear();
        }

        private void RemoveInactiveAvatars(HashSet<ulong> activeMemberIds)
        {
            var inactiveAvatarIds = new List<ulong>();
            foreach (var avatar in avatarSprites)
            {
                if (!activeMemberIds.Contains(avatar.Key))
                    inactiveAvatarIds.Add(avatar.Key);
            }

            for (var index = 0; index < inactiveAvatarIds.Count; index++)
            {
                var avatarId = inactiveAvatarIds[index];
                var sprite = avatarSprites[avatarId];
                UnityEngine.Object.Destroy(sprite.texture);
                UnityEngine.Object.Destroy(sprite);
                avatarSprites.Remove(avatarId);
            }

            var inactiveRequestIds = new List<ulong>();
            foreach (var pendingAvatarRequest in pendingAvatarRequests)
            {
                if (!activeMemberIds.Contains(pendingAvatarRequest))
                    inactiveRequestIds.Add(pendingAvatarRequest);
            }

            for (var index = 0; index < inactiveRequestIds.Count; index++)
                pendingAvatarRequests.Remove(inactiveRequestIds[index]);
        }

        private void SetState(LobbyServiceState state, string message)
        {
            State = state;
            statusMessage = message;
            StateChanged?.Invoke();
        }
    }
}
