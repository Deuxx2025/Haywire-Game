using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// The between-round shop. RoundSpawnManager opens it after every round and the next round
// waits until the player picks an option or skips.
//
// Up to 3 random offers: weapons, pets or perks. Something you already have is offered as an
// upgrade. Once it has all its upgrades (4 by default) it still shows up, but disabled.
// Click a card to select it, then Pick Option to take it. Skip Shop takes nothing.
//
// Offers are loaded automatically from the Resources folders:
//   Assets/Resources/Weapons  -> WeaponData assets
//   Assets/Resources/Pets     -> pet prefabs
//   Assets/Resources/Perks    -> Perks assets
// Their Shop Weight sets how often they appear (0 = never).
public class RoundShop : MonoBehaviour
{
    public static bool IsOpen { get; private set; }

    [Header("References")]
    public GameManager gameManager;
    [Tooltip("The shop pop-up (its background). Hidden until the shop opens. It pops up from its pivot, so keep the pivot in the centre.")]
    public RectTransform panel;
    [Tooltip("The option cards, usually 3.")]
    public ShopOfferCard[] cards = new ShopOfferCard[3];
    public Button pickButton;
    public Button skipButton;

    [Header("Pop-up animation (real seconds)")]
    [Tooltip("Pause between the last kill and the shop opening.")]
    public float openDelay = 0.5f;
    [Tooltip("How long the pop-up takes to grow in.")]
    public float popDuration = 0.35f;
    [Tooltip("Size the pop-up starts at, compared with its full size.")]
    public float popStartScale = 0.7f;
    [Tooltip("Delay between each card popping in.")]
    public float cardDelay = 0.08f;
    public float cardPopDuration = 0.25f;
    [Tooltip("How long the pop-up takes to shrink away.")]
    public float closeDuration = 0.15f;

    [Header("Sounds")]
    public AudioClip pickSound;
    public AudioClip skipSound;

    [Header("Resources folders")]
    public string weaponsFolder = "Weapons";
    public string petsFolder = "Pets";
    public string perksFolder = "Perks";

    [Header("Card text")]
    [Tooltip("Colour of the upgrade numbers next to the stats, e.g. the +2 in \"Damage: 4  +2\".")]
    public Color upgradeColor = new Color(1f, 0.82f, 0.25f);
    [Tooltip("Size of the upgrade numbers, in % of the stats text size.")]
    public int upgradeTextSize = 80;

    CanvasGroup panelGroup;
    ShopOfferCard selected;
    bool finished;

    void Awake()
    {
        panelGroup = panel.GetComponent<CanvasGroup>();
        if (panelGroup == null) panelGroup = panel.gameObject.AddComponent<CanvasGroup>();

        panel.gameObject.SetActive(false);

        pickButton.onClick.AddListener(Pick);
        skipButton.onClick.AddListener(Skip);
    }

    void OnDestroy()
    {
        // Never leave the game paused if the scene changes while the shop is open
        if (IsOpen)
        {
            IsOpen = false;
            Time.timeScale = 1f;
        }
    }

    // RoundSpawnManager waits on this: it finishes when the player has picked or skipped
    public IEnumerator Run()
    {
        List<ShopOffer> offers = PickOffers(cards.Length);
        if (offers.Count == 0) yield break;   // nothing to offer at all

        yield return new WaitForSecondsRealtime(openDelay);

        IsOpen = true;
        Time.timeScale = 0f;     // the game waits while the player shops
        finished = false;
        selected = null;
        pickButton.interactable = false;   // nothing selected yet

        for (int i = 0; i < cards.Length; i++)
        {
            if (i < offers.Count)
            {
                cards[i].Show(offers[i], OnCardClicked);
                cards[i].transform.localScale = Vector3.zero;   // pops in during the animation
            }
            else
            {
                cards[i].Hide();
            }
        }

        panel.gameObject.SetActive(true);
        yield return PlayOpen();

        while (!finished)
            yield return null;

        yield return PlayClose();

        panel.gameObject.SetActive(false);
        IsOpen = false;
        Time.timeScale = 1f;
    }

    // ---------- Choosing ----------

    void OnCardClicked(ShopOfferCard card)
    {
        if (selected != null && selected != card)
            selected.SetSelected(false);

        selected = card;
        selected.SetSelected(true);
        pickButton.interactable = true;
    }

