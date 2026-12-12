using UnityEngine;

// Put on the hit sprite prefab (a Sprite Renderer with your "hit" sprite).
// Pops in at a random angle, grows a little, then fades out and deletes itself.
// It runs on real time, so it keeps playing while HitFeedback freezes the game.
// Draw the sprite WHITE so it can be tinted (yellow for hits, white for kills).
[RequireComponent(typeof(SpriteRenderer))]
public class HitSpark : MonoBehaviour
{
    [Tooltip("Seconds it stays on screen (real time).")]
    public float duration = 0.15f;

    [Tooltip("Starting size compared with its final size. It pops up from this.")]
    public float startScale = 0.6f;

    SpriteRenderer spriteRenderer;
    Color color;
    float size;
    float age;

    public void Play(Color tint, float finalSize)
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        color = tint;
        size = finalSize;
        age = 0f;

        transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
        Apply(0f);
    }

    void Update()
    {
        if (spriteRenderer == null) return;

        age += Time.unscaledDeltaTime;
        float t = Mathf.Clamp01(age / duration);
        Apply(t);

        if (t >= 1f)
            Destroy(gameObject);
    }

    void Apply(float t)
    {
        // Fast pop, then settles at full size
        float grow = Mathf.Lerp(startScale, 1f, Mathf.Sqrt(t));
        transform.localScale = Vector3.one * size * grow;

        // Fully visible for the first half, then fades out
        float alpha = t < 0.5f ? 1f : Mathf.Lerp(1f, 0f, (t - 0.5f) * 2f);
        spriteRenderer.color = new Color(color.r, color.g, color.b, color.a * alpha);
    }
}