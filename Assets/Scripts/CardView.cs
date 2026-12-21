using UnityEngine;
using UnityEngine.UI;

// Display-only component for champion cards.
public class CardView : MonoBehaviour {
    public Image artwork, factionEmblem, signatureSlot, universalSlot, fireOverlay;
    public Text title, faction, attack, defense, effect, signatureLabel, universalLabel;
    [Tooltip("Visible area the artwork has to fill.")]
    public Vector2 artworkWindow = new Vector2(190, 180);

    public void Show(ChampionInPlay champion) {
        var data = champion.Data;
        var form = champion.Form;
        title.text = form.displayName;
        faction.text = data.faction;
        effect.text = form.effect;
        attack.text = champion.Attack.ToString();
        defense.text = champion.Defense.ToString();

        artwork.sprite = form.artwork;
        artwork.color = form.artwork ? Color.white : new Color(.22f, .25f, .3f);
        CardArt.Cover(artwork, artworkWindow);
        factionEmblem.sprite = data.factionEmblem;
        factionEmblem.enabled = data.factionEmblem;

        SetSlot(signatureSlot, signatureLabel, champion.Signature, "S");
        SetSlot(universalSlot, universalLabel, champion.Universal, "U");
        fireOverlay.gameObject.SetActive(champion.Universal && champion.Universal.fireVisual);
    }

    static void SetSlot(Image image, Text label, EquipmentData item, string empty) {
        image.sprite = item ? item.slotIcon : null;
        image.color = image.sprite ? Color.white : new Color(.10f, .09f, .07f);
        label.text = image.sprite ? "" : item ? item.displayName : empty;
    }

    void Update() {
        if (!fireOverlay.gameObject.activeSelf) return;
        var color = fireOverlay.color;
        color.a = .20f + .12f * Mathf.Sin(Time.time * 5);
        fireOverlay.color = color;
    }
}