    void Pick()
    {
        if (finished || selected == null) return;

        selected.Offer.Apply(gameManager);
        gameManager.RefreshIcons();
        finished = true;
        SoundManager.Play(pickSound);
    }

    void Skip()
    {
        if (finished) return;
        finished = true;
        SoundManager.Play(skipSound);
    }

    // ---------- Animation ----------
    // Runs on real time (the game is paused). The pop-up fades in while growing with a small
    // overshoot, then the cards pop in one after another. Nothing can be clicked until it's done.

    IEnumerator PlayOpen()
    {
        panelGroup.interactable = false;
        panelGroup.blocksRaycasts = true;

        float total = popDuration * 0.6f + cardDelay * (cards.Length - 1) + cardPopDuration;
        float t = 0f;

        while (t < total)
        {
            t += Time.unscaledDeltaTime;

            float p = Mathf.Clamp01(t / popDuration);
            panel.localScale = Vector3.one * Mathf.LerpUnclamped(popStartScale, 1f, EaseOutBack(p));
            panelGroup.alpha = Mathf.Clamp01(p * 2f);

            // Cards start popping in when the pop-up is 60% of the way there
            for (int i = 0; i < cards.Length; i++)
            {
                if (!cards[i].gameObject.activeSelf) continue;

                float start = popDuration * 0.6f + cardDelay * i;
                float c = Mathf.Clamp01((t - start) / cardPopDuration);
                cards[i].transform.localScale = Vector3.one * EaseOutBack(c);
            }

            yield return null;
        }

        panel.localScale = Vector3.one;
        panelGroup.alpha = 1f;
        foreach (ShopOfferCard card in cards)
            card.transform.localScale = Vector3.one;

        panelGroup.interactable = true;
    }

    IEnumerator PlayClose()
    {
        panelGroup.interactable = false;

        float t = 0f;
        while (t < closeDuration)
        {
            t += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(t / closeDuration);

            panel.localScale = Vector3.one * Mathf.Lerp(1f, 0.85f, p);
            panelGroup.alpha = 1f - p;
            yield return null;
        }
    }

