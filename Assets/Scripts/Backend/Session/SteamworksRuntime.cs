using Steamworks;
using UnityEngine;

namespace Incremental.Backend.Session
{
    [DefaultExecutionOrder(-100)]
    public sealed class SteamworksRuntime : MonoBehaviour
    {
        public static SteamworksRuntime Instance { get; private set; }

        public bool IsInitialized { get; private set; }
        public string StatusMessage { get; private set; } = "Steam todavía no se inicializó.";

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            if (!SteamAPI.Init())
            {
                StatusMessage =
                    "Steam no se inicializó. Comprueba que Steam esté abierto, que la cuenta tenga acceso " +
                    "al App ID y que steam_appid.txt esté configurado para desarrollo.";
                Debug.LogError($"[Amazorra][Steam] {StatusMessage}", this);
                return;
            }

            IsInitialized = true;
            StatusMessage = $"Steam API inicializada (App ID {SteamUtils.GetAppID().m_AppId}).";
            Debug.Log($"[Amazorra][Steam] {StatusMessage}", this);
        }

        private void Update()
        {
            if (IsInitialized)
                SteamAPI.RunCallbacks();
        }

        private void OnDestroy()
        {
            if (Instance != this)
                return;

            if (IsInitialized)
            {
                SteamAPI.Shutdown();
                IsInitialized = false;
                Debug.Log("[Amazorra][Steam] Steam API cerrada.", this);
            }

            Instance = null;
        }
    }
}
