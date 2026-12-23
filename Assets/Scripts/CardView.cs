using UnityEngine;
using UnityEngine.UI;

// Display-only component for champion cards.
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

    static readonly Color Hurt = new Color(1, .42f, .35f);
    BuffColumn buffs;
    Color defenseColor;

    void Awake() {
        defenseColor = defense.color;
        buffs = BuffColumn.Create(transform, GetComponent<CardMotion>().back.transform, effect.font);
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

    public void Show(ChampionInPlay champion) {
        var data = champion.Data;
        var form = champion.Form;
        title.text = form.displayName;
        faction.text = data.faction;
        effect.text = data.ability ? "<b><color=#FFD27A>" + data.ability.displayName + "</color></b>\n" + form.effect : form.effect;
        attack.text = champion.Attack.ToString();
        defense.text = Mathf.Max(0, champion.Health).ToString();
        defense.color = champion.Damage > 0 ? Hurt : defenseColor;

        CardArt.Show(form.artwork, artwork, backdrop, artworkWindow);
        artwork.material = champion.IsFinalForm ? data.finalFormMaterial : null;

        int level = champion.Level;
        border.sprite = borders[level];
        edge.enabled = level > 0;
        edge.material = level > 1 ? finalEdge : signatureEdge;
        edge.color = crest.color = data.auraColor;
        crest.enabled = level > 0;
        for (int i = 0; i < formGems.Length; i++) {
            formGems[i].enabled = i <= level;
            formGems[i].color = data.auraColor;
        }

        // A second universal item takes the signature item's place.
        var items = champion.Universals;
        tint.color = champion.Frozen ? new Color(.4f, .75f, 1, .5f) : Color.clear;
        buffs.Show(champion.Buffs);
        buffs.SetCardAngle(-numberAngle);
        SetSlot(signatureSlot, signatureLabel, champion.Signature ? champion.Signature : items.Count > 1 ? items[1] : null, "S");
        SetSlot(universalSlot, universalLabel, items.Count > 0 ? items[0] : null, "U");
    }

    static void SetSlot(Image image, Text label, EquipmentData item, string empty) {
        image.sprite = item ? item.slotIcon : null;
        image.color = image.sprite ? Color.white : new Color(.10f, .09f, .12f);
        CardArt.Cover(image, ((RectTransform)image.transform.parent).rect.size);
        label.text = image.sprite ? "" : item ? item.displayName : empty;
    }
}
