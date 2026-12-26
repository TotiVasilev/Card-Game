using UnityEngine;
using UnityEngine.UI;

// The lettering and ornaments of everything around the cards, so that it matches them. There is one asset,
// "Screen Look" in the Resources folder, where they can be replaced.
[CreateAssetMenu(fileName = "Screen Look", menuName = "Cards/Screen Look")]
public class ScreenLook : ScriptableObject {
    [Tooltip("Names, numbers and buttons.")]
    public Font heading;
    [Tooltip("Everything that is read as a sentence.")]
    public Font body;
    [Tooltip("Texts from this size on use the heading font.")]
    public int headingFrom = 17;
    public Sprite button, thinFrame;
    [Header("Menu")]
    public Sprite glow;
    public Sprite ring;
    [Tooltip("White on the left that fades out toward the right.")]
    public Sprite fade;
    [Header("Collection")]
    [Tooltip("What summons cost.")]
    public Sprite crystal;
    [Tooltip("What cards become that the player has already.")]
    public Sprite echo;
    [Header("Ornaments")]
    public Sprite attackGem;
    public Sprite defenseGem, gem, gemRim, supportSeal, fieldSeal, equipmentSeal;
    [Tooltip("Takes the colors out of what an empty item slot shows.")]
    public Material emptySlot;
    [Tooltip("The shape and the rim of a round picture.")]
    public Sprite medallion, medallionRim;
    [Header("Troops")]
    [Tooltip("The border, the shape and the light of the champion card when it shows a troop.")]
    public Sprite troopFrame;
    public Sprite troopShape, troopGlow;
    [Tooltip("The shield from the upper edge of that border.")]
    public Sprite troopEmblem;
    [Header("Card back")]
    public Sprite runes;
    public Material runesMaterial;
    public Color runesColor = new Color(.7f, .88f, 1, .9f);

    public static readonly Color Gold = new Color(1, .74f, .3f);
    public static readonly Color Cream = new Color(1, .91f, .73f);
    static ScreenLook loaded;

    public static ScreenLook Get => loaded ? loaded : loaded = Resources.Load<ScreenLook>("Screen Look");

    // Gives every text on the screen the lettering of the cards.
    public void Letter(Transform screen) {
        foreach (var text in screen.GetComponentsInChildren<Text>(true)) {
            bool large = text.fontSize >= headingFrom;
            // Both fonts are drawn smaller than the usual one at the same size.
            float grow = large ? 1.2f : 1.15f;
            text.font = large ? heading : body;
            text.fontStyle = FontStyle.Normal;
            text.fontSize = Mathf.RoundToInt(text.fontSize * grow);
            text.resizeTextMaxSize = Mathf.RoundToInt(text.resizeTextMaxSize * grow);
            if (!text.resizeTextForBestFit) text.verticalOverflow = VerticalWrapMode.Overflow;
        }
    }

    public void Dress(Button target) {
        var image = target.GetComponent<Image>();
        image.sprite = button;
        image.type = Image.Type.Sliced;
    }

    // Runes that turn around the emblem of a card back that is a picture on the table.
    public void AddRunes(RectTransform cardBack) {
        var image = Add(cardBack, "Runes", runes, Vector2.zero, Vector2.one * (cardBack.rect.width * 240 / 380));
        image.material = runesMaterial;
        image.color = runesColor;
    }

    // A gem on the middle of the upper edge of a panel, like the one in a champion's crown.
    public Image AddCrest(RectTransform panel) {
        var image = Add(panel, "Crest", gem, new Vector2(0, panel.rect.height / 2 - 2), Vector2.one * 26);
        image.color = Gold;
        Add(image.rectTransform, "Rim", gemRim, Vector2.zero, Vector2.one * 28);
        return image;
    }

    public void AddFrame(RectTransform around, float margin) {
        var image = Add(around, "Frame", thinFrame, Vector2.zero, around.rect.size + Vector2.one * (margin * 2));
        image.type = Image.Type.Sliced;
    }

    // A text in the given room around a point of its parent. Large ones use the heading font.
    public Text Write(Transform parent, string words, int size, Vector2 position, Vector2 room, TextAnchor anchor, Color color) {
        var text = new GameObject(words.Length > 0 ? words : "Text", typeof(RectTransform)).AddComponent<Text>();
        text.transform.SetParent(parent, false);
        text.rectTransform.sizeDelta = room;
        text.rectTransform.anchoredPosition = position;
        text.font = size >= headingFrom ? heading : body;
        text.fontSize = Phone.Letters(size);
        text.alignment = anchor;
        text.color = color;
        text.text = words;
        text.raycastTarget = false;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        return text;
    }

    public static Image Add(RectTransform parent, string name, Sprite sprite, Vector2 position, Vector2 size) {
        var image = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
        image.transform.SetParent(parent, false);
        image.rectTransform.anchoredPosition = position;
        image.rectTransform.sizeDelta = size;
        image.sprite = sprite;
        image.raycastTarget = false;
        return image;
    }
}
