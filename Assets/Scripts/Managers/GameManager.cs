using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GameManager : MonoBehaviour
{
    [Header("Player")]
    public GameObject Player;
    [Tooltip("Leave BOTH weapon objects active in the scene. GameManager switches the ranged one off at the start.")]
    public GameObject MeleeWeapon, RangedWeapon;

    [Header("Pet")]
    public GameObject defaultPetPrefab;   // used when no pet was picked

    [Header("Perks")]
    [SerializeField] PlayerStats playerStats;
    [SerializeField] Perks PerkA;

    [Header("UI colours")]
    [SerializeField] Color enableColor;
    [SerializeField] Color disableColor;
    [Tooltip("Counter text while a pet or perk is active.")]
    [SerializeField] Color activeTextColor = Color.white;
    [Tooltip("Counter text while a pet or perk is recharging.")]
    [SerializeField] Color cooldownTextColor = new Color(1f, 0.5f, 0.5f);

    [Header("UI icons")]
    [SerializeField] Image meleeIcon;
    [SerializeField] Image rangedIcon;
    [SerializeField] Image petIcon;
    [SerializeField] Image perkAIcon;
    [SerializeField] Image perkBIcon;

    [Header("UI counters (TextMeshPro texts on top of the icons)")]
    [SerializeField] TMP_Text petCounter;
    [SerializeField] TMP_Text perkACounter;

    [Header("Legacy (only used by Companion.cs, delete both together)")]
    public List<GameObject> EnemyPool;

    readonly List<Perks> activePerks = new List<Perks>();
    readonly AbilityTimer petTimer = new AbilityTimer();
    readonly AbilityTimer perkATimer = new AbilityTimer();
    readonly AbilityTimer perkBTimer = new AbilityTimer();

    GameObject activePet;

    void Start()
    {
        // Passive perks (duration 0) are on for the whole game
        if (PerkA != null && PerkA.duration == 0) ApplyPerk(PerkA);

        SelectMelee();
    }

    void Update()
    {
        // Weapons
        if (Input.GetKeyDown(KeyCode.Alpha1)) SelectMelee();
        if (Input.GetKeyDown(KeyCode.Alpha2)) SelectRanged();

        // Pet. If it left early (the Cow runs off screen), its cooldown starts now.
        if (activePet == null) petTimer.EndEarly();
        if (Input.GetKeyDown(KeyCode.Alpha3) && petTimer.IsReady) SummonPet();

        // Active perks
        if (Input.GetKeyDown(KeyCode.Alpha4)) UseActivePerk(PerkA, perkATimer);

        // UI
        UpdateSlot(petIcon, petCounter, petTimer, null);
        UpdateSlot(perkAIcon, perkACounter, perkATimer, PerkA);
    }

    // ---------- Weapons ----------

    void SelectMelee()
    {
        RangedWeapon.SetActive(false);
        MeleeWeapon.SetActive(true);
        meleeIcon.color = enableColor;
        rangedIcon.color = disableColor;
    }

    void SelectRanged()
    {
        MeleeWeapon.SetActive(false);
        RangedWeapon.SetActive(true);
        meleeIcon.color = disableColor;
        rangedIcon.color = enableColor;
    }

    // ---------- Pet ----------

    void SummonPet()
    {
        GameObject prefab = PetSelection.selectedPetPrefab != null
            ? PetSelection.selectedPetPrefab
            : defaultPetPrefab;

        if (prefab == null) return;

        activePet = Instantiate(prefab, Player.transform.position + Vector3.right * 3f, Quaternion.identity);

        Pet pet = activePet.GetComponent<Pet>();
        pet.Init(Player.transform);
        petTimer.Use(pet.duration, pet.cooldown);
    }

    // ---------- Perks ----------

    void UseActivePerk(Perks perk, AbilityTimer timer)
    {
        if (perk == null || perk.duration <= 0f || !timer.IsReady) return;

        ApplyPerk(perk);
        timer.Use(perk.duration, perk.cooldown);
    }

    public void ApplyPerk(Perks perk)
    {
        if (activePerks.Contains(perk)) return;
        activePerks.Add(perk);

        Modifier m = new Modifier { add = perk.add, mult = perk.mult };
        playerStats.AddModifier(perk.stat, m);

        if (perk.healOnApply)
        {
            Player.GetComponent<MeowlMovement>().Heal(perk.add);
        }

        if (perk.duration > 0f)
            StartCoroutine(RemoveAfter(perk, m));

        Debug.Log("The player has received a boost on: " + perk.stat + " and adds this amount: " + perk.add);
    }

    public IEnumerator RemoveAfter(Perks perk, Modifier m)
    {
        yield return new WaitForSeconds(perk.duration);
        playerStats.RemoveModifier(perk.stat, m);
        activePerks.Remove(perk);
        Debug.Log("The player returns back to normal");
    }

    // ---------- UI ----------

    // Ready: bright icon, no counter. Active: dim icon, seconds left in white.
    // Recharging: dim icon, seconds until ready in the cooldown colour.
    void UpdateSlot(Image icon, TMP_Text counter, AbilityTimer timer, Perks perk)
    {
        bool passive = perk != null && perk.duration <= 0f;
        bool ready = passive || timer.IsReady;

        if (icon != null)
            icon.color = ready ? enableColor : disableColor;

        if (counter == null) return;

        if (ready)
        {
            counter.enabled = false;
            return;
        }

        float secondsLeft = timer.IsActive ? timer.ActiveLeft : timer.CooldownLeft;

        // A pet with no duration stays until it's gone: nothing to count down
        counter.enabled = !float.IsInfinity(secondsLeft);
        counter.text = Mathf.CeilToInt(secondsLeft).ToString();
        counter.color = timer.IsActive ? activeTextColor : cooldownTextColor;
    }
}

// Tracks one pet or perk slot: Active for its duration, then Cooldown, then Ready again.
// Uses game time, so it pauses during hit freezes like everything else.
public class AbilityTimer
{
    float activeUntil = float.NegativeInfinity;
    float readyAt = float.NegativeInfinity;
    float cooldown;

    public bool IsActive => Time.time < activeUntil;
    public bool IsReady => Time.time >= readyAt;
    public float ActiveLeft => activeUntil - Time.time;
    public float CooldownLeft => readyAt - Time.time;

    // duration 0 or less = active until EndEarly() is called (a pet that stays until it's gone)
    public void Use(float duration, float cooldownTime)
    {
        cooldown = cooldownTime;
        activeUntil = duration > 0f ? Time.time + duration : float.PositiveInfinity;
        readyAt = activeUntil + cooldown;
    }

    // Ended before its time was up: start the cooldown from now
    public void EndEarly()
    {
        if (!IsActive) return;

        activeUntil = Time.time;
        readyAt = Time.time + cooldown;
    }
}