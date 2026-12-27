using System.Collections.Generic;
using Incremental.Backend.Definitions;
using Mirror;
using UnityEngine;

namespace Incremental.Frontend.Gameplay
{
    [RequireComponent(typeof(NetworkIdentity))]
    [RequireComponent(typeof(Collider))]
    public sealed class SoilAreaTrashSpawner : NetworkBehaviour
    {
        [SerializeField] private GameObject trashPilePrefab;
        [SerializeField] private Transform[] spawnPoints;
        [SerializeField] private TrashSpawnSettings spawnSettings;
        [SerializeField] private bool useRandomBatches = true;
        [SerializeField, Min(0.5f)] private float areaPadding = 1.2f;

        private readonly List<GameObject> spawnedPiles = new();
        private bool hasSpawned;
        private float respawnTimer;
        private System.Random rng;

        public override void OnStartServer()
        {
            base.OnStartServer();
            SpawnTrashPiles();
        }

        [ServerCallback]
        private void Update()
        {
            var settings = ResolveSettings();
            if (settings == null || settings.RespawnSeconds <= 0f)
                return;

            respawnTimer += Time.deltaTime;
            if (respawnTimer < settings.RespawnSeconds)
                return;

            respawnTimer = 0f;
            CleanupCollectedPiles();
            if (spawnedPiles.Count == 0)
            {
                hasSpawned = false;
                SpawnTrashPiles();
            }
        }

        [Server]
        private void SpawnTrashPiles()
        {
            if (hasSpawned)
                return;

            if (!ValidateSetup())
                return;

            hasSpawned = true;
            var settings = ResolveSettings();
            rng = CreateRng(settings);

            if (useRandomBatches && settings != null)
            {
                SpawnRandomBatches(settings);
                return;
            }

            foreach (var spawnPoint in spawnPoints)
                SpawnPile(spawnPoint.position, trashPilePrefab.transform.rotation, 1, true, 5f, "scrap_basic", 1f);
        }

        [Server]
        private void SpawnRandomBatches(TrashSpawnSettings settings)
        {
            var bounds = GetComponent<Collider>().bounds;
            var scrap = PickScrap();
            var batchCount = rng.Next(settings.BatchCountMin, settings.BatchCountMax + 1);

            for (var batch = 0; batch < batchCount; batch++)
            {
                var center = RandomPointInBounds(bounds);
                var piles = rng.Next(settings.PilesPerBatchMin, settings.PilesPerBatchMax + 1);
                for (var i = 0; i < piles; i++)
                {
                    var offset = RandomOffset(settings.BatchRadius, settings.PileSpacing, i);
                    var position = center + offset;
                    position.y = bounds.max.y;
                    var buriedChance = scrap != null ? scrap.BuriedChance : settings.BuriedChance;
                    var buried = rng.NextDouble() < buriedChance;
                    var trashAmount = rng.Next(settings.TrashPerPileMin, settings.TrashPerPileMax + 1);
                    var dig = scrap != null ? scrap.DigDurationSeconds : 5f;
                    var scale = scrap != null ? scrap.VisualScale : 1f;
                    var scrapId = scrap != null ? scrap.Id : "scrap_basic";
                    SpawnPile(position, Quaternion.Euler(0f, rng.Next(0, 360), 0f), trashAmount, buried, dig, scrapId, scale);
                }
            }
        }

        [Server]
        private void SpawnPile(
            Vector3 position,
            Quaternion rotation,
            int trashAmount,
            bool buried,
            float digDuration,
            string scrapId,
            float scale)
        {
            var instance = Instantiate(trashPilePrefab);
            var pile = instance.GetComponent<TrashPileNetworkBehaviour>();
            pile.ConfigureBatch(
                position,
                rotation,
                position.y,
                trashAmount,
                buried,
                digDuration,
                scrapId,
                scale);
            NetworkServer.Spawn(instance);
            spawnedPiles.Add(instance);
        }

