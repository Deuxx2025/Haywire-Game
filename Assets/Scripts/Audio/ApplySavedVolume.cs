using UnityEngine;
using UnityEngine.Audio;

// Put one in the MainMenu and Game scenes, so the saved volumes are used as soon as the game starts.
// (It applies them in Start because the Audio Mixer ignores changes made in Awake.)
public class ApplySavedVolume : MonoBehaviour
{
    public AudioMixer mixer;

    void Start()
    {
        VolumeSettings.Apply(mixer);
    }
}