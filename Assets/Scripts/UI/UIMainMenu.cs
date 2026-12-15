using UnityEngine;
using UnityEngine.SceneManagement;

namespace FusionCasualMMO
{
    public class UIMainMenu : MonoBehaviour
    {
        public void LoadGame()
        {
            SceneManager.LoadScene("Game");
        }

        public void QuitGame()
        {
            Application.Quit();

#if UNITY_EDITOR
            UnityEditor.EditorApplication.ExitPlaymode();
#endif
        }

        private void OnEnable()
        {
            // Ensure the cursor is visible when coming back from the game
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            if (ApplicationSettings.IsBatchMode)
            {
                LoadGame();
            }
        }
    }
}
