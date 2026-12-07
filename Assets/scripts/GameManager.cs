using System.Collections.Generic;
using System.Collections;
using UnityEngine;
using Unity.VisualScripting;

public class GameManager : MonoBehaviour
{
    public GameObject MeleeWeapon, RangedWeapon, Player;
    public GameObject defaultPetPrefab;   // used when no pet was picked
    public List<GameObject> EnemyPool;
    readonly List<Perks> activePerks = new List<Perks>();
    public int enemiesCalled;
    public float maxCoolDown;
    public float coolDown;
    public float yOffsetEnemySpawn;
    public bool swapWeapon, stopEnemies, cooldownReady, perkActive;
    public Vector3 screenPos;

    [SerializeField] PlayerStats playerStats;
    [SerializeField] Perks PerkA, PerkB;

    private GameObject activePet;
    private Coroutine spawnRoutine;

    void Start()
    {
        if (PerkA.duration == 0)
        {
            print("PerkA is passive");
            ApplyPerk(PerkA);
        }
        
        if (PerkB.duration == 0)
        {
            print("PerkB is passive");
            ApplyPerk(PerkB);
        }
    }

    void Update()
    {
        //toggle logic
        if (Input.GetKeyDown(KeyCode.Tab))
        {
            swapWeapon = !swapWeapon;
        }

        if (swapWeapon)
        {
            RangedWeapon.SetActive(true);
            MeleeWeapon.SetActive(false);
        }
        else
        {
            RangedWeapon.SetActive(false);
            MeleeWeapon.SetActive(true);
        }

        /*if (stopEnemies)
        {
            if (spawnRoutine != null)
            {
                StopCoroutine(spawnRoutine);
                spawnRoutine = null;
            }
            RoundChange();
        }
        else
        {
            if (spawnRoutine == null)
                spawnRoutine = StartCoroutine(InstantiateEnemies(3f));
            coolDown = maxCoolDown;
        }*/

        // Summon the pet
        if (Input.GetKeyDown(KeyCode.Alpha3) && activePet == null)
        {
            GameObject prefab = PetSelection.selectedPetPrefab != null
                ? PetSelection.selectedPetPrefab
                : defaultPetPrefab;

            if (prefab != null)
            {
                activePet = Instantiate(prefab, Player.transform.position + Vector3.right * 3f, Quaternion.identity);
                activePet.GetComponent<Pet>().Init(Player.transform);
            }
        }

        if (Input.GetKeyDown(KeyCode.Alpha4) && PerkA.duration != 0)
        {
            ApplyPerk(PerkA);
        }

        if (Input.GetKeyDown(KeyCode.Alpha5) && PerkB.duration != 0)
        {
            ApplyPerk(PerkB);
        }
    }

    public void ApplyPerk(Perks perk)
    {
        // if (perkActive) return;
        // if (perk.duration != 0) perkActive = true;
        if (activePerks.Contains(perk)) return;
        activePerks.Add(perk);

        Modifier m = new Modifier { add = perk.add, mult = perk.mult };
        playerStats.AddModifier(perk.stat, m);

        if (perk.duration > 0f)
        {
            StartCoroutine(RemoveAfter(perk, m));
        }

        Debug.Log("The player has recieved a boost on: " + perk.stat + " and adds this amount: " + perk.add);
    }
    

    public IEnumerator RemoveAfter(Perks perk, Modifier m)
    {
        yield return new WaitForSeconds(perk.duration);
        playerStats.RemoveModifier(perk.stat, m);
        activePerks.Remove(perk);
        // perkActive = false;
        Debug.Log("The player returns back to normal");
    }

    public IEnumerator InstantiateEnemies(float seconds)
    {
        for (int i = 0; i < EnemyPool.Count; i++)
        {
            yield return new WaitForSeconds(seconds);
            if (EnemyPool[i].activeSelf == false)
            {
                if (stopEnemies) break;
                GetRandomPosition();
                EnemyPool[i].transform.position = screenPos;
                EnemyPool[i].SetActive(true);
                enemiesCalled++;
            }

            if (enemiesCalled >= EnemyPool.Count)
            {
                stopEnemies = true;
            }
        }
        spawnRoutine = null;
    }

    public void GetRandomPosition()
    {
        int randomIndex = Random.Range(0, 2);

        if (randomIndex == 0)
        {
            screenPos = Camera.main.ScreenToWorldPoint(new Vector3(-100, Player.transform.position.y + yOffsetEnemySpawn, 0));   
        }
        else
        {
            screenPos = Camera.main.ScreenToWorldPoint(new Vector3(Screen.width + 100, Player.transform.position.y + yOffsetEnemySpawn, 0));
        }

        screenPos = new Vector3(screenPos.x, screenPos.y, 0);
    }

    public void RoundChange()
    {
        if (cooldownReady)
        {
            coolDown -= Time.deltaTime;
        }

        if (AreAllEnemiesInactive())
        {
            cooldownReady = true;
        }

        if (coolDown <= 0)
        {
            cooldownReady = false;
            enemiesCalled = 0;
            stopEnemies = false;
        }
    }

    bool AreAllEnemiesInactive()
    {
        foreach (GameObject enemy in EnemyPool)
        {
            if (enemy.activeSelf)
            {
                return false;
            }
        }
        return true;
    }
}