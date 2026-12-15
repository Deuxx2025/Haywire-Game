using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Audio;

public class MainMenu : MonoBehaviour
{

    public AudioMixer mixer;

    public string gameSceneName = "Game";
    public string optionsSceneName = "OptionsMenu";

    void Start()
    {
        VolumeSettings.Apply(mixer);
    }

    public void StartGame()
    {
        SceneTransition.LoadScene(gameSceneName);
    }
     

    public void OpenOptionsMenu() => SceneTransition.LoadScene(optionsSceneName);

    public void loadVolume()
    {
        
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
