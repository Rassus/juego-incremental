using UnityEngine;
using UnityEngine.SceneManagement;

namespace Incremental.Frontend.UI
{
    public sealed class LocalGameLauncher : MonoBehaviour
    {
        [SerializeField] private string gameplaySceneName = "Gameplay";

        public void StartLocalGame()
        {
            if (!Application.CanStreamedLevelBeLoaded(gameplaySceneName))
            {
                Debug.LogError(
                    $"No se puede cargar la escena '{gameplaySceneName}'. " +
                    "Agrégala a la lista de escenas del Build Profile.",
                    this);
                return;
            }

            SceneManager.LoadScene(gameplaySceneName);
        }
    }
}
