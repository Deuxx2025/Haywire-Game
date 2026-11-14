using UnityEditor.Callbacks;
using UnityEngine;

public class PigPet : Pet
{
    [Header("Movement")]
    public float moveSpeed = 6f;

    public LayerMask EnemyLayer;
    private Rigidbody2D _rb;
    public float spawnMargin = 2.1f;

    public override void Init(Transform playerTransform)
    {
        base.Init(playerTransform);

        Camera cam = Camera.main;
        float halfWidth = cam.orthographicSize * cam.aspect;
        float side = Random.value < 0.5f ? -1f : 1f;
        float x = cam.transform.position.x + side * (halfWidth + spawnMargin);

        transform.position = new Vector3(x, player.position.y, 0);
        _rb.linearVelocity = Vector2.zero;
    }

    void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
    }
}
