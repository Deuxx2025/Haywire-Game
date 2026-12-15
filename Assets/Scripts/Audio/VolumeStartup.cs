using System.Collections;
using UnityEngine;
using UnityEngine.Audio;

// Applies the saved Music and Sound volumes as soon as the game starts, in any scene.

public class VolumeStartup : MonoBehaviour
{
    const string MixerName = "GameMixer";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Create()
    {
        new GameObject("VolumeStartup").AddComponent<VolumeStartup>();
    }

    IEnumerator Start()
    {
        // The Audio Mixer ignores changes made too early, so wait one frame
        yield return null;

        AudioMixer mixer = Resources.Load<AudioMixer>(MixerName);

        if (mixer != null)
            VolumeSettings.Apply(mixer);
        else
            Debug.LogWarning($"VolumeStartup: '{MixerName}' wasn't found in a Resources folder, so saved volumes weren't applied.");

        Destroy(gameObject);
    }
}