        private bool ValidateSetup()
        {
            var networkManager = NetworkManager.singleton;
            if (networkManager == null)
            {
                Debug.LogError("SoilAreaTrashSpawner no encontró el NetworkManager de Mirror.", this);
                return false;
            }

            if (trashPilePrefab == null)
            {
                Debug.LogError("Asigna el prefab de la pila de basura en SoilAreaTrashSpawner.", this);
                return false;
            }

            if (!networkManager.spawnPrefabs.Contains(trashPilePrefab))
            {
                Debug.LogError(
                    "Añade TrashPileTest a Spawnable Prefabs del NetworkManager antes de usarlo en SoilArea.",
                    this);
                return false;
            }

            var prefabIdentity = trashPilePrefab.GetComponent<NetworkIdentity>();
            if (prefabIdentity == null || prefabIdentity.assetId == 0)
            {
                Debug.LogError(
                    "El prefab de basura necesita un NetworkIdentity con Asset ID asignado por Mirror.",
                    trashPilePrefab);
                return false;
            }

            if (trashPilePrefab.GetComponent<TrashPileNetworkBehaviour>() == null)
            {
                Debug.LogError("El prefab asignado necesita TrashPileNetworkBehaviour.", trashPilePrefab);
                return false;
            }

            if (!useRandomBatches && (spawnPoints == null || spawnPoints.Length == 0))
            {
                Debug.LogError("Añade al menos un punto de aparición hijo de SoilArea.", this);
                return false;
            }

            return true;
        }

        private TrashSpawnSettings ResolveSettings()
        {
            if (spawnSettings != null)
                return spawnSettings;

            var catalog = CatalogLookup.ResolveActiveCatalog();
            return catalog != null ? catalog.TrashSpawn : null;
        }

        private ScrapDefinition PickScrap()
        {
            var catalog = CatalogLookup.ResolveActiveCatalog();
            if (catalog?.Scraps == null || catalog.Scraps.Length == 0)
                return null;

            var total = 0f;
            foreach (var scrap in catalog.Scraps)
            {
                if (scrap != null)
                    total += Mathf.Max(0f, scrap.SpawnWeight);
            }

            if (total <= 0f)
                return catalog.Scraps[0];

            var roll = (float)rng.NextDouble() * total;
            foreach (var scrap in catalog.Scraps)
            {
                if (scrap == null) continue;
                roll -= Mathf.Max(0f, scrap.SpawnWeight);
                if (roll <= 0f)
                    return scrap;
            }

            return catalog.Scraps[0];
        }

        private System.Random CreateRng(TrashSpawnSettings settings)
        {
            if (settings != null && !settings.UseRandomSeed)
                return new System.Random(settings.RandomSeed);
            return new System.Random();
        }

        private Vector3 RandomPointInBounds(Bounds bounds)
        {
            var x = Mathf.Lerp(bounds.min.x + areaPadding, bounds.max.x - areaPadding, (float)rng.NextDouble());
            var z = Mathf.Lerp(bounds.min.z + areaPadding, bounds.max.z - areaPadding, (float)rng.NextDouble());
            return new Vector3(x, bounds.max.y, z);
        }

        private Vector3 RandomOffset(float radius, float spacing, int index)
        {
            var angle = (float)rng.NextDouble() * Mathf.PI * 2f;
            var distance = spacing * (0.4f + (float)rng.NextDouble()) + index * 0.05f;
            distance = Mathf.Min(distance, radius);
            return new Vector3(Mathf.Cos(angle) * distance, 0f, Mathf.Sin(angle) * distance);
        }

        [Server]
        private void CleanupCollectedPiles()
        {
            for (var i = spawnedPiles.Count - 1; i >= 0; i--)
            {
                var pileObject = spawnedPiles[i];
                if (pileObject == null)
                {
                    spawnedPiles.RemoveAt(i);
                    continue;
                }

                var pile = pileObject.GetComponent<TrashPileNetworkBehaviour>();
                if (pile != null && pile.IsCollected)
                {
                    NetworkServer.Destroy(pileObject);
                    spawnedPiles.RemoveAt(i);
                }
            }
        }
    }
}
