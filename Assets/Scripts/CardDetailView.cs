using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

// The large description of one card at the side of the screen. Display only.
public class CardDetailView : MonoBehaviour {
    public Image artwork;
    public Text title, subtitle, attack, defense, body;
    int titleSize;
    public Button close;
    [Tooltip("Space for the painting. All of it is always visible.")]
    public Vector2 artworkWindow = new Vector2(244, 150);

    Image backdrop, crest, attackGem, defenseGem;
    Text attackLabel, defenseLabel;
    ScreenLook look;
    // Lower edge of the text about the card, and its upper edge with and without the row of numbers above it.
    float bodyBottom, bodyTop, bodyTopAlone;
    // How much of the painting's height the text has taken, and whether it may do that.
    float taken;
    bool canGrow = true;
    const float MostTaken = 50;
    const int Readable = 13;

    const string Gold = "#FFD27A", Faded = "#A7A9B8", Red = "#FFA796";

    // Gives the panel the look of the cards: the same lettering, and the numbers in the same gems.
    public void Dress(ScreenLook screenLook) {
        look = screenLook;
        foreach (var old in new[] { "Attack icon", "Defense icon" }) {
            var icon = transform.Find(old);
            if (icon) icon.gameObject.SetActive(false);
        }
        var mask = (RectTransform)artwork.transform.parent;
        // On a tablet the text needs the space more than the painting does.
        float less = Phone.On ? 36 : 0;
        if (less > 0) {
            artworkWindow.y -= less;
            mask.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, mask.rect.height - less);
            mask.anchoredPosition += Vector2.up * less / 2;
            attack.rectTransform.anchoredPosition += Vector2.up * less;
            defense.rectTransform.anchoredPosition += Vector2.up * less;
        }
        attackGem = AddGem(look.attackGem, attack, -92, out attackLabel);
        defenseGem = AddGem(look.defenseGem, defense, 22, out defenseLabel);
        var frame = ScreenLook.Add((RectTransform)transform, "Frame", look.thinFrame, mask.anchoredPosition, mask.rect.size + Vector2.one * 4);
        frame.type = Image.Type.Sliced;
        crest = look.AddCrest((RectTransform)transform);

