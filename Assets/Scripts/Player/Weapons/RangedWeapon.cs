using UnityEngine;
using TMPro;

// Pistol, Assault Rifle, Shotgun. Shoots toward the mouse.
// Bullets are instant (raycasts): each one damages the first enemy it meets, and the floor
// and walls stop it. Every Cone pellet is its own bullet, so an enemy hit by 2 pellets takes damage twice.
// Reloads automatically when empty, or early with R. The reload keeps going while the gun is put away.
public class RangedWeapon : PlayerWeapon
{
    [Header("Ranged")]
    [Tooltip("How far in front of the player (toward the mouse) bullets start and the shot sprite appears.")]
    public float muzzleDistance = 1f;

    [Tooltip("The shooting sprite. A child with a Sprite Renderer, pointing RIGHT. Flashes in front of the player on each shot.")]
    public SpriteRenderer shotEffect;

    [Tooltip("Seconds the shooting sprite stays visible.")]
    public float shotEffectDuration = 0.08f;

    [Tooltip("What bullets can hit: Enemy, Flying Enemy, and the floor/walls that stop them. " +
             "Leave Platform out so bullets pass through platforms.")]
    public LayerMask hitLayers;

    [Tooltip("Optional: a quick line drawn for each bullet.")]
    public BulletTracer tracerPrefab;

    [Header("UI")]
    public TMP_Text bulletsDisplay;
    public TMP_Text warningDisplay;

    [Header("Runtime (read only)")]
    public int bulletsLeft;
    public bool isReloading;

    float nextShotTime;
    float reloadDoneAt;
    float hideShotEffectAt;
    ContactFilter2D filter;
    readonly RaycastHit2D[] hitBuffer = new RaycastHit2D[16];

    protected override WeaponData SelectedFromLoadout => WeaponLoadout.selectedRanged;

    protected override void Awake()
    {
        filter = new ContactFilter2D();
        filter.SetLayerMask(hitLayers);
        filter.useTriggers = false;

        if (shotEffect != null) shotEffect.enabled = false;

        base.Awake();   // equips the weapon, which also fills in the bullet counter
    }

    void OnDisable()
    {
        // Switched weapons mid-shot: hide the shooting sprite
        if (shotEffect != null) shotEffect.enabled = false;
    }

    public override void Equip(WeaponData newWeapon)
    {
        base.Equip(newWeapon);
        bulletsLeft = data.magazineSize;
        isReloading = false;
        UpdateUI();
    }

    void Update()
    {
        // Clicking a shop card or a pause menu button mustn't fire the gun
        if (data == null || RoundShop.IsOpen || PauseMenu.IsPaused) return;

        UpdateAim();
        UpdateReload();

        if (shotEffect != null && shotEffect.enabled && Time.time >= hideShotEffectAt)
            shotEffect.enabled = false;

        // Assault Rifle: hold to fire. Others: one shot per click.
        bool fire = data.automatic ? Input.GetMouseButton(0) : Input.GetMouseButtonDown(0);
        if (fire) TryShoot();

        if (Input.GetKeyDown(KeyCode.R)) StartReload();

        UpdateUI();
    }

    void TryShoot()
    {
        if (isReloading || Time.time < nextShotTime) return;

        if (bulletsLeft <= 0)
        {
            StartReload();
            return;
        }

        nextShotTime = Time.time + data.timeBetweenShots;
        bulletsLeft--;
        Fire();

        if (bulletsLeft <= 0)
            StartReload();   // automatic reload when the magazine is empty
    }

    void StartReload()
    {
        if (isReloading || bulletsLeft >= data.magazineSize) return;

        isReloading = true;
        SoundManager.Play(data.reloadSound);
        reloadDoneAt = Time.time + data.reloadTime;
    }

    void UpdateReload()
    {
        // Uses a timestamp, so a reload started before switching weapons is done when you switch back
        if (isReloading && Time.time >= reloadDoneAt)
        {
            bulletsLeft = data.magazineSize;
            isReloading = false;
        }
    }

    void Fire()
    {
        SoundManager.Play(data.shootSound, 1f, 0.05f);

        Vector2 origin = AimOrigin + aimDirection * muzzleDistance;
        float aimAngle = AimAngle(aimDirection);

        ShowShotEffect(origin, aimAngle);

        if (data.shotPattern == ShotPattern.Cone && data.pellets > 1)
        {
            // Pellets spread evenly across the cone
            float step = data.spreadAngle / (data.pellets - 1);
            float first = aimAngle - data.spreadAngle * 0.5f;

            for (int i = 0; i < data.pellets; i++)
                FireBullet(origin, first + step * i);
        }
        else
        {
            // Straight, with optional random inaccuracy (Assault Rifle)
            float wobble = data.spreadAngle * 0.5f;
            FireBullet(origin, aimAngle + Random.Range(-wobble, wobble));
        }
    }

    // Flashes the shooting sprite in front of the player, pointing at the mouse
    void ShowShotEffect(Vector2 position, float angle)
    {
        if (shotEffect == null) return;

        shotEffect.transform.position = position;
        shotEffect.transform.rotation = Quaternion.Euler(0f, 0f, angle);
        shotEffect.flipY = aimDirection.x < 0f;   // stays the right way up when aiming left

        shotEffect.enabled = true;
        hideShotEffectAt = Time.time + shotEffectDuration;
    }

    void FireBullet(Vector2 origin, float angle)
    {
        Vector2 direction = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
        Vector2 end = origin + direction * data.shotRange;

        int count = Physics2D.Raycast(origin, direction, filter, hitBuffer, data.shotRange);

        // The closest thing that actually stops the bullet
        int closest = -1;
        for (int i = 0; i < count; i++)
        {
            if (hitBuffer[i].collider.usedByEffector) continue;   // one-way platform on the floor's layer

            if (closest < 0 || hitBuffer[i].distance < hitBuffer[closest].distance)
                closest = i;
        }

        if (closest >= 0)
        {
            end = hitBuffer[closest].point;

            Enemy enemy = hitBuffer[closest].collider.GetComponentInParent<Enemy>();
            if (enemy != null)
                HitEnemy(enemy, direction);
        }

        if (tracerPrefab != null)
            Instantiate(tracerPrefab).Show(origin, end);

        Debug.DrawLine(origin, end, Color.red, 0.2f);
    }

    void UpdateUI()
    {
        if (bulletsDisplay != null)
            bulletsDisplay.text = $"{bulletsLeft}";

        if (warningDisplay != null)
        {
            warningDisplay.enabled = isReloading;
            if (isReloading) warningDisplay.text = "Reloading...";
        }
    }
}