using System.Collections;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

public class VolumeStartup : MonoBehaviour
{
    const string MixerName = "GameMixer";

    static AudioMixer mixer;   // static reference: keeps the mixer from being unloaded

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Create()
    {
        GameObject root = new GameObject("VolumeStartup");
        DontDestroyOnLoad(root);
        root.AddComponent<VolumeStartup>();
    }

    void Awake()
    {
        mixer = Resources.Load<AudioMixer>(MixerName);

        if (mixer == null)
            Debug.LogWarning($"VolumeStartup: '{MixerName}' wasn't found in a Resources folder, so saved volumes won't be applied.");

        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    void Start()
    {
        StartCoroutine(ApplyNextFrame());   // the first scene
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        StartCoroutine(ApplyNextFrame());   // every scene after that
    }

    IEnumerator ApplyNextFrame()
    {
        // The Audio Mixer ignores changes made too early in a scene, so wait one frame
        yield return null;

        if (mixer != null)
            VolumeSettings.Apply(mixer);
    }
}