    // Overshoots a little past 1 and settles back: the "pop"
    static float EaseOutBack(float x)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        float a = x - 1f;
        return 1f + c3 * a * a * a + c1 * a * a;
    }

    // ---------- Building the offers ----------

    List<ShopOffer> BuildPool()
    {
        List<ShopOffer> pool = new List<ShopOffer>();

        // Weapons: a new one replaces your melee or ranged weapon, the one you have is upgraded
        foreach (WeaponData weapon in Resources.LoadAll<WeaponData>(weaponsFolder))
        {
            if (weapon.shopWeight <= 0) continue;

            PlayerWeapon slot = weapon.IsMelee ? (PlayerWeapon)gameManager.Melee : gameManager.Ranged;
            if (slot == null) continue;

            bool owned = slot.data == weapon;
            int level = owned ? slot.timesUpgraded : 0;

            ShopOffer offer = NewOffer(OfferKind.Weapon, DisplayName(weapon.weaponName, weapon.name),
                                       weapon.description, weapon.icon, weapon.shopWeight);
            offer.weapon = weapon;
            offer.weaponSlot = slot;

            string replaces = slot.data != null && !owned ? DisplayName(slot.data.weaponName, slot.data.name) : null;
            SetState(offer, owned, level, weapon.maxUpgrades, weapon.upgradeDescription,
                     replaces, weapon.IsMelee ? "New melee weapon" : "New ranged weapon");

            offer.stats = WeaponStats(weapon, level, offer.ShowsUpgrade);
            pool.Add(offer);
        }

        // Pets: a new one replaces your pet, the one you have is upgraded
        Pet currentPet = gameManager.CurrentPetPrefab != null ? gameManager.CurrentPetPrefab.GetComponent<Pet>() : null;

        foreach (Pet pet in Resources.LoadAll<Pet>(petsFolder))
        {
            if (pet.shopWeight <= 0) continue;

            bool owned = pet.gameObject == gameManager.CurrentPetPrefab;
            int level = owned ? gameManager.PetLevel : 0;

            ShopOffer offer = NewOffer(OfferKind.Pet, DisplayName(pet.petName, pet.name),
                                       pet.description, pet.icon, pet.shopWeight);
            offer.petPrefab = pet.gameObject;

            string replaces = currentPet != null && !owned ? DisplayName(currentPet.petName, currentPet.name) : null;
            SetState(offer, owned, level, pet.maxUpgrades, pet.upgradeDescription, replaces, "New pet");

            offer.stats = PetStats(pet, level, offer.ShowsUpgrade);
            pool.Add(offer);
        }

        // Perks: a new one replaces your perk, the one you have is upgraded
        Perks currentPerk = gameManager.CurrentPerk;

        foreach (Perks perk in Resources.LoadAll<Perks>(perksFolder))
        {
            if (perk.shopWeight <= 0) continue;

            bool owned = perk == currentPerk;
            int level = owned ? gameManager.PerkLevel : 0;

            ShopOffer offer = NewOffer(OfferKind.Perk, DisplayName(perk.perkName, perk.name),
                                       perk.description, perk.icon, perk.shopWeight);
            offer.perk = perk;

            string replaces = currentPerk != null && !owned ? DisplayName(currentPerk.perkName, currentPerk.name) : null;
            SetState(offer, owned, level, perk.maxUpgrades, perk.upgradeDescription, replaces, "New perk");

            offer.stats = PerkStats(perk, level, offer.ShowsUpgrade);
            pool.Add(offer);
        }

        return pool;
    }

    static ShopOffer NewOffer(OfferKind kind, string title, string description, Sprite icon, int weight)
    {
        return new ShopOffer
        {
            kind = kind,
            title = title,
            description = description,   // the goofy line
            icon = icon,
            weight = weight
        };
    }

    // Fills in the tag at the bottom of the card:
    //   new item:      "Replaces Pitchfork"  (or "New melee weapon" if you have nothing in that slot)
    //   upgrade:       "Upgrade 2/4"         (or the item's Upgrade Description, if you wrote one)
    //   fully upgraded: "Fully upgraded"     (the card is disabled)
    static void SetState(ShopOffer offer, bool owned, int level, int maxUpgrades,
                         string customUpgradeText, string replaces, string newText)
    {
        offer.isUpgrade = owned;

        if (!owned)
        {
            offer.tag = replaces != null ? $"Replaces {replaces}" : newText;
        }
        else if (level >= maxUpgrades)
        {
            offer.isMaxed = true;
            offer.tag = "Fully upgraded";
        }
        else
        {
            offer.tag = string.IsNullOrEmpty(customUpgradeText)
                ? $"Upgrade {level + 1}/{maxUpgrades}"
                : customUpgradeText;
        }
    }

    // ---------- Stats text ----------
    // One line per stat, e.g. "Damage: 4  +2". The upgrade number is smaller and in Upgrade Color,
    // using TextMeshPro rich text tags, so it all fits in a single text box.

    string WeaponStats(WeaponData weapon, int level, bool upgrade)
    {
        List<string> lines = new List<string>();

        float damage = weapon.DamageAt(level);
        string damageDiff = Diff(upgrade, damage, weapon.DamageAt(level + 1));

        if (weapon.IsMelee)
        {
            lines.Add(Stat("Damage", Number(damage), damageDiff));
            lines.Add(Stat("Knockback", Number(weapon.knockback)));
            lines.Add(Stat("Range", Number(weapon.range)));
            lines.Add(Stat("Cooldown", Number(weapon.cooldown) + "s"));
        }
        else
        {
            // Shotgun: damage per pellet x pellets
            string damageText = weapon.shotPattern == ShotPattern.Cone && weapon.pellets > 1
                ? $"{Number(damage)} x{weapon.pellets}"
                : Number(damage);

            lines.Add(Stat("Damage", damageText, damageDiff));
            lines.Add(Stat("Bullets", weapon.magazineSize.ToString()));
            lines.Add(Stat("Reload", Number(weapon.reloadTime) + "s"));
            lines.Add(Stat("Fire rate", Number(1f / weapon.timeBetweenShots) + "/s"));
        }

        return string.Join("\n", lines);
    }

    string PetStats(Pet pet, int level, bool upgrade)
    {
        List<string> lines = new List<string>();

        if (pet.duration > 0f)
        {
            float stays = pet.DurationAt(level);
            lines.Add(Stat("Stays", Number(stays) + "s", Diff(upgrade, stays, pet.DurationAt(level + 1), "s")));
        }

        float recharge = pet.CooldownAt(level);
        lines.Add(Stat("Recharge", Number(recharge) + "s", Diff(upgrade, recharge, pet.CooldownAt(level + 1), "s")));

        return string.Join("\n", lines);
    }

    string PerkStats(Perks perk, int level, bool upgrade)
    {
        List<string> lines = new List<string>();
        string effect = Readable(perk.stat.ToString());   // "WeaponDamage" -> "Weapon Damage"

        if (!Mathf.Approximately(perk.add, 0f))
        {
            float now = perk.AddAt(level);
            lines.Add(Stat(effect, Signed(now), Diff(upgrade, now, perk.AddAt(level + 1))));
        }

        if (!Mathf.Approximately(perk.mult, 1f))
        {
            float now = perk.MultAt(level);
            lines.Add(Stat(effect, "x" + Number(now), Diff(upgrade, now, perk.MultAt(level + 1))));
        }

        if (perk.duration > 0f)
        {
            float lasts = perk.DurationAt(level);
            float recharge = perk.CooldownAt(level);
            lines.Add(Stat("Lasts", Number(lasts) + "s", Diff(upgrade, lasts, perk.DurationAt(level + 1), "s")));
            lines.Add(Stat("Recharge", Number(recharge) + "s", Diff(upgrade, recharge, perk.CooldownAt(level + 1), "s")));
        }
        else
        {
            lines.Add("Always active");
        }

        return string.Join("\n", lines);
    }

    string Stat(string label, string value, string diff = null)
    {
        string line = $"{label}: {value}";

        if (!string.IsNullOrEmpty(diff))
            line += $"  <size={upgradeTextSize}%><color=#{ColorUtility.ToHtmlStringRGB(upgradeColor)}>{diff}</color></size>";

        return line;
    }

    // The yellow "+2": only on upgrade cards, and only for stats that actually change
    static string Diff(bool upgrade, float now, float next, string suffix = "")
    {
        if (!upgrade || Mathf.Approximately(now, next)) return null;
        return Signed(next - now) + suffix;
    }

    static string Number(float value) => value.ToString("0.##");

    static string Signed(float value) => (value >= 0f ? "+" : "") + Number(value);

    static string Readable(string name) =>
        System.Text.RegularExpressions.Regex.Replace(name, "(?<!^)([A-Z])", " $1");

    // Random offers using the Shop Weights, never the same item twice
    List<ShopOffer> PickOffers(int count)
    {
        List<ShopOffer> pool = BuildPool();
        List<ShopOffer> picked = new List<ShopOffer>();

        while (picked.Count < count && pool.Count > 0)
        {
            int total = 0;
            foreach (ShopOffer offer in pool) total += offer.weight;

            int roll = Random.Range(0, total);

            for (int i = 0; i < pool.Count; i++)
            {
                roll -= pool[i].weight;
                if (roll < 0)
                {
                    picked.Add(pool[i]);
                    pool.RemoveAt(i);
                    break;
                }
            }
        }

        return picked;
    }

    static string DisplayName(string displayName, string assetName)
    {
        return string.IsNullOrEmpty(displayName) ? assetName : displayName;
    }
}

