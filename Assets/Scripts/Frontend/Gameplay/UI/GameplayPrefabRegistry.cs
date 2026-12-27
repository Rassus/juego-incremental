using UnityEngine;

namespace Incremental.Frontend.Gameplay
{
    public sealed class GameplayPrefabRegistry : MonoBehaviour
    {
        [SerializeField] private GameObject helperRobotPrefab;
        [SerializeField] private GameObject plantedTreePrefab;

        private void Awake()
        {
            HelperRobotNetworkBehaviour.Prefab = helperRobotPrefab;
            PlantedTreeNetworkBehaviour.Prefab = plantedTreePrefab;
        }
    }
}
