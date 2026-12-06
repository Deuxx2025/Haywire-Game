using UnityEngine;

[DefaultExecutionOrder(100)]
public class ParallaxLayer : MonoBehaviour
{
    [Tooltip("0 = fixed on screen, 1 = scrolls with the world")]
    public Vector2 parallaxSpeed = new Vector2(0.5f, 0.5f);

    private Transform cam;
    private Vector3 startPos;
    private Vector3 camStartPos;

    void Start()
    {
        if (Camera.main == null)
        {
            Debug.LogError("ParallaxLayer could not find the Main Camera.");
            enabled = false;
            return;
        }

        cam = Camera.main.transform;
        startPos = transform.position;
        camStartPos = cam.position;
    }

    void LateUpdate()
    {
        Vector3 camDelta = cam.position - camStartPos;

        transform.position = new Vector3(
            startPos.x + camDelta.x * (1f - parallaxSpeed.x),
            startPos.y + camDelta.y * (1f - parallaxSpeed.y),
            startPos.z);
    }
}