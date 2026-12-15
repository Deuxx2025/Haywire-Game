using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

// Plays one-shot sound effects from any script:   SoundManager.Play(clip);
// Nothing needs to be placed in a scene: it creates itself the first time it's used
// and stays alive between scenes.
//
// Sounds go through the "Sound" group of the GameMixer, so the Sound slider controls them.
// For that, the GameMixer asset must be inside a Resources folder (e.g. Assets/Audio/Resources/GameMixer).
public static class SoundManager
{
    const string MixerName = "GameMixer";   // name of the Audio Mixer asset in a Resources folder
    const string SoundGroupName = "Sounds";  // its group for sound effects
    const int Voices = 16;                  // how many sounds can play at the same time

    // The same sound started twice within this many seconds only plays once
    // (stops 20 enemies dying in the same frame from being 20x as loud)
    const float SameClipCooldown = 0.04f;

    static AudioSource[] sources;
    static int next;
    static readonly Dictionary<AudioClip, float> lastPlayed = new Dictionary<AudioClip, float>();

    // volume: 0 to 1. pitchVariation: e.g. 0.1 = random pitch between 0.9 and 1.1,
    // so sounds that repeat a lot (shots, hits) don't sound identical every time.
    public static void Play(AudioClip clip, float volume = 1f, float pitchVariation = 0f)
    {
        if (clip == null) return;   // no sound assigned: nothing to do

        float now = Time.unscaledTime;
        if (lastPlayed.TryGetValue(clip, out float last) && now >= last && now - last < SameClipCooldown)
            return;
        lastPlayed[clip] = now;

        if (sources == null || sources[0] == null) Create();

        AudioSource source = FreeSource();
        source.clip = clip;
        source.volume = volume;
        source.pitch = 1f + Random.Range(-pitchVariation, pitchVariation);
        source.Play();
    }

    // A source that isn't playing, or the oldest one if they're all busy
    static AudioSource FreeSource()
    {
        for (int i = 0; i < sources.Length; i++)
        {
            AudioSource candidate = sources[(next + i) % sources.Length];
            if (!candidate.isPlaying)
            {
                next = (next + i + 1) % sources.Length;
                return candidate;
            }
        }

        AudioSource oldest = sources[next];
        next = (next + 1) % sources.Length;
        return oldest;
    }

    static void Create()
    {
        GameObject root = new GameObject("SoundManager");
        Object.DontDestroyOnLoad(root);

        AudioMixerGroup group = null;
        AudioMixer mixer = Resources.Load<AudioMixer>(MixerName);

        if (mixer != null)
        {
            AudioMixerGroup[] groups = mixer.FindMatchingGroups(SoundGroupName);
            if (groups.Length > 0) group = groups[0];
        }

        if (group == null)
            Debug.LogWarning($"SoundManager: couldn't find the '{SoundGroupName}' group of '{MixerName}' in a Resources folder. " +
                             "Sounds will play, but the Sound slider won't affect them.");

        sources = new AudioSource[Voices];
        for (int i = 0; i < Voices; i++)
        {
            AudioSource source = root.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;   // 2D: same volume wherever it happens
            source.outputAudioMixerGroup = group;
            sources[i] = source;
        }
    }
}