using UnityEngine;

// Put on a prefab with a LineRenderer. RangedWeapon spawns one per bullet:
// it draws a line from the muzzle to whatever the bullet hit, fades out quickly and deletes itself.
[RequireComponent(typeof(LineRenderer))]
public class BulletTracer : MonoBehaviour
{
    [Tooltip("Seconds the line stays visible.")]
    public float duration = 0.06f;

    LineRenderer line;
    Color startColor, endColor;
    float timeLeft;

    public void Show(Vector2 from, Vector2 to)
    {
        line = GetComponent<LineRenderer>();
        line.useWorldSpace = true;
        line.positionCount = 2;
        line.SetPosition(0, from);
        line.SetPosition(1, to);

        startColor = line.startColor;
        endColor = line.endColor;
        timeLeft = duration;
    }

    void Update()
    {
        if (line == null) return;

        timeLeft -= Time.deltaTime;
        float alpha = Mathf.Clamp01(timeLeft / duration);

        line.startColor = new Color(startColor.r, startColor.g, startColor.b, startColor.a * alpha);
        line.endColor = new Color(endColor.r, endColor.g, endColor.b, endColor.a * alpha);

        if (timeLeft <= 0f)
            Destroy(gameObject);
    }
}