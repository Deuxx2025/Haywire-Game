using TMPro;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

// The Options scene: a Music slider and a Sound slider. Changes are heard straight away and saved.
// Put it on an object in the Options scene (the Canvas works).
public class OptionsMenu : MonoBehaviour
{
    public AudioMixer mixer;
    public Slider musicSlider;
    public Slider soundSlider;

    [Header("Percentage texts (optional)")]
    public TMP_Text musicPercentText;
    public TMP_Text soundPercentText;

    [Tooltip("Scene the Back button returns to.")]
    public string mainMenuSceneName = "MainMenu";

    void Start()
    {
        // Show the saved values without triggering the listeners
        musicSlider.SetValueWithoutNotify(VolumeSettings.Music);
        soundSlider.SetValueWithoutNotify(VolumeSettings.Sound);

        musicSlider.onValueChanged.AddListener(OnMusicChanged);
        soundSlider.onValueChanged.AddListener(OnSoundChanged);

        VolumeSettings.Apply(mixer);
        UpdatePercentTexts();
    }

    void OnMusicChanged(float value)
    {
        VolumeSettings.Music = value;
        VolumeSettings.Apply(mixer);
        UpdatePercentTexts();
    }

    void OnSoundChanged(float value)
    {
        VolumeSettings.Sound = value;
        VolumeSettings.Apply(mixer);   // also turns the music down if Sound is now below it
        UpdatePercentTexts();
    }

    // Shows where each slider is, e.g. "80%"
    void UpdatePercentTexts()
    {
        if (musicPercentText != null)
            musicPercentText.text = Mathf.RoundToInt(musicSlider.value * 100f) + "%";

        if (soundPercentText != null)
            soundPercentText.text = Mathf.RoundToInt(soundSlider.value * 100f) + "%";
    }

    // Hook this to the Back button's On Click
    public void BackToMenu()
    {
        VolumeSettings.Save();
        SceneTransition.LoadScene(mainMenuSceneName);
    }
}