using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Display-only component for champions and troops.
public class CardView : MonoBehaviour {
    public Image artwork, backdrop, signatureSlot, universalSlot;
    public Text title, faction, attack, defense, effect, signatureLabel, universalLabel;
    public Image attackBadge, defenseBadge;
    [Tooltip("Covers the artwork of a frozen champion.")]
    public Image tint;
    [Tooltip("Space for the painting. All of it is always visible.")]
    public Vector2 artworkWindow = new Vector2(182, 133);

    [Header("Border")]
    public Image border;
    [Tooltip("For the base form, the signature form and the final form.")]
    public Sprite[] borders;
    [Tooltip("Lights along the border in the champion's color. The base form has none.")]
    public Image edge;
    public Material signatureEdge, finalEdge;
    [Tooltip("One is lit for each form that has been reached.")]
    public Image[] formGems;
    [Tooltip("Lit from the signature form on.")]
    public Image crest;

    static readonly Color Hurt = new Color(1, .42f, .35f), Empty = new Color(.3f, .3f, .3f);
    BuffColumn buffs;
    Color defenseColor;

    void Awake() {
        defenseColor = defense.color;
        buffs = BuffColumn.Create(transform, GetComponent<CardMotion>().back.transform, effect.font);
        ClearFace.Add(this, title, -4, 92, new[] { effect, faction }, attack, defense, attackBadge, defenseBadge);
    }

    // On cards that face the other player the numbers and their badges stay readable, even while turning. Otherwise a 6 would look like a 9.
    public bool KeepNumbersUpright { get; set; }
    float numberAngle;

    void LateUpdate() {
        if (!KeepNumbersUpright) return;
        float angle = -transform.localEulerAngles.z;
        if (Mathf.Abs(angle - numberAngle) < .01f) return;
        numberAngle = angle;
        var upright = Quaternion.Euler(0, 0, angle);
        attack.rectTransform.localRotation = defense.rectTransform.localRotation = upright;
        attackBadge.rectTransform.localRotation = defenseBadge.rectTransform.localRotation = upright;
        buffs.SetCardAngle(-angle);
    }

    // Slides out what every effect on the champion does.
    public bool ExplainBuffs { set => buffs.Expanded = value; }

    // A form as it is printed, for showing the card outside of a match.
    public void ShowForm(ChampionData data, int level) {
        var form = level == 0 ? data.baseForm : level == 1 ? data.signatureForm : data.finalForm;
        ShowLook(data, form, level);
        attack.text = form.attack.ToString();
        defense.text = form.defense.ToString();
        SetSlot(signatureSlot, signatureLabel, null, DeckList.Get.SignatureOf(data));
        SetSlot(universalSlot, universalLabel, null);
    }

    // A troop has the border of a base form, but with a shield instead of the crown. Without a signature item there is
    // only one slot, and without evolving there are no gems for the forms.
    void BecomeTroop() {
        var look = ScreenLook.Get;
        artwork.transform.parent.GetComponent<Image>().sprite = look.troopShape;
        GetComponent<CardMotion>().glow.sprite = look.troopGlow;
        var front = border.transform.parent;
        foreach (string part in new[] { " slot", " ring" }) {
            front.Find("Signature" + part).gameObject.SetActive(false);
            var place = (RectTransform)front.Find("Universal" + part);
            place.anchoredPosition = new Vector2(0, place.anchoredPosition.y);
        }
    }

