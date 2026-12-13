using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    public string gameSceneName = "Game";
    public string optionsSceneName = "OptionsMenu";

    public void StartGame() => SceneTransition.LoadScene(gameSceneName);

    public void OpenOptionsMenu() => SceneTransition.LoadScene(optionsSceneName);

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
