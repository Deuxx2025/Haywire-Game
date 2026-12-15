using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Baseball Bat, Trowel, Pitchfork. Attacks toward the mouse.
//   Slash:  hits everything inside an arc (Slash Arc) up to Range
//   Pierce: hits everything inside a thin box (Pierce Width) up to Range
// Each enemy is hit at most once per attack.
public class MeleeWeapon : PlayerWeapon
{
    [Header("Melee")]
    [Tooltip("Layers that can be hit: Enemy and Flying Enemy.")]
    public LayerMask enemyLayers;

    [Tooltip("Child object with a SpriteRenderer + Animator that has \"Slash\" and \"Pierce\" states.")]
    public Animator attackEffect;

    [Tooltip("Length of the attack sprite at scale 1, in world units (sprite width in pixels / Pixels Per Unit). " +
             "Used to stretch the animation to the weapon's Range.")]
    public float effectBaseLength = 1f;

    float nextAttackTime;
    SpriteRenderer effectRenderer;
    Coroutine hideEffect;
    readonly HashSet<Enemy> hitThisAttack = new HashSet<Enemy>();

    protected override WeaponData SelectedFromLoadout => WeaponLoadout.selectedMelee;

    protected override void Awake()
    {
        base.Awake();

        if (attackEffect != null)
        {
            effectRenderer = attackEffect.GetComponent<SpriteRenderer>();
            if (effectRenderer != null) effectRenderer.enabled = false;
        }
    }

    void OnDisable()
    {
        // Switched weapons mid-swing: hide the effect
        if (effectRenderer != null) effectRenderer.enabled = false;
    }

    void Update()
    {
        // Clicking a shop card or a pause menu button mustn't swing the weapon
        if (data == null || RoundShop.IsOpen || PauseMenu.IsPaused) return;

        UpdateAim();

        if (Input.GetMouseButtonDown(0) && Time.time >= nextAttackTime)
            StartCoroutine(Attack(aimDirection));
    }

    IEnumerator Attack(Vector2 direction)
    {
        nextAttackTime = Time.time + data.cooldown;

        PlayEffect(direction);

        // Lets the hit land on the animation's impact frame
        if (data.hitDelay > 0f)
            yield return new WaitForSeconds(data.hitDelay);

        DealDamage(direction);
    }

    void DealDamage(Vector2 direction)
    {
        hitThisAttack.Clear();
        Vector2 origin = AimOrigin;
        bool pierce = data.type == WeaponType.Pierce;

        Collider2D[] hits = pierce
            ? Physics2D.OverlapBoxAll(
                origin + direction * (data.range * 0.5f),
                new Vector2(data.range, data.pierceWidth),
                AimAngle(direction),
                enemyLayers)
            : Physics2D.OverlapCircleAll(origin, data.range, enemyLayers);

        bool hitAny = false;

        foreach (Collider2D hit in hits)
        {
            Enemy enemy = hit.GetComponentInParent<Enemy>();
            if (enemy == null) continue;

            Vector2 toEnemy = (Vector2)hit.bounds.center - origin;

            // Slash: only enemies inside the arc in front of the swing
            if (!pierce && Vector2.Angle(direction, toEnemy) > data.slashArc * 0.5f)
                continue;

            if (!hitThisAttack.Add(enemy)) continue;   // already hit by this attack

            // Pierce pushes straight along the thrust, Slash pushes away from the player
            Vector2 push = pierce || toEnemy.sqrMagnitude < 0.0001f ? direction : toEnemy;
            HitEnemy(enemy, push);
            hitAny = true;
        }
        if (hitAny)
            SoundManager.Play(data.hitSound, 1f, 0.08f);
    }

    void PlayEffect(Vector2 direction)
    {
        if (attackEffect == null || effectRenderer == null) return;

        Transform fx = attackEffect.transform;
        float stretch = data.range / Mathf.Max(effectBaseLength, 0.01f);
        float flip = direction.x < 0f ? -1f : 1f;   // keeps the sprite the right way up when aiming left

        fx.position = AimOrigin + direction * (data.range * 0.5f);
        fx.rotation = Quaternion.Euler(0f, 0f, AimAngle(direction));

        // Pierce only gets longer, Slash grows in both directions
        fx.localScale = data.type == WeaponType.Pierce
            ? new Vector3(stretch, flip, 1f)
            : new Vector3(stretch, stretch * flip, 1f);

        effectRenderer.enabled = true;
        attackEffect.Play(data.type == WeaponType.Pierce ? "Pierce" : "Slash", 0, 0f);

        if (hideEffect != null) StopCoroutine(hideEffect);
        hideEffect = StartCoroutine(HideEffectWhenDone());
    }

    IEnumerator HideEffectWhenDone()
    {
        yield return null;   // the Animator reports the new state's length from the next frame
        yield return new WaitForSeconds(attackEffect.GetCurrentAnimatorStateInfo(0).length);
        effectRenderer.enabled = false;
    }

    // Red outline of the hit area when the weapon is selected
    void OnDrawGizmosSelected()
    {
        if (data == null) return;

        Vector3 origin = player != null ? player.position : transform.position;
        Gizmos.color = new Color(1f, 0.3f, 0.3f, 0.6f);

        if (data.type == WeaponType.Pierce)
        {
            Gizmos.matrix = Matrix4x4.TRS(
                origin + (Vector3)(aimDirection * data.range * 0.5f),
                Quaternion.Euler(0f, 0f, AimAngle(aimDirection)),
                Vector3.one);
            Gizmos.DrawWireCube(Vector3.zero, new Vector3(data.range, data.pierceWidth, 0f));
        }
        else
        {
            Gizmos.DrawWireSphere(origin, data.range);
        }
    }
}