    // The painting covers the whole card, and there is no panel: the words lie on its lower part with a light shade
    // behind them. Name, kind and effect stand as low as possible, so they hide little of the picture.
    void BecomeFullArt() {
        artworkWindow = new Vector2(190, 254);
        artwork.rectTransform.anchoredPosition = new Vector2(0, 4);
        // The painting is mirrored in the tips of the card above and below it, so there is no edge.
        foreach (int side in new[] { -1, 1 }) {
            var mirrored = Instantiate(artwork, artwork.transform.parent);
            mirrored.name = "Reflection";
            mirrored.transform.SetAsFirstSibling();
            mirrored.rectTransform.anchoredPosition = new Vector2(0, 4 + side * artworkWindow.y);
            mirrored.rectTransform.localScale = new Vector3(1, -1, 1);
            reflections.Add(mirrored);
        }
        shade = new GameObject("Text shade", typeof(RectTransform)).AddComponent<TextShade>();
        shade.transform.SetParent(artwork.transform.parent, false);
        shade.transform.SetSiblingIndex(artwork.transform.GetSiblingIndex() + 1);
        shade.color = new Color(.01f, .01f, .03f);
        shade.raycastTarget = false;
        foreach (var words in new[] { title, faction, effect }) {
            words.gameObject.AddComponent<Outline>().effectColor = new Color(.01f, .01f, .03f, .85f);
            var shadow = words.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0, 0, 0, .6f);
            shadow.effectDistance = new Vector2(0, -1.5f);
        }
        faction.color = new Color(.95f, .9f, .82f);
        effect.alignment = TextAnchor.LowerCenter;
        effect.resizeTextForBestFit = false;
        effect.verticalOverflow = VerticalWrapMode.Overflow;
    }

    TextShade shade;
    readonly List<Image> reflections = new List<Image>();

    // Stacks the words from the item slots upward.
    void SettleWords() {
        // Measured a little narrower than it is, because the letters are not equally wide at every size of the card.
        const float Bottom = -98, Width = 160, Measured = 154, Most = 48;
        float height = 0;
        int lines = 0;
        void Measure(int size) {
            effect.fontSize = size;
            var words = effect.cachedTextGeneratorForLayout;
            height = words.GetPreferredHeight(effect.text, effect.GetGenerationSettings(new Vector2(Measured, 0))) / effect.pixelsPerUnit;
            lines = words.lineCount;
        }
        if (effect.text != "") {
            int size = 14;
            for (Measure(size); height > Most && size > 9;) Measure(--size);
            // Slightly smaller letters are fine when they save a line.
            int before = lines;
            for (int smaller = size - 1; smaller >= Mathf.Max(11, size - 2) && lines == before; smaller--) Measure(smaller);
            if (lines == before) Measure(size);
        }
        float top = Bottom + height;
        effect.rectTransform.sizeDelta = new Vector2(Width, height + 2);
        effect.rectTransform.anchoredPosition = new Vector2(0, Bottom + height / 2);
        faction.rectTransform.anchoredPosition = new Vector2(0, top + 6);
        title.rectTransform.anchoredPosition = new Vector2(0, top + 22);
        // From above the name to below the item slots.
        top += 52;
        shade.rectTransform.sizeDelta = new Vector2(190, top + 155);
        shade.rectTransform.anchoredPosition = new Vector2(0, (top - 155) / 2);
    }

    bool isTroop;

    void ShowLook(ChampionData data, ChampionData.Form form, int level) {
        if (data.isTroop && !isTroop) BecomeTroop();
        isTroop = data.isTroop;
        if (data.fullArt && !shade) BecomeFullArt();
        title.text = form.displayName;
        faction.text = data.Kind + "  •  " + data.faction;
        effect.text = data.ability ? "<color=#FFD27A>" + data.ability.displayName + (shade ? ":</color> " : "</color>\n") + form.effect : form.effect;
        if (shade) SettleWords();

        CardArt.Show(form.artwork, artwork, backdrop, artworkWindow);
        LivingPicture.Show(artwork, level > 1 ? data.livingPicture : null, level > 1 ? data.finalFormMaterial : null);
        foreach (var mirrored in reflections) {
            mirrored.sprite = artwork.sprite;
            mirrored.rectTransform.sizeDelta = artwork.rectTransform.sizeDelta;
            // They reach a little under the painting, so nothing shines through between them.
            float side = Mathf.Sign(mirrored.rectTransform.anchoredPosition.y - 4);
            mirrored.rectTransform.anchoredPosition = new Vector2(0, 4 + side * (artwork.rectTransform.sizeDelta.y - 2));
            LivingPicture.Show(mirrored, level > 1 ? data.livingPicture : null, level > 1 ? data.finalFormMaterial : null);
        }
        if (shade) backdrop.enabled = false;

        border.sprite = isTroop ? ScreenLook.Get.troopFrame : borders[level];
        edge.enabled = level > 0;
        edge.material = level > 1 ? finalEdge : signatureEdge;
        edge.color = crest.color = data.auraColor;
        crest.enabled = level > 0;
        for (int i = 0; i < formGems.Length; i++) {
            formGems[i].enabled = i <= level && !isTroop;
            formGems[i].color = data.auraColor;
        }
    }

    public void Show(ChampionInPlay champion) {
        ShowLook(champion.Data, champion.Form, champion.Level);
        attack.text = champion.Attack.ToString();
        defense.text = Mathf.Max(0, champion.Health).ToString();
        defense.color = champion.Damage > 0 ? Hurt : defenseColor;

        // A second universal item takes the signature item's place.
        var items = champion.Universals;
        tint.color = champion.Frozen ? new Color(.2f, .55f, 1, .32f) : Color.clear;
        buffs.Show(champion.Buffs);
        buffs.SetCardAngle(-numberAngle);
        SetSlot(signatureSlot, signatureLabel, champion.Signature ? champion.Signature : items.Count > 1 ? items[1] : null, DeckList.Get.SignatureOf(champion.Data));
        SetSlot(universalSlot, universalLabel, items.Count > 0 ? items[0] : null);
    }

    // Only an item that is really there has colors. An empty slot shows a gray shadow of what belongs in it: the
    // signature item the champion is waiting for, or the hammer of the equipment cards.
    static void SetSlot(Image image, Text label, EquipmentData item, EquipmentData awaited = null) {
        image.sprite = item ? item.slotIcon : awaited ? awaited.slotIcon : ScreenLook.Get.equipmentSeal;
        image.material = item ? null : ScreenLook.Get.emptySlot;
        image.color = item ? Color.white : Empty;
        // The hammer has a rim of its own, which stays outside.
        CardArt.Cover(image, ((RectTransform)image.transform.parent).rect.size * (item || awaited ? 1 : 1.3f));
        label.text = item && !image.sprite ? item.displayName : "";
    }
}
