using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class ExitDoor : MonoBehaviour
{
    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.isTrigger) return;   // the player's weapons don't count
        if (other.GetComponentInParent<MeowlMovement>() == null) return;

        if (GameEndManager.Instance != null)
            GameEndManager.Instance.PlayerEscaped();
    }
}