using UnityEngine;

public abstract class Pet : MonoBehaviour
{
    public float duration = 15f;
    public float cooldown = 20f;
    [SerializeField] protected LayerMask groundLayers;
    protected Transform player;

    public virtual void Init(Transform playerTransform)
    {
        player = playerTransform;
        if (duration > 0) Destroy(gameObject, duration);
    }

    protected bool TryGetGroundY(float x, out float groundY)
    {
        Vector2 origin = new Vector2(x, player.position.y + 5f);
        groundY = 0;
        float bestDist = float.PositiveInfinity;

        foreach (RaycastHit2D hit in Physics2D.RaycastAll(origin, Vector2.down, 40f, groundLayers))
        {
            if (hit.fraction <= 0f || hit.normal.y <= 0.5f) continue;

            float dist = Mathf.Abs(hit.point.y - player.position.y);
            if (dist < bestDist)
            {
                bestDist = dist;
                groundY = hit.point.y;
            }
        }

        return !float.IsNegativeInfinity(groundY);
    }
}