using System.Collections.Generic;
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

        private bool hasSpawned;

        public override void OnStartServer()
        {
            base.OnStartServer();
            SpawnTrashPiles();
        }

        [Server]
        private void SpawnTrashPiles()
        {
            if (hasSpawned)
                return;

            var networkManager = NetworkManager.singleton;
            if (networkManager == null)
            {
                Debug.LogError(
                    "SoilAreaTrashSpawner no encontró el NetworkManager de Mirror.",
                    this);
                return;
            }

            if (trashPilePrefab == null)
            {
                Debug.LogError(
                    "Asigna el prefab de la pila de basura en SoilAreaTrashSpawner.",
                    this);
                return;
            }

            if (!networkManager.spawnPrefabs.Contains(trashPilePrefab))
            {
                Debug.LogError(
                    "Añade TrashPileTest a Spawnable Prefabs del NetworkManager antes de usarlo en SoilArea.",
                    this);
                return;
            }

            var prefabIdentity = trashPilePrefab.GetComponent<NetworkIdentity>();
            if (prefabIdentity == null || prefabIdentity.assetId == 0)
            {
                Debug.LogError(
                    "El prefab de basura necesita un NetworkIdentity con Asset ID asignado por Mirror.",
                    trashPilePrefab);
                return;
            }

            if (trashPilePrefab.GetComponent<TrashPileNetworkBehaviour>() == null)
            {
                Debug.LogError(
                    "El prefab asignado necesita TrashPileNetworkBehaviour.",
                    trashPilePrefab);
                return;
            }

            if (spawnPoints == null || spawnPoints.Length == 0)
            {
                Debug.LogError(
                    "Añade al menos un punto de aparición hijo de SoilArea.",
                    this);
                return;
            }

            var uniquePoints = new HashSet<Transform>();
            foreach (var spawnPoint in spawnPoints)
            {
                if (spawnPoint == null || !spawnPoint.IsChildOf(transform))
                {
                    Debug.LogError(
                        "Todos los puntos de basura deben existir y ser hijos de SoilArea.",
                        this);
                    return;
                }

                if (!uniquePoints.Add(spawnPoint))
                {
                    Debug.LogError(
                        $"El punto de aparición {spawnPoint.name} está asignado más de una vez.",
                        spawnPoint);
                    return;
                }
            }

            hasSpawned = true;
            foreach (var spawnPoint in spawnPoints)
            {
                var instance = Instantiate(trashPilePrefab);
                var pile = instance.GetComponent<TrashPileNetworkBehaviour>();
                pile.ConfigureSpawnPose(
                    spawnPoint.position,
                    trashPilePrefab.transform.rotation,
                    spawnPoint.position.y);
                NetworkServer.Spawn(instance);
            }
        }
    }
}
