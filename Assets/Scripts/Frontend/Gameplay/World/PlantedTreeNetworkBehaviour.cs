using Mirror;
using UnityEngine;

namespace Incremental.Frontend.Gameplay
{
    [RequireComponent(typeof(NetworkIdentity))]
    public sealed class PlantedTreeNetworkBehaviour : NetworkBehaviour
    {
        [SerializeField] private string treeId = "ceiba_joven";
        [SerializeField, Min(0.1f)] private float growthSeconds = 20f;
        [SerializeField, Min(0.1f)] private float matureScale = 1f;

        [SyncVar] private float growth01;

        public static GameObject Prefab { get; set; }

        public override void OnStartServer()
        {
            base.OnStartServer();
            growth01 = 0f;
            ApplyScale();
        }

        [Server]
        public void ServerConfigure(string plantedTreeId, float duration, float scale)
        {
            treeId = plantedTreeId;
            growthSeconds = Mathf.Max(0.1f, duration);
            matureScale = Mathf.Max(0.1f, scale);
        }

        private void Update()
        {
            if (isServer && growth01 < 1f)
                growth01 = Mathf.Min(1f, growth01 + Time.deltaTime / Mathf.Max(0.1f, growthSeconds));

            ApplyScale();
        }

        private void ApplyScale()
        {
            var scale = Mathf.Lerp(0.25f, matureScale, growth01);
            transform.localScale = Vector3.one * scale;
        }

        [Server]
        public static bool ServerSpawn(string plantedTreeId, Vector3 position)
        {
            if (Prefab == null)
            {
                Debug.LogError("No hay prefab de árbol plantado asignado.");
                return false;
            }

            var catalog = Incremental.Backend.Definitions.CatalogLookup.ResolveActiveCatalog();
            var definition = Incremental.Backend.Definitions.CatalogLookup.FindTree(catalog, plantedTreeId);
            var instance = Instantiate(Prefab, position, Quaternion.identity);
            var tree = instance.GetComponent<PlantedTreeNetworkBehaviour>();
            if (tree != null && definition != null)
                tree.ServerConfigure(definition.Id, definition.GrowthSeconds, definition.Size);
            NetworkServer.Spawn(instance);
            return true;
        }
    }
}
