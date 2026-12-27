using UnityEngine;
using UnityEngine.SceneManagement;
using Incremental.Frontend.UI;

namespace Incremental.Frontend.Gameplay
{
    public sealed class GameplayPauseMenuController : MonoBehaviour
    {
        [SerializeField] private GameObject pauseMenuPanel;
        [SerializeField] private string mainMenuSceneName = "MainMenu";

        private bool isPaused;
        private float previousTimeScale = 1f;

        private void Awake()
        {
            if (pauseMenuPanel == null)
            {
                Debug.LogError("GameplayPauseMenuController requiere el panel de pausa asignado.", this);
                enabled = false;
                return;
            }

            pauseMenuPanel.SetActive(false);
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (isPaused)
                    ResumeGame();
                else
                    OpenPauseMenu();
            }
        }

        private void OnDestroy()
        {
            RestoreTimeScale();
        }

        public void OpenPauseMenu()
        {
            if (pauseMenuPanel == null || isPaused)
                return;

            previousTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            isPaused = true;
            pauseMenuPanel.SetActive(true);
        }

        public void ResumeGame()
        {
            if (pauseMenuPanel != null)
                pauseMenuPanel.SetActive(false);

            RestoreTimeScale();
        }

        public void ReturnToLobby()
        {
            if (!Application.CanStreamedLevelBeLoaded(mainMenuSceneName))
            {
                Debug.LogError(
                    $"No se puede volver al lobby: la escena '{mainMenuSceneName}' no está incluida " +
                    "en Build Settings.",
                    this);
                return;
            }

            PanelNavigator.ShowHostRoomOnNextLoad();
            RestoreTimeScale();
            SceneManager.LoadScene(mainMenuSceneName);
        }

        private void RestoreTimeScale()
        {
            if (!isPaused)
                return;

            Time.timeScale = previousTimeScale;
            isPaused = false;
        }
    }
}
