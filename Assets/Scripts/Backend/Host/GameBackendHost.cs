using Incremental.Backend.Api;
using Incremental.Backend.Core;
using Incremental.Backend.Definitions;
using Incremental.Backend.Network;
using Incremental.Backend.Session;
using UnityEngine;

namespace Incremental.Backend.Host
{
    /// <summary>
    /// Puente Unity → backend Amazorra. El front obtiene <see cref="Api"/>.
    /// </summary>
    public class GameBackendHost : MonoBehaviour
    {
        public static GameBackendHost Instance { get; private set; }

        [Header("Catálogo")]
        [SerializeField] private AmazorraCatalog catalog;
        [Tooltip("Si no hay catalog asignado, se usa BuiltinCatalog en memoria.")]
        [SerializeField] private bool useBuiltinIfMissing = true;

        [Header("Sesión")]
        [SerializeField] private string localPlayerName = "Jugador";
        [SerializeField] private bool loadSaveOnStart = true;

        [Header("Guardado")]
        [SerializeField] private float autosaveSeconds = 10f;

        private GameSimulation simulation;
        private NetworkSession networkSession;
        private float autosaveTimer;

        public IGameApi Api => simulation;
        public NetworkSession Network => networkSession;
        public ILobbyService Lobby => networkSession != null ? networkSession.LobbyService : null;
        public GameSimulation Simulation => simulation;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            var resolvedCatalog = catalog;
            if (resolvedCatalog == null && useBuiltinIfMissing)
                resolvedCatalog = BuiltinCatalog.Create();

            simulation = new GameSimulation(resolvedCatalog);
            networkSession = NetworkSession.CreateDefault(GetComponent<SteamworksRuntime>());
            networkSession.Bind(simulation);

            if (loadSaveOnStart)
                simulation.LoadOrStartFresh(localPlayerName);
            else
                simulation.BootstrapLocalHost(localPlayerName);

            networkSession.Bridge.StartHost();
        }

        private void Update()
        {
            if (simulation == null) return;

            simulation.Tick(Time.deltaTime);

            autosaveTimer += Time.deltaTime;
            if (autosaveTimer >= autosaveSeconds)
            {
                autosaveTimer = 0f;
                simulation.Persist();
            }
        }

        private void OnApplicationQuit() => simulation?.Persist();

        private void OnApplicationPause(bool pause)
        {
            if (pause) simulation?.Persist();
        }

        public bool InviteFriends() => networkSession != null && networkSession.InviteFriends();

        /// <summary>Envía un comando por el bridge (loopback hoy; Mirror después).</summary>
        public bool SubmitCommand(GameCommand command)
        {
            if (networkSession == null) return false;
            networkSession.Bridge.SendCommandToServer(command);
            return true;
        }
    }
}
