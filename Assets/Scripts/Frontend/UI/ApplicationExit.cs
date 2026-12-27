using UnityEngine;

namespace Incremental.Frontend.UI
{
    public sealed class ApplicationExit : MonoBehaviour
    {
        public void QuitApplication()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