        var rect = body.rectTransform;
        bodyBottom = rect.anchoredPosition.y - rect.rect.height / 2;
        bodyTop = rect.anchoredPosition.y + rect.rect.height / 2 + less;
        bodyTopAlone = mask.anchoredPosition.y - mask.rect.height / 2 - 10;
    }

    // For phones: the painting is small and beside the name, and everything else is large enough to read.
    public void BecomeLarge(Vector2 size) {
        canGrow = false;
        const float Art = 178, ArtHeight = 132, Edge = 18;
        ((RectTransform)transform).sizeDelta = size;
        float left = -size.x / 2 + Edge, top = size.y / 2 - Edge, beside = left + Art + 16, wide = size.x / 2 - Edge - beside;
        void Put(Text text, float x, float y, float width, float height, int letters, TextAnchor anchor) {
            text.rectTransform.anchoredPosition = new Vector2(x + width / 2, y - height / 2);
            text.rectTransform.sizeDelta = new Vector2(width, height);
            text.fontSize = letters;
            text.alignment = anchor;
        }
        var mask = (RectTransform)artwork.transform.parent;
        mask.sizeDelta = artworkWindow = new Vector2(Art, ArtHeight);
        var frame = (RectTransform)transform.Find("Frame");
        frame.sizeDelta = artworkWindow + Vector2.one * 4;
        frame.anchoredPosition = mask.anchoredPosition = new Vector2(left + Art / 2, top - ArtHeight / 2);
        crest.rectTransform.anchoredPosition = new Vector2(0, size.y / 2 - 2);

        Put(title, beside, top, wide - 46, 56, 38, TextAnchor.MiddleLeft);
        Put(subtitle, beside, top - 58, wide, 74, 24, TextAnchor.UpperLeft);
        Phone.Fit(subtitle, 17);
        var cross = (RectTransform)close.transform;
        cross.anchoredPosition = new Vector2(size.x / 2 - 34, size.y / 2 - 34);
        cross.localScale = Vector3.one * 1.6f;

        float row = top - ArtHeight - 38, half = (size.x - 2 * Edge) / 2;
        for (int i = 0; i < 2; i++) {
            var (gem, number, label) = i == 0 ? (attackGem, attack, attackLabel) : (defenseGem, defense, defenseLabel);
            float x = left + half * i;
            gem.rectTransform.anchoredPosition = new Vector2(x + 28, row);
            gem.rectTransform.sizeDelta = Vector2.one * 58;
            Put(number, x - 2, row + 26, 60, 50, 32, TextAnchor.MiddleCenter);
            Put(label, x + 66, row + 30, half - 70, 60, 25, TextAnchor.MiddleLeft);
        }
        bodyTopAlone = top - ArtHeight - 14;
        bodyTop = row - 38;
        bodyBottom = -size.y / 2 + Edge;
        body.rectTransform.anchoredPosition = Vector2.zero;
        body.rectTransform.sizeDelta = new Vector2(size.x - 2 * Edge, 100);
        body.fontSize = body.resizeTextMaxSize = 29;
        body.resizeTextMinSize = 18;
        titleSize = 0;
    }

    // Moves a number into a gem and writes its name beside it.
    Image AddGem(Sprite sprite, Text number, float x, out Text label) {
        float y = number.rectTransform.anchoredPosition.y;
        var gem = ScreenLook.Add((RectTransform)transform, number.name + " gem", sprite, new Vector2(x, y), Vector2.one * 46);
        label = Instantiate(number, transform);
        label.name = number.name + " label";
        label.font = look.body;
        label.fontSize = 16;
        label.alignment = TextAnchor.MiddleLeft;
        label.color = subtitle.color;
        label.rectTransform.anchoredPosition = new Vector2(x + 62, y);
        label.rectTransform.sizeDelta = new Vector2(70, 40);
        number.alignment = TextAnchor.MiddleCenter;
        number.rectTransform.anchoredPosition = new Vector2(x, y + 1);
        number.rectTransform.sizeDelta = new Vector2(46, 40);
        number.transform.SetAsLastSibling();
        number.gameObject.AddComponent<Outline>().effectColor = new Color(.02f, .015f, .03f, .9f);
        return gem;
    }

    void ShowNumbers(bool visible) {
        foreach (var part in new Graphic[] { attack, defense, attackLabel, defenseLabel, attackGem, defenseGem }) part.enabled = visible;
        attackLabel.text = "Attack";
        defenseLabel.text = "Defense";
        PlaceBody();
    }

    void PlaceBody() {
        float top = attack.enabled ? bodyTop : bodyTopAlone;
        body.rectTransform.anchoredPosition = new Vector2(body.rectTransform.anchoredPosition.x, (top + bodyBottom) / 2);
        body.rectTransform.sizeDelta = new Vector2(body.rectTransform.sizeDelta.x, top - bodyBottom);
    }

    // The sign on the upper edge says what kind of card this is, just like on the card.
    void ShowCrest(Sprite sprite, Color color, float size) {
        crest.sprite = sprite;
        crest.color = color;
        crest.rectTransform.sizeDelta = Vector2.one * size;
        // Only the plain gem needs a rim: the seals have their own.
        crest.transform.GetChild(0).gameObject.SetActive(sprite == look.gem);
    }

    public void Hide() => gameObject.SetActive(false);

    // A champion that is not in play is shown in its base form. Status is a line about what it can do right now.
    public void ShowChampion(ChampionInPlay champion, bool inPlay, string status) {
        var data = champion.Data;
        var form = champion.Form;
        string stage = champion.IsFinalForm ? "Final form" : champion.Signature ? "Signature form" : "Base form";
        ShowCommon(form.displayName, data.isTroop ? data.Kind : data.Kind + "  •  " + stage, data.faction, form.artwork, champion.IsFinalForm ? data.finalFormMaterial : null, champion.IsFinalForm ? data.livingPicture : null);
        if (data.isTroop) ShowCrest(look.troopEmblem, Color.white, 44);
        else ShowCrest(look.gem, data.auraColor, 26);
        ShowNumbers(true);
        attack.text = champion.Attack.ToString();
        defense.text = champion.Damage > 0 ? "<color=" + Red + ">" + champion.Health + "</color>" : champion.Defense.ToString();
        if (champion.Damage > 0) defenseLabel.text += "\n<color=" + Faded + ">of " + champion.Defense + "</color>";

        // Without forms to come there is room for empty lines.
        bool roomy = champion.IsFinalForm || data.isTroop;
        var text = new StringBuilder();
        if (!string.IsNullOrEmpty(status)) text.AppendLine("<color=" + Gold + ">" + status + "</color>");
        if (data.usesEdge) text.AppendLine(CriticalRule(!inPlay ? "" : champion.CanStrike ? " (ready)" : " (" + champion.Edge + " of " + ChampionInPlay.FullEdge + " attacks)", champion.StrikeFactor));
        if (data.ability) text.Append("<color=" + Gold + ">" + data.ability.displayName + ":</color> ");
        if (!string.IsNullOrEmpty(form.effect)) text.AppendLine(data.isTroop ? "<i>" + form.effect + "</i>" : form.effect);

        if (inPlay && champion.Equipment.Count > 0) {
            if (roomy) text.AppendLine();
            foreach (var card in champion.Equipment) {
                var item = (EquipmentData)card.Data;
                text.AppendLine(item.displayName + "  <color=" + Faded + ">" + Bonus(item) + (champion.ItemsDoubled ? ", doubled" : "") + "</color>");
            }
        }
        // Its critical hit has a line of its own.
        var buffs = inPlay ? champion.Buffs.Where(b => b.Sign.Icon != Icon.Edge).ToList() : new List<Buff>();
        if (buffs.Count > 0) {
            if (roomy) text.AppendLine();
            foreach (var buff in buffs) text.AppendLine(buff.Source + "  <color=" + Faded + ">" + buff.Summary + "</color>");
        }
        if (data.isTroop) text.AppendLine().AppendLine("Troops never evolve, have no ability and hold one universal item. Every other card treats them like champions.");
        else if (champion.Level < 2) text.AppendLine("<color=" + Gold + ">Evolves into</color>");
        if (!data.isTroop && champion.Level < 1) AddForm(text, data.signatureForm, "signature item");
        if (!data.isTroop && champion.Level < 2) AddForm(text, data.finalForm, "+ universal item");
        body.text = text.ToString().TrimEnd();
        if (canGrow && Letters < Readable) MakeRoom(MostTaken);
    }

    // The size of the letters with which all of the text fits.
    float Letters {
        get {
            var generator = body.cachedTextGeneratorForLayout;
            generator.Populate(body.text, body.GetGenerationSettings(body.rectTransform.rect.size));
            return generator.fontSizeUsedForBestFit / body.pixelsPerUnit;
        }
    }

    // A long text gets some of the space of the painting, which is still shown whole.
    void MakeRoom(float amount) {
        float change = amount - taken;
        if (change == 0) return;
        taken = amount;
        artworkWindow.y -= change;
        var mask = (RectTransform)artwork.transform.parent;
        foreach (var rect in new[] { mask, (RectTransform)transform.Find("Frame") }) {
            rect.sizeDelta -= Vector2.up * change;
            rect.anchoredPosition += Vector2.up * change / 2;
        }
        foreach (var part in new Graphic[] { attack, defense, attackLabel, defenseLabel, attackGem, defenseGem }) part.rectTransform.anchoredPosition += Vector2.up * change;
        backdrop.rectTransform.sizeDelta = artworkWindow;
        CardArt.Fit(artwork, artworkWindow);
        bodyTop += change;
        bodyTopAlone += change;
        PlaceBody();
    }

    // Owner is the champion a signature item belongs to.
    public void ShowEquipment(EquipmentData item, ChampionData owner) {
        ShowCommon(item.displayName, owner ? owner.CardName + "'s signature item" : "Universal item", item.faction, item.cardArtwork, null);
        if (owner) ShowCrest(look.gem, owner.auraColor, 26);
        else ShowCrest(look.equipmentSeal, Color.white, 30);
        ShowNumbers(true);
        attack.text = "+" + item.attackBonus;
        defense.text = "+" + item.defenseBonus;

        var text = new StringBuilder();
        text.AppendLine(owner
            ? "Only " + owner.CardName + " can use this. It evolves " + owner.CardName + " into the signature form."
            : "Fits any champion or troop with a free item slot. A champion that also has its signature item reaches the final form.");
        if (!string.IsNullOrEmpty(item.effect)) text.AppendLine().AppendLine(item.effect);
        if (!string.IsNullOrEmpty(item.flavorText)) text.AppendLine().AppendLine("<i>" + item.flavorText + "</i>");
        body.text = text.ToString().TrimEnd();
    }

    public void ShowSupport(SupportData support, string status) {
        ShowCommon(support.displayName, support.IsField ? "Field card" : "Support card", support.faction, support.artwork, null);
        ShowCrest(support.IsField ? look.fieldSeal : look.supportSeal, Color.white, 30);
        var boost = support as StatBoostSupport;
        ShowNumbers(boost);
        attack.text = boost ? "+" + boost.attackBonus : "";
        defense.text = boost ? "+" + boost.defenseBonus : "";

        var text = new StringBuilder();
        if (!string.IsNullOrEmpty(status)) text.AppendLine("<color=" + Gold + ">" + status + "</color>").AppendLine();
        text.AppendLine(support.effectDescription);
        if (RuleOf(support) is { Length: > 0 } rule) text.AppendLine().AppendLine(rule);
        if (!string.IsNullOrEmpty(support.flavorText)) text.AppendLine().AppendLine("<i>" + support.flavorText + "</i>");
        body.text = text.ToString().TrimEnd();
    }

    void ShowCommon(string name, string kind, string faction, Sprite art, Material material, string film = null) {
        gameObject.SetActive(true);
        MakeRoom(0);
        title.text = name;
        // A long name must not run into the close button.
        if (titleSize == 0) titleSize = title.fontSize;
        for (title.fontSize = titleSize; title.fontSize > 12 && title.preferredWidth > title.rectTransform.rect.width - 22;) title.fontSize--;
        subtitle.text = string.IsNullOrEmpty(faction) ? kind : kind + "\n" + faction;
        artwork.sprite = art;
        artwork.color = art ? Color.white : new Color(.22f, .25f, .3f);
        LivingPicture.Show(artwork, film, material);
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

    // The rule that a card needs to be understood. Empty for cards that say everything themselves.
    public static string RuleOf(CardData card) =>
        card is ChampionData { usesEdge: true } champion ? CriticalRule("", champion.ability ? champion.ability.StrikeFactor(null) : 2)
        : card is SupportData support && support.effectDescription.Contains("critical hit") ? CriticalRule("", 2) : "";

    // Explains the critical hits of the Silent Blades. Now is how far a champion in play has come.
    static string CriticalRule(string now, int factor) => "<color=" + Gold + ">Critical hit" + now + ":</color> After " + ChampionInPlay.FullEdge
        + " attacks, the next one deals " + (factor == 3 ? "triple" : "double") + " damage, and the enemy can't hit back. Troops don't have this.";

    static string Bonus(EquipmentData item) => "+" + item.attackBonus + " attack, +" + item.defenseBonus + " defense";

    // A form that is still to come, with what its ability will do.
    static void AddForm(StringBuilder text, ChampionData.Form form, string needs) {
        text.Append(form.displayName + "  " + form.attack + " / " + form.defense + "  <color=" + Faded + ">(" + needs + ")");
        if (!string.IsNullOrEmpty(form.effect)) text.Append("\n" + form.effect);
        text.AppendLine("</color>");
    }
}
