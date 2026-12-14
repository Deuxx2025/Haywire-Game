using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class GameManager : MonoBehaviour
{
    [Header("Player")]
    public GameObject Player;
    [Tooltip("Leave BOTH weapon objects active in the scene. GameManager switches the ranged one off at the start.")]
    [FormerlySerializedAs("MeleeWeapon")] public GameObject meleeWeaponObject;
    [FormerlySerializedAs("RangedWeapon")] public GameObject rangedWeaponObject;

    [Header("Pet")]
    [Tooltip("Used when no pet was picked in a menu.")]
    public GameObject defaultPetPrefab;

    [Header("Perk")]
    [SerializeField] PlayerStats playerStats;
    [FormerlySerializedAs("PerkA")][SerializeField] Perks perk;

    [Header("UI colours")]
    [SerializeField] Color enableColor;
    [SerializeField] Color disableColor;
    [Tooltip("Counter text while the pet or perk is active.")]
    [SerializeField] Color activeTextColor = Color.white;
    [Tooltip("Counter text while the pet or perk is recharging.")]
    [SerializeField] Color cooldownTextColor = new Color(1f, 0.5f, 0.5f);

    [Header("UI icons")]
    [SerializeField] Image meleeIcon;
    [SerializeField] Image rangedIcon;
    [SerializeField] Image petIcon;
    [FormerlySerializedAs("perkAIcon")][SerializeField] Image perkIcon;

    [Header("UI counters (TextMeshPro texts on top of the icons)")]
    [SerializeField] TMP_Text petCounter;
    [FormerlySerializedAs("perkACounter")][SerializeField] TMP_Text perkCounter;

    [Header("Legacy (only used by Companion.cs, delete both together)")]
    public List<GameObject> EnemyPool;

    // Used by the shop
    public MeleeWeapon Melee { get; private set; }
    public RangedWeapon Ranged { get; private set; }
    public GameObject CurrentPetPrefab { get; private set; }
    public Perks CurrentPerk => perk;
    public int PetLevel { get; private set; }    // times the current pet was upgraded
    public int PerkLevel { get; private set; }   // times the current perk was upgraded

    readonly Dictionary<Perks, Modifier> appliedPerks = new Dictionary<Perks, Modifier>();
    AbilityTimer petTimer = new AbilityTimer();
    AbilityTimer perkTimer = new AbilityTimer();
    GameObject activePet;

    bool pauseGame;

    void Awake()
    {
        Melee = meleeWeaponObject.GetComponent<MeleeWeapon>();
        Ranged = rangedWeaponObject.GetComponent<RangedWeapon>();

        CurrentPetPrefab = PetSelection.selectedPetPrefab != null
            ? PetSelection.selectedPetPrefab
            : defaultPetPrefab;
    }

    void Start()
    {
        // A passive perk (duration 0) is on for as long as you have it
        if (perk != null && perk.duration <= 0f)
            ApplyPerk(perk);

        SelectMelee();
        RefreshIcons();
    }

    void Update()
    {
        if (RoundShop.IsOpen) return;   // no weapon swaps, summons or perks while shopping

        // Weapons
        if (Input.GetKeyDown(KeyCode.Alpha1)) SelectMelee();
        if (Input.GetKeyDown(KeyCode.Alpha2)) SelectRanged();

        if (Input.GetKeyDown(KeyCode.Tab))
        {
            pauseGame = !pauseGame;
            Time.timeScale = pauseGame ? 0f : 1f;
        }

        // Pet. If it left early (the Cow runs off screen), its cooldown starts now.
        if (activePet == null) petTimer.EndEarly();
        if (Input.GetKeyDown(KeyCode.Alpha3) && petTimer.IsReady) SummonPet();

        // Perk
        if (Input.GetKeyDown(KeyCode.Alpha4)) UseActivePerk();

        // UI
        UpdateSlot(petIcon, petCounter, petTimer, CurrentPetPrefab != null, false);
        UpdateSlot(perkIcon, perkCounter, perkTimer, perk != null, perk != null && perk.duration <= 0f);
    }

    // ---------- Weapons ----------

    void SelectMelee()
    {
        rangedWeaponObject.SetActive(false);
        meleeWeaponObject.SetActive(true);
        meleeIcon.color = enableColor;
        rangedIcon.color = disableColor;
    }

    void SelectRanged()
    {
        meleeWeaponObject.SetActive(false);
        rangedWeaponObject.SetActive(true);
        meleeIcon.color = disableColor;
        rangedIcon.color = enableColor;
    }

    // ---------- Pet ----------

    void SummonPet()
    {
        if (CurrentPetPrefab == null) return;

        activePet = Instantiate(CurrentPetPrefab, Player.transform.position + Vector3.right * 3f, Quaternion.identity);

        Pet pet = activePet.GetComponent<Pet>();
        pet.SetLevel(PetLevel);              // before Init, so the upgraded duration is used
        pet.Init(Player.transform);
        petTimer.Use(pet.DurationAt(PetLevel), pet.CooldownAt(PetLevel));
    }

    // The shop swaps the pet. A pet that's already out finishes its run; the next summon is the new one.
    public void SetPet(GameObject petPrefab)
    {
        CurrentPetPrefab = petPrefab;
        PetLevel = 0;

        RefreshIcons();
    }

    // The shop upgrades the current pet. It takes effect from the next summon.
    public void UpgradePet()
    {
        Pet pet = CurrentPetPrefab != null ? CurrentPetPrefab.GetComponent<Pet>() : null;
        if (pet == null || PetLevel >= pet.maxUpgrades) return;

        PetLevel++;
    }

    // ---------- Perk ----------

    void UseActivePerk()
    {
        if (perk == null || perk.duration <= 0f || !perkTimer.IsReady) return;

        ApplyPerk(perk);
        perkTimer.Use(perk.DurationAt(PerkLevel), perk.CooldownAt(PerkLevel));
    }

    // The shop swaps the perk. The old one stops working right away, the new one is ready.
    public void SetPerk(Perks newPerk)
    {
        if (perk != null) RemovePerk(perk);

        // If the old perk was still running, it ends now, so its recharge starts now
        if (perkTimer.IsActive) perkTimer.EndEarly();

        perk = newPerk;
        PerkLevel = 0;

        if (perk != null && perk.duration <= 0f)
            ApplyPerk(perk);   // passive: on straight away, recharges don't apply to it

        RefreshIcons();
    }

    // The shop upgrades the current perk. A passive perk gets stronger straight away,
    // an active one from its next use.
    public void UpgradePerk()
    {
        if (perk == null || PerkLevel >= perk.maxUpgrades) return;

        PerkLevel++;

        if (perk.duration <= 0f)
        {
            RemovePerk(perk);
            ApplyPerk(perk);
        }
    }

    public void ApplyPerk(Perks p)
    {
        if (appliedPerks.ContainsKey(p)) return;

        Modifier m = new Modifier { add = p.AddAt(PerkLevel), mult = p.MultAt(PerkLevel) };
        playerStats.AddModifier(p.stat, m);
        appliedPerks[p] = m;

        if (p.duration > 0f)
            StartCoroutine(RemoveAfter(p, p.DurationAt(PerkLevel)));
    }

    IEnumerator RemoveAfter(Perks p, float seconds)
    {
        yield return new WaitForSeconds(seconds);
        RemovePerk(p);
    }

    void RemovePerk(Perks p)
    {
        if (appliedPerks.TryGetValue(p, out Modifier m))
        {
            playerStats.RemoveModifier(p.stat, m);
            appliedPerks.Remove(p);
        }
    }

    // ---------- UI ----------

    // Puts each item's Icon (if it has one) on the HUD, so the HUD shows what you currently have
    public void RefreshIcons()
    {
        if (meleeIcon != null && Melee != null && Melee.data != null && Melee.data.icon != null)
            meleeIcon.sprite = Melee.data.icon;

        if (rangedIcon != null && Ranged != null && Ranged.data != null && Ranged.data.icon != null)
            rangedIcon.sprite = Ranged.data.icon;

        if (petIcon != null && CurrentPetPrefab != null)
        {
            Pet pet = CurrentPetPrefab.GetComponent<Pet>();
            if (pet != null && pet.icon != null) petIcon.sprite = pet.icon;
        }

        if (perkIcon != null && perk != null && perk.icon != null)
            perkIcon.sprite = perk.icon;
    }

    // Ready: bright icon, no counter. Active: dim icon, seconds left in white.
    // Recharging: dim icon, seconds until ready in the cooldown colour. Nothing equipped: dim, no counter.
    void UpdateSlot(Image icon, TMP_Text counter, AbilityTimer timer, bool hasItem, bool passive)
    {
        bool ready = hasItem && (passive || timer.IsReady);

        if (icon != null)
            icon.color = ready ? enableColor : disableColor;

        if (counter == null) return;

        if (!hasItem || ready)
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
// Uses game time, so it pauses during hit freezes and while the shop is open.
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