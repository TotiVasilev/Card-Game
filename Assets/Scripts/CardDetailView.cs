using System.Text;
using UnityEngine;
using UnityEngine.UI;

// The large description of one card at the side of the screen. Display only.
public class CardDetailView : MonoBehaviour {
    public Image artwork;
    public Text title, subtitle, attack, defense, body;
    public Button close;
    [Tooltip("Space for the painting. All of it is always visible.")]
    public Vector2 artworkWindow = new Vector2(244, 150);

    Image backdrop;

    const string Gold = "#FFD27A", Faded = "#A99C86", Red = "#FF7A66";

    public void Hide() => gameObject.SetActive(false);

    // A champion that is not in play is shown in its base form. Status is a line about what it can do right now.
    public void ShowChampion(ChampionInPlay champion, bool inPlay, string status) {
        var data = champion.Data;
        var form = champion.Form;
        string stage = champion.IsFinalForm ? "Final form" : champion.Signature ? "Signature form" : "Base form";
        ShowCommon(form.displayName, "Champion  •  " + stage, data.faction, form.artwork, champion.IsFinalForm ? data.finalFormMaterial : null);
        attack.text = champion.Attack.ToString();
        defense.text = champion.Damage > 0 ? "<color=" + Red + ">" + champion.Health + "</color> / " + champion.Defense : champion.Defense.ToString();

        var text = new StringBuilder();
        if (!string.IsNullOrEmpty(status)) text.AppendLine("<color=" + Gold + ">" + status + "</color>");
        if (data.ability) text.AppendLine("<b>" + data.ability.displayName + "</b>");
        if (!string.IsNullOrEmpty(form.effect)) text.AppendLine(form.effect);
        if (text.Length > 0) text.AppendLine();

        if (inPlay && champion.Equipment.Count > 0) {
            foreach (var card in champion.Equipment) {
                var item = (EquipmentData)card.Data;
                text.AppendLine(item.displayName + "  <color=" + Faded + ">" + Bonus(item) + (champion.ItemsDoubled ? ", doubled" : "") + "</color>");
            }
            text.AppendLine();
        }
        if (inPlay) {
            int before = text.Length;
            foreach (var buff in champion.Buffs) text.AppendLine(buff.Source + "  <color=" + Faded + ">" + buff.Summary + "</color>");
            if (text.Length > before) text.AppendLine();
        }
        text.AppendLine("<color=" + Gold + ">Forms</color>");
        AddForm(text, data.baseForm, "", form, false);
        AddForm(text, data.signatureForm, "signature item", form, champion.Level < 1);
        AddForm(text, data.finalForm, "+ universal item", form, champion.Level < 2);
        body.text = text.ToString().TrimEnd();
    }

    // Owner is the name of the champion a signature item belongs to.
    public void ShowEquipment(EquipmentData item, string owner) {
        ShowCommon(item.displayName, item.signature ? "Signature item" : "Universal item", item.faction, item.cardArtwork, null);
        attack.text = "+" + item.attackBonus;
        defense.text = "+" + item.defenseBonus;

        var text = new StringBuilder();
        text.AppendLine(item.signature
            ? "Only " + owner + " can use this. It evolves " + owner + " into the signature form."
            : "Fits any champion with a free item slot. A champion that also has its signature item reaches the final form.");
        if (!string.IsNullOrEmpty(item.effect)) text.AppendLine().AppendLine(item.effect);
        if (!string.IsNullOrEmpty(item.flavorText)) text.AppendLine().AppendLine("<i>" + item.flavorText + "</i>");
        body.text = text.ToString().TrimEnd();
    }

    public void ShowSupport(SupportData support, string status) {
        ShowCommon(support.displayName, support.IsField ? "Field card" : "Support card", support.faction, support.artwork, null);
        var boost = support as StatBoostSupport;
        attack.text = boost ? "+" + boost.attackBonus : "–";
        defense.text = boost ? "+" + boost.defenseBonus : "–";

        var text = new StringBuilder();
        if (!string.IsNullOrEmpty(status)) text.AppendLine("<color=" + Gold + ">" + status + "</color>").AppendLine();
        text.AppendLine(support.effectDescription);
        if (!string.IsNullOrEmpty(support.flavorText)) text.AppendLine().AppendLine("<i>" + support.flavorText + "</i>");
        body.text = text.ToString().TrimEnd();
    }

    void ShowCommon(string name, string kind, string faction, Sprite art, Material material) {
        gameObject.SetActive(true);
        title.text = name;
        subtitle.text = string.IsNullOrEmpty(faction) ? kind : kind + "\n" + faction;
        artwork.sprite = art;
        artwork.color = art ? Color.white : new Color(.22f, .25f, .3f);
        artwork.material = material;
        CardArt.Fit(artwork, artworkWindow);
        // The space beside the painting is filled with a blur of it.
        if (!backdrop) {
            backdrop = Instantiate(artwork, artwork.transform.parent);
            backdrop.transform.SetSiblingIndex(artwork.transform.GetSiblingIndex());
            backdrop.material = Resources.Load<Material>("Painting Blur");
            backdrop.rectTransform.sizeDelta = artworkWindow;
        }
        backdrop.sprite = art;
        backdrop.enabled = art;
    }

    static string Bonus(EquipmentData item) => "+" + item.attackBonus + " attack, +" + item.defenseBonus + " defense";

    static void AddForm(StringBuilder text, ChampionData.Form form, string needs, ChampionData.Form current, bool upcoming) {
        string line = form.displayName + "  " + form.attack + " / " + form.defense;
        if (needs != "") line += "  (" + needs + ")";
        // The forms that are still to come also say what their ability will do.
        if (upcoming && !string.IsNullOrEmpty(form.effect)) line += "\n" + form.effect;
        text.AppendLine(form == current ? line : "<color=" + Faded + ">" + line + "</color>");
    }
}