public enum OfferKind { Weapon, Pet, Perk }

// One option in the shop. Title, description, stats and tag can be changed here in code before the
// card shows them, or in Unity through each weapon/pet/perk's Shop fields.
public class ShopOffer
{
    public OfferKind kind;
    public string title;
    public string description;   // the goofy line
    public string stats;         // "Damage: 4  +2" etc., one per line
    public string tag;           // bottom line: "Replaces ...", "Upgrade 2/4", "Fully upgraded"
    public Sprite icon;
    public int weight;

    public bool isUpgrade;   // the player already has it
    public bool isMaxed;     // ...and it's fully upgraded: shown, but can't be picked

    public bool ShowsUpgrade => isUpgrade && !isMaxed;

    public WeaponData weapon;
    public PlayerWeapon weaponSlot;
    public GameObject petPrefab;
    public Perks perk;

    public void Apply(GameManager gameManager)
    {
        if (isMaxed) return;

        switch (kind)
        {
            case OfferKind.Weapon:
                if (isUpgrade) weaponSlot.Upgrade();
                else weaponSlot.Equip(weapon);
                break;

            case OfferKind.Pet:
                if (isUpgrade) gameManager.UpgradePet();
                else gameManager.SetPet(petPrefab);
                break;

            case OfferKind.Perk:
                if (isUpgrade) gameManager.UpgradePerk();
                else gameManager.SetPerk(perk);
                break;
        }
    }
}