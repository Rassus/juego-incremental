using System.Collections;
using System.Collections.Generic;
using Mirror;
using UnityEngine;

namespace Incremental.Frontend.Gameplay
{
    [RequireComponent(typeof(NetworkIdentity))]
    [RequireComponent(typeof(Collider))]
    [RequireComponent(typeof(WorldInteractable))]
    public sealed class RefineryNetworkBehaviour : NetworkBehaviour
    {
        [SerializeField, Min(1)] private int maximumTrashPerBatch = 10;
        [SerializeField, Min(0.1f)] private float processingDurationSeconds = 3f;
        [SerializeField, Min(1)] private int scrapPerTrash = 1;
        [SerializeField] private GameObject scrapPickupPrefab;
        [SerializeField] private Transform outputPoint;
        [SerializeField, Min(0.1f)] private float ejectionDurationSeconds = 0.75f;
        [SerializeField, Min(0f)] private float ejectionDistance = 0.8f;
        [SerializeField, Min(0f)] private float ejectionArcHeight = 0.5f;
        [SerializeField, Min(0f)] private float ejectionDropDistance = 0.8f;

        [SyncVar] private int storedTrash;
        [SyncVar] private bool isProcessing;

        private bool hasLoggedSetupError;

        public int StoredTrash => storedTrash;
        public int MaximumTrashPerBatch => maximumTrashPerBatch;
        public bool IsProcessing => isProcessing;

        [Server]
        public void ServerTryDepositTrash(PlayerTrashInventoryNetworkBehaviour inventory)
        {
            if (isProcessing || inventory == null)
                return;

            if (!HasValidOutputSetup())
                return;

            if (storedTrash == 0)
            {
                storedTrash = inventory.ServerTakeTrash(maximumTrashPerBatch);
                if (storedTrash == 0)
                    return;
            }

            isProcessing = true;
            StartCoroutine(ProcessBatch());
        }

        private IEnumerator ProcessBatch()
        {
            yield return new WaitForSeconds(Mathf.Max(0.1f, processingDurationSeconds));

            if (!isServer || storedTrash <= 0)
            {
                isProcessing = false;
                yield break;
            }

            var outputAmount = (long)storedTrash * scrapPerTrash;
            if (outputAmount > int.MaxValue)
            {
                Debug.LogError(
                    "La cantidad de chatarra calculada supera el límite permitido.",
                    this);
                isProcessing = false;
                yield break;
            }

            var pickupObject = Instantiate(
                scrapPickupPrefab,
                outputPoint.position,
                scrapPickupPrefab.transform.rotation);
            var pickup = pickupObject.GetComponent<ScrapPickupNetworkBehaviour>();
            var ejectionDirection = Vector3.ProjectOnPlane(
                outputPoint.position - transform.position,
                Vector3.up);
            if (ejectionDirection.sqrMagnitude < 0.001f)
                ejectionDirection = outputPoint.forward;

            if (!pickup.ConfigureForSpawn(
                    (int)outputAmount,
                    ejectionDirection,
                    ejectionDurationSeconds,
                    ejectionDistance,
                    ejectionArcHeight,
                    ejectionDropDistance))
            {
                Destroy(pickupObject);
                isProcessing = false;
                yield break;
            }

            NetworkServer.Spawn(pickupObject);

            storedTrash = 0;
            isProcessing = false;
        }

        private bool HasValidOutputSetup()
        {
            var networkManager = NetworkManager.singleton;
            if (networkManager == null)
                return LogSetupError("No se encontró el NetworkManager de Mirror.");

            if (scrapPickupPrefab == null || !scrapPickupPrefab.activeSelf)
                return LogSetupError("Asigna un prefab activo en Scrap Pickup Prefab.");

            var identity = scrapPickupPrefab.GetComponent<NetworkIdentity>();
            if (identity == null)
                return LogSetupError("El prefab de chatarra necesita un NetworkIdentity.");

            if (identity.assetId == 0)
                return LogSetupError(
                    "El NetworkIdentity de ScrapPickUp tiene Asset ID 0. Abre y guarda el prefab " +
                    "en Unity para que Mirror genere su Asset ID.");

            if (scrapPickupPrefab.GetComponent<ScrapPickupNetworkBehaviour>() == null)
                return LogSetupError(
                    "El prefab de chatarra necesita ScrapPickupNetworkBehaviour.");

            if (networkManager.spawnPrefabs == null ||
                !networkManager.spawnPrefabs.Contains(scrapPickupPrefab))
            {
                return LogSetupError(
                    "Agrega ScrapPickUp a Spawnable Prefabs del NetworkManager.");
            }

            if (outputPoint == null)
                return LogSetupError("Asigna el objeto de salida en Output Point.");

            if ((long)Mathf.Max(1, maximumTrashPerBatch) *
                Mathf.Max(1, scrapPerTrash) > int.MaxValue)
            {
                return LogSetupError("La configuración de la refinería supera el máximo de chatarra.");
            }

            return true;
        }

        private bool LogSetupError(string message)
        {
            if (!hasLoggedSetupError)
            {
                Debug.LogError($"Refinery no puede producir chatarra: {message}", this);
                hasLoggedSetupError = true;
            }

            return false;
        }
    }
}
