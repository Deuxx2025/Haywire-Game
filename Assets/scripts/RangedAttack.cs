using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

public class RangedAttack : MonoBehaviour
{
    public Transform player;    //player location
    public Transform muzzle;    //muzzle location
    public SpriteRenderer rangedWeapon;
    public TMP_Text bulletsDisplay;
    public TMP_Text warningDisplay;
    private PlayerStats playerStats;
    public float muzzleOffset = 0.492f; //offset value to put the muzzle at the tip of the object
    public float cooldown = 2;  //cooldown for the next shot      
    public float fireRate = 2;
    public bool countdownReady; //boolean to help with the time logic
    public float normal;    //force a normalize value for the trasform
    public float yOffset = 0.282f;  //offset of the ranged weapon to be at the 'head' of the player
    public int bulletsLeft;
    public int maxBullets = 2;
    public float range = 30f;
    public Vector2 mousePos, characterPos, pointDirection;  //Vector 2 for mouse, player and direction location

    void Awake()
    {
        bulletsLeft = maxBullets;
        cooldown = fireRate;
        rangedWeapon.color = Color.green;
        playerStats = GetComponentInParent<PlayerStats>();
    }

    void Update()
    {
        mousePos = Input.mousePosition;
        characterPos = Camera.main.WorldToScreenPoint(player.transform.position);   //reading the value of the position 
        pointDirection = Vector2.Normalize(mousePos - characterPos);                //to the player relative to the camera

        if (pointDirection.x < 0)
        {
            normal = -1;
           
        }
        else if (pointDirection.x > 0)
        {
            normal = 1;
        }

        //drawing the position of the game object dynamically
        gameObject.transform.position = new Vector3 (player.position.x + normal, player.position.y + yOffset, 0);
        muzzle.transform.position = new Vector3 (player.transform.position.x + muzzleOffset + normal * 2, player.position.y + yOffset, 0);

        if (bulletsLeft == 0 || cooldown != fireRate)
        {
            rangedWeapon.color = Color.darkRed;
        }
        else
        {
            rangedWeapon.color = Color.green;
        }

        bulletsDisplay.text = bulletsLeft.ToString();

        if (bulletsLeft == 0)
        {
            warningDisplay.enabled = true;
        }
        else
        {
            warningDisplay.enabled = false;
        }

        if (countdownReady)
        {
            cooldown -= Time.deltaTime;
        }

        if (Input.GetKeyDown(KeyCode.Mouse0) && cooldown == fireRate && bulletsLeft > 0)
        {
            Shoot();
            bulletsLeft--;
            countdownReady = true;
        }
        else if (cooldown <= 0)
        {
            cooldown = fireRate;
            countdownReady = false;
        }

        ReloadGun();
    }

    public void Shoot()
    {
        Vector2 origin = new Vector2(player.position.x, player.position.y + yOffset);
        Vector2 direction = new Vector2(normal, 0f);

        Debug.DrawRay(origin, direction * range, Color.red, 0.2f);

        // RaycastAll returns hits sorted from nearest to farthest
        RaycastHit2D[] hits = Physics2D.RaycastAll(origin, direction, range);

        foreach (RaycastHit2D hit in hits)
        {
            // Walls block the shot
            if (hit.collider.CompareTag("Wall"))
                break;

            Enemy enemy = hit.collider.GetComponentInParent<Enemy>();
            if (enemy != null)
            {
                enemy.TakeDamage(enemy.hp);
                break;
            }
        }
    }

    public void ReloadGun()
    {
        if (Input.GetKeyDown(KeyCode.R) && bulletsLeft < maxBullets)
        {
            bulletsLeft = maxBullets;
        }
    }
}
