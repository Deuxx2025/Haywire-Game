using UnityEngine;
using UnityEngine.Audio;

// The player's volume settings, saved between sessions (PlayerPrefs).
// Music can never be louder than Sound. Lowering Sound below Music turns the music down too.
public static class VolumeSettings
{
    // Names of the exposed parameters in the Audio Mixer
    public const string MusicParameter = "MusicVolume";
    public const string SoundParameter = "SoundVolume";

    const string MusicKey = "MusicVolume";
    const string SoundKey = "SoundVolume";

    // 0 to 1
    public static float Music
    {
        get => PlayerPrefs.GetFloat(MusicKey, 0.8f);
        set => PlayerPrefs.SetFloat(MusicKey, Mathf.Clamp01(value));
    }

    public static float Sound
    {
        get => PlayerPrefs.GetFloat(SoundKey, 0.8f);
        set => PlayerPrefs.SetFloat(SoundKey, Mathf.Clamp01(value));
    }

    public static float EffectiveMusic => Mathf.Min(Music, Sound);

    public static void Apply(AudioMixer mixer)
    {
        if (mixer == null) return;

        mixer.SetFloat(MusicParameter, ToDecibels(EffectiveMusic));
        mixer.SetFloat(SoundParameter, ToDecibels(Sound));
    }

    public static void Save()
    {
        PlayerPrefs.Save();
    }

    static float ToDecibels(float volume)
    {
        return volume <= 0.0001f ? -80f : Mathf.Log10(volume) * 20f;
    }
}