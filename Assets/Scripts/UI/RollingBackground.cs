using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(RawImage))]
public class ScrollingBackground : MonoBehaviour
{
    [Tooltip("How fast it scrolls, in image widths per second. Positive = moves right, negative = left.")]
    public float speed = 0.02f;

    [Tooltip("Keeps the image's proportions instead of squashing the whole image onto the screen.")]
    public bool keepAspect = true;

    RawImage image;
    RectTransform rect;

    void Awake()
    {
        image = GetComponent<RawImage>();
        rect = (RectTransform)transform;
    }

    void Update()
    {
        Rect uv = image.uvRect;

        if (keepAspect && image.texture != null && rect.rect.height > 0f)
        {
            float screenAspect = rect.rect.width / rect.rect.height;
            float imageAspect = (float)image.texture.width / image.texture.height;
            uv.width = screenAspect / imageAspect;   // how much of the image fits across the screen
            uv.height = 1f;
        }

        uv.x = Mathf.Repeat(uv.x - speed * Time.unscaledDeltaTime, 1f);

        image.uvRect = uv;
    }
}