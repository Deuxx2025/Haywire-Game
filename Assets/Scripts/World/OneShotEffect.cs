using UnityEngine;

public class OneShotEffect : MonoBehaviour
{
    [Tooltip("Seconds before it disappears. 0 = the length of its animation.")]
    public float lifetime = 0f;

    void Start()
    {
        float time = lifetime > 0f ? lifetime : AnimationLength();
        Destroy(gameObject, time);
    }

    float AnimationLength()
    {
        Animator animator = GetComponentInChildren<Animator>();

        if (animator == null || animator.runtimeAnimatorController == null)
            return 1f;

        float longest = 0f;
        foreach (AnimationClip clip in animator.runtimeAnimatorController.animationClips)
            longest = Mathf.Max(longest, clip.length);

        return longest > 0f ? longest : 1f;
    }
}