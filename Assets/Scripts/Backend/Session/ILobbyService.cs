using System;
using System.Collections.Generic;
using UnityEngine;

namespace Incremental.Backend.Session
{
    public enum LobbyServiceState
    {
        Unavailable,
        Ready,
        Creating,
        Joining,
        InLobby,
        Failed
    }

    public interface ILobbyService
    {
        bool IsAvailable { get; }
        bool SupportsOnlineReadiness { get; }
        bool IsInLobby { get; }
        bool IsGameStarted { get; }
        bool IsOwner { get; }
        bool IsLocalMemberReady { get; }
        bool AreAllMembersReady { get; }
        string LobbyId { get; }
        string StatusMessage { get; }
        LobbyServiceState State { get; }
        IReadOnlyList<LobbyMemberInfo> Members { get; }

        event Action StateChanged;
        event Action MembersChanged;
        event Action<string> InviteReceived;

        // CreateLobby returns whether the asynchronous request was accepted.
        bool CreateLobby();
        bool LeaveLobby();
        bool OpenInviteFriends();
        bool SetLocalMemberReady(bool isReady);
        bool RequestGameStart();
    }

    public sealed class LocalLobbyService : ILobbyService
    {
        public bool IsAvailable => true;
        public bool SupportsOnlineReadiness => false;
        public bool IsInLobby { get; private set; }
        public bool IsGameStarted => false;
        public bool IsOwner => false;
        public bool IsLocalMemberReady => false;
        public bool AreAllMembersReady => false;
        public string LobbyId => string.Empty;
        public string StatusMessage { get; private set; } = "Modo local; Steam no está conectado.";
        public LobbyServiceState State { get; private set; } = LobbyServiceState.Ready;
        public IReadOnlyList<LobbyMemberInfo> Members => Array.Empty<LobbyMemberInfo>();

        public event Action StateChanged;
        public event Action MembersChanged;
        public event Action<string> InviteReceived;

        public bool CreateLobby()
        {
            IsInLobby = true;
            State = LobbyServiceState.InLobby;
            StatusMessage = "Sala local creada; no usa Steam.";
            StateChanged?.Invoke();
            MembersChanged?.Invoke();
            return true;
        }

        public bool LeaveLobby()
        {
            IsInLobby = false;
            State = LobbyServiceState.Ready;
            StatusMessage = "Modo local; Steam no está conectado.";
            StateChanged?.Invoke();
            MembersChanged?.Invoke();
            return true;
        }

        public bool OpenInviteFriends()
        {
            StatusMessage = "No se pueden invitar jugadores en modo local.";
            StateChanged?.Invoke();
            return false;
        }

        public bool SetLocalMemberReady(bool isReady)
        {
            Debug.LogWarning("El estado de listo requiere una sala Steam activa.");
            return false;
        }

        public bool RequestGameStart()
        {
            Debug.LogWarning("El inicio de partida requiere una sala Steam activa.");
            return false;
        }
    }
}
