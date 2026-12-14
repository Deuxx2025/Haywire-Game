using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Black wipe between scenes:
//   1. slides in from the right until the screen is black
//   2. loads the new scene behind it (the loading hitch happens while it's black)
//   3. slides out to the left, uncovering the new scene from the right
//
// Use SceneTransition.LoadScene("SceneName") instead of SceneManager.LoadScene("SceneName").
// Nothing needs to be placed in any scene: it creates itself the first time it's used
// and stays alive between scenes.
public class SceneTransition : MonoBehaviour
{
    // Settings
    public static float CoverDuration = 0.35f;    // seconds to slide in
    public static float RevealDuration = 0.35f;   // seconds to slide out
    public static Color WipeColor = Color.black;

    // After loading, the reveal waits until the new scene runs smoothly:
    public static int SmoothFramesNeeded = 3;         // this many fast frames in a row
    public static float SmoothFrameTime = 1f / 30f;   // a frame counts as "fast" under this many seconds
    public static float MaxSettleTime = 1f;           // but never waits longer than this

    // The animation never advances more than this per frame, so a slow frame can't make it jump
    const float MaxStep = 1f / 30f;

    static SceneTransition instance;

    RectTransform canvasRect;
    RectTransform wipe;
    Image wipeImage;
    bool busy;

    public static bool IsTransitioning => instance != null && instance.busy;

    public static void LoadScene(string sceneName)
    {
        if (instance == null) Create();
        if (instance.busy) return;   // already changing scene: ignore double clicks

        instance.StartCoroutine(instance.Run(sceneName, 0f));
    }

    // Same, but the screen FADES to black over fadeDuration seconds instead of the wipe sliding in
    // (the escape ending). The new scene is still revealed with the wipe sliding out to the left.
    public static void FadeAndLoad(string sceneName, float fadeDuration)
    {
        if (instance == null) Create();
        if (instance.busy) return;

        instance.StartCoroutine(instance.Run(sceneName, fadeDuration));
    }

    // Builds its own Canvas and black Image in code
    static void Create()
    {
        GameObject root = new GameObject("SceneTransition");
        DontDestroyOnLoad(root);
        instance = root.AddComponent<SceneTransition>();

        Canvas canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;            // above all other UI
        root.AddComponent<GraphicRaycaster>(); // blocks clicks while the screen is covered

        GameObject wipeObject = new GameObject("Wipe", typeof(RectTransform), typeof(Image));
        wipeObject.transform.SetParent(root.transform, false);
        wipeObject.GetComponent<Image>().color = WipeColor;

        RectTransform rect = (RectTransform)wipeObject.transform;
        rect.anchorMin = Vector2.zero;         // fills the whole screen
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        instance.canvasRect = (RectTransform)root.transform;
        instance.wipe = rect;
        instance.wipeImage = wipeObject.GetComponent<Image>();
        wipeObject.SetActive(false);
    }

    IEnumerator Run(string sceneName, float fadeDuration)
    {
        busy = true;
        wipe.gameObject.SetActive(true);

        // 1. Cover the screen: fade in place, or slide in from the right
        if (fadeDuration > 0f)
        {
            SetPosition(0f);
            yield return Fade(0f, 1f, fadeDuration);
        }
        else
        {
            SetAlpha(1f);
            yield return Slide(1f, 0f, CoverDuration);
        }

        // 2. Load while the screen is black
        AsyncOperation load = SceneManager.LoadSceneAsync(sceneName);

        if (load != null)
        {
            while (!load.isDone)
                yield return null;

            Time.timeScale = 1f;   // in case the old scene was paused (shop, hit freeze)

            // The new scene's first frames are slow (Awake/Start, textures...): wait them out behind the black
            yield return WaitForSmoothFrames();
        }
        // (If the scene doesn't exist, Unity has already logged why. Just uncover the old scene.)

        // 3. Out to the left
        yield return Slide(0f, -1f, RevealDuration);

        wipe.gameObject.SetActive(false);
        busy = false;
    }

    IEnumerator WaitForSmoothFrames()
    {
        float giveUpAt = Time.realtimeSinceStartup + MaxSettleTime;
        int smoothFrames = 0;

        while (smoothFrames < SmoothFramesNeeded && Time.realtimeSinceStartup < giveUpAt)
        {
            yield return null;
            smoothFrames = Time.unscaledDeltaTime <= SmoothFrameTime ? smoothFrames + 1 : 0;
        }
    }

    // Position in screen widths: 1 = off to the right, 0 = covering, -1 = off to the left
    IEnumerator Slide(float from, float to, float duration)
    {
        float t = 0f;

        while (t < duration)
        {
            // Real time (works while paused), capped so one slow frame doesn't skip part of the slide
            t += Mathf.Min(Time.unscaledDeltaTime, MaxStep);
            float p = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / duration));
            SetPosition(Mathf.Lerp(from, to, p));
            yield return null;
        }

        SetPosition(to);
    }

    IEnumerator Fade(float from, float to, float duration)
    {
        float t = 0f;

        while (t < duration)
        {
            t += Mathf.Min(Time.unscaledDeltaTime, MaxStep);
            SetAlpha(Mathf.Lerp(from, to, Mathf.Clamp01(t / duration)));
            yield return null;
        }

        SetAlpha(to);
    }

    void SetPosition(float screens)
    {
        float width = canvasRect.rect.width > 0f ? canvasRect.rect.width : Screen.width;
        wipe.anchoredPosition = new Vector2(width * screens, 0f);
    }

    void SetAlpha(float alpha)
    {
        wipeImage.color = new Color(WipeColor.r, WipeColor.g, WipeColor.b, alpha);
    }
}