using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// One option card in the shop. Put it on the card's root object, which needs an Image (the card background).
// Do NOT add a Button component to the card: this script handles hover, click and the sprites itself.
//   Normal   -> Normal Sprite
//   Hovered  -> Hover Sprite
//   Clicked  -> Selected Sprite (stays until another card is clicked)
//   Disabled -> Disabled Sprite, or the Normal Sprite darkened (a fully upgraded item)
public class ShopOfferCard : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    [Header("Parts")]
    [Tooltip("The card's background image. Its sprite is swapped for each state.")]
    public Image background;
    public Image icon;
    public TMP_Text titleText;
    [Tooltip("The goofy line under the title.")]
    public TMP_Text descriptionText;
    [Tooltip("The stats (Damage, Knockback...), one per line. Needs Rich Text on (it is by default).")]
    public TMP_Text statsText;
    [Tooltip("Bottom line: \"Replaces Pitchfork\", \"Upgrade 2/4\" or \"Fully upgraded\".")]
    public TMP_Text tagText;

    [Header("Sprites")]
    public Sprite normalSprite;
    [Tooltip("Empty = uses the Normal Sprite.")]
    public Sprite hoverSprite;
    [Tooltip("Empty = uses the Hover Sprite.")]
    public Sprite selectedSprite;
    [Tooltip("Optional. Empty = the Normal Sprite darkened with Disabled Tint.")]
    public Sprite disabledSprite;
    [Tooltip("How dark a disabled card (and its icon and texts) gets.")]
    public Color disabledTint = new Color(0.45f, 0.45f, 0.45f, 1f);

    public ShopOffer Offer { get; private set; }
    public bool IsDisabled { get; private set; }
    public bool IsSelected { get; private set; }

    Action<ShopOfferCard> onClicked;
    bool hovered;
    Color titleColor = Color.white, descriptionColor = Color.white, statsColor = Color.white, tagColor = Color.white;

    void Reset()
    {
        background = GetComponent<Image>();
    }

    bool coloursStored;

    // Remember the text colours set in Unity, so disabled cards can be darkened and restored.
    // Done on first use rather than in Awake: the cards sit in the hidden shop panel, so their
    // Awake can run AFTER they're first filled in, and would then store white instead of your colours.
    void StoreColours()
    {
        if (coloursStored) return;
        coloursStored = true;

        if (titleText != null) titleColor = titleText.color;
        if (descriptionText != null) descriptionColor = descriptionText.color;
        if (statsText != null) statsColor = statsText.color;
        if (tagText != null) tagColor = tagText.color;
    }

    public void Show(ShopOffer offer, Action<ShopOfferCard> clicked)
    {
        Offer = offer;
        onClicked = clicked;
        IsDisabled = offer.isMaxed;
        IsSelected = false;
        hovered = false;

        gameObject.SetActive(true);
        SetText(offer.title, offer.description, offer.stats, offer.tag);

        if (icon != null)
        {
            icon.sprite = offer.icon;
            icon.enabled = offer.icon != null;
        }

        Refresh();
    }

    // Can also be called from code to change what a card says
    public void SetText(string title, string description, string stats, string tag)
    {
        if (titleText != null) titleText.text = title;
        if (descriptionText != null) descriptionText.text = description ?? "";
        if (statsText != null) statsText.text = stats ?? "";
        if (tagText != null) tagText.text = tag ?? "";
    }

    public void Hide()
    {
        Offer = null;
        gameObject.SetActive(false);
    }

    public void SetSelected(bool selected)
    {
        IsSelected = selected && !IsDisabled;
        Refresh();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        hovered = true;
        Refresh();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        hovered = false;
        Refresh();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (IsDisabled || eventData.button != PointerEventData.InputButton.Left) return;
        onClicked?.Invoke(this);
    }

    void Refresh()
    {
        StoreColours();   // before any text colour is changed below

        if (background == null) return;

        Sprite hover = hoverSprite != null ? hoverSprite : normalSprite;
        Sprite selected = selectedSprite != null ? selectedSprite : hover;

        Sprite sprite;
        Color tint = Color.white;

        if (IsDisabled)
        {
            sprite = disabledSprite != null ? disabledSprite : normalSprite;
            if (disabledSprite == null) tint = disabledTint;
        }
        else if (IsSelected) sprite = selected;
        else if (hovered) sprite = hover;
        else sprite = normalSprite;

        if (sprite != null) background.sprite = sprite;
        background.color = tint;

        // Darken the contents of a disabled card too
        Color content = IsDisabled ? disabledTint : Color.white;
        if (icon != null) icon.color = content;
        if (titleText != null) titleText.color = titleColor * content;
        if (descriptionText != null) descriptionText.color = descriptionColor * content;
        if (statsText != null) statsText.color = statsColor * content;
        if (tagText != null) tagText.color = tagColor * content;
    }
}