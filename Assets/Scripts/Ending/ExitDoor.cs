using UnityEngine;

// Put on the exit door, with a Collider2D set to Is Trigger.
// When the player walks into it, the escape ending starts.
[RequireComponent(typeof(Collider2D))]
public class ExitDoor : MonoBehaviour
{
    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.isTrigger) return;   // the player's weapons don't count, only their body
        if (other.GetComponentInParent<MeowlMovement>() == null) return;

        if (GameEndManager.Instance != null)
            GameEndManager.Instance.PlayerEscaped();
    }
}