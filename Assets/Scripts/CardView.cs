using UnityEngine;
using UnityEngine.UI;

// Display-only component for champion cards.
public class CardView : MonoBehaviour {
    public Image artwork, factionEmblem, signatureSlot, universalSlot;
    public Text title, faction, attack, defense, effect, signatureLabel, universalLabel;
    [Header("Support effects")]
    public Image tint;
    public Text status;
    [Tooltip("Visible area the artwork has to fill.")]
    public Vector2 artworkWindow = new Vector2(190, 180);

    static readonly Color Hurt = new Color(1, .42f, .35f);
    Color defenseColor;

    void Awake() => defenseColor = defense.color;

    // On cards that face the other player the numbers stay readable, even while turning. Otherwise a 6 would look like a 9.
    public bool KeepNumbersUpright { get; set; }
    float numberAngle;

    void LateUpdate() {
        if (!KeepNumbersUpright) return;
        float angle = -transform.localEulerAngles.z;
        if (Mathf.Abs(angle - numberAngle) < .01f) return;
        numberAngle = angle;
        attack.rectTransform.localRotation = defense.rectTransform.localRotation = status.rectTransform.localRotation = Quaternion.Euler(0, 0, angle);
    }

    public void Show(ChampionInPlay champion) {
        var data = champion.Data;
        var form = champion.Form;
        title.text = form.displayName;
        faction.text = data.faction;
        effect.text = form.effect;
        attack.text = champion.Attack.ToString();
        defense.text = champion.Health.ToString();
        defense.color = champion.Damage > 0 ? Hurt : defenseColor;

        artwork.sprite = form.artwork;
        artwork.color = form.artwork ? Color.white : new Color(.22f, .25f, .3f);
        artwork.material = champion.IsFinalForm ? data.finalFormMaterial : null;
        CardArt.Cover(artwork, artworkWindow);
        factionEmblem.sprite = data.factionEmblem;
        factionEmblem.enabled = data.factionEmblem;

        // A second universal item takes the signature item's place.
        var items = champion.Universals;
        tint.color = champion.Frozen ? new Color(.4f, .75f, 1, .5f) : champion.Warded ? new Color(1, .8f, .25f, .28f) : Color.clear;
        status.text = StatusOf(champion);
        SetSlot(signatureSlot, signatureLabel, champion.Signature ? champion.Signature : items.Count > 1 ? items[1] : null, "S");
        SetSlot(universalSlot, universalLabel, items.Count > 0 ? items[0] : null, "U");
    }

    // What support cards are doing to the champion right now.
    static string StatusOf(ChampionInPlay champion) {
        string text = "";
        if (champion.Frozen) text += "Frozen\n";
        if (champion.Warded) text += "Warded\n";
        if (champion.TurnAttack > 0) text += "+" + champion.TurnAttack + " this turn\n";
        if (champion.AttacksLeft > 1) text += champion.AttacksLeft + " attacks\n";
        if (champion.ItemsDoubled) text += "Items x2\n";
        return text.TrimEnd();
    }

    static void SetSlot(Image image, Text label, EquipmentData item, string empty) {
        image.sprite = item ? item.slotIcon : null;
        image.color = image.sprite ? Color.white : new Color(.10f, .09f, .07f);
        label.text = image.sprite ? "" : item ? item.displayName : empty;
    }
}
