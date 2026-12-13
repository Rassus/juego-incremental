using Incremental.Backend.Api;
using Incremental.Backend.Core;
using Incremental.Backend.Generators;
using UnityEngine;

namespace Incremental.Backend.Host
{
    /// <summary>
    /// Puente Unity → backend. El front obtiene <see cref="Api"/> y no toca el resto.
    /// </summary>
    public class GameBackendHost : MonoBehaviour
    {
        public static GameBackendHost Instance { get; private set; }

        [Header("Config backend")]
        [SerializeField] private double manualClickGain = 1d;
        [SerializeField] private GeneratorDefinition[] generatorCatalog;
        [SerializeField] private float autosaveSeconds = 10f;

        private IdleGame game;
        private float autosaveTimer;

        /// <summary>API estable para UI / presentación.</summary>
        public IGameApi Api => game;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            game = new IdleGame(generatorCatalog, manualClickGain);
            game.LoadOrStartFresh();
        }

        private void Update()
        {
            if (game == null) return;

            game.Tick(Time.deltaTime);

            autosaveTimer += Time.deltaTime;
            if (autosaveTimer >= autosaveSeconds)
            {
                autosaveTimer = 0f;
                game.Persist();
            }
        }

        private void OnApplicationQuit() => game?.Persist();

        private void OnApplicationPause(bool pause)
        {
            if (pause) game?.Persist();
        }
    }
}
