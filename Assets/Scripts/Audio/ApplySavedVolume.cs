using UnityEngine;
using UnityEngine.Audio;

public class ApplySavedVolume : MonoBehaviour
{
    public AudioMixer mixer;

    void Start()
    {
        VolumeSettings.Apply(mixer);
    }
}