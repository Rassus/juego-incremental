using UnityEngine;

namespace Incremental.Frontend.Gameplay
{
    public sealed class WorldInteractable : MonoBehaviour
    {
        [SerializeField] private string prompt = "[E] Interactuar";

        public string Prompt => prompt;
    }
}
