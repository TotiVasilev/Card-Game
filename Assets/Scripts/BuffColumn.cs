using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// The medallions on the right edge of a champion card, one for each effect on it. Expanded, a label slides out of
// each one with the name of the card it comes from and what it does.
public class BuffColumn : MonoBehaviour {
    const float Size = 54, Step = 50, LabelHeight = 46, SlideTime = .16f, Delay = .04f;
    // Where the column starts, seen from the middle of the card. Half of each medallion is outside the card.
    const float Edge = 95, Top = 104;
    // On a card that is upside down this corner has the attack number, so the column starts below it.
    const float TopTurned = 70;

    static readonly Color Plate = new Color(.09f, .06f, .045f, .96f), Trim = new Color(.78f, .57f, .26f), Cream = new Color(1, .93f, .8f);

    class Badge {
        public RectTransform root, plate;
        public Image medallion;
        public Text amount, label;
        public float width;
    }

    readonly List<Badge> badges = new List<Badge>();
    Font font;
    int count;
    bool expanded;
    float slide;

    // Drawn right below the card back, so face-down cards hide it.
    public static BuffColumn Create(Transform card, Transform below, Font font) {
        var column = new GameObject("Buffs", typeof(RectTransform)).AddComponent<BuffColumn>();
        column.transform.SetParent(card, false);
        column.transform.SetSiblingIndex(below.GetSiblingIndex());
        column.font = font;
        return column;
    }

    public void Show(IEnumerable<Buff> buffs) {
        count = 0;
        foreach (var buff in buffs) {
            if (count == badges.Count) badges.Add(MakeBadge());
            var badge = badges[count++];
            badge.root.gameObject.SetActive(true);
            badge.medallion.sprite = Icons.Of(buff.Sign.Icon);
            badge.amount.text = buff.Sign.Text;
            badge.label.text = "<b><color=#FFD27A>" + buff.Source + "</color></b>\n" + buff.Summary;
            badge.width = badge.label.preferredWidth + Size / 2 + 26;
        }
        for (int i = count; i < badges.Count; i++) badges[i].root.gameObject.SetActive(false);
        Slide();
    }

    public bool Expanded {
        get => expanded;
        set {
            if (expanded == value) return;
            expanded = value;
            enabled = true;
        }
    }

    // Keeps the column upright at the top right, whichever way the card is turned.
    public void SetCardAngle(float angle) {
        transform.localRotation = Quaternion.Euler(0, 0, -angle);
        float top = Mathf.Lerp(Top, TopTurned, Mathf.Abs(Mathf.DeltaAngle(0, angle)) / 180);
        for (int i = 0; i < badges.Count; i++) badges[i].root.anchoredPosition = new Vector2(Edge, top - i * Step);
    }

    void Update() {
        float end = SlideTime + Delay * count;
        slide = expanded ? Mathf.Min(end, slide + Time.unscaledDeltaTime) : Mathf.Max(0, Mathf.Min(slide, end) - Time.unscaledDeltaTime * 2);
        Slide();
        if (slide == (expanded ? end : 0)) enabled = false;
    }

    void Slide() {
        for (int i = 0; i < count; i++) {
            float t = Mathf.Clamp01((slide - Delay * i) / SlideTime);
            var badge = badges[i];
            badge.plate.gameObject.SetActive(t > 0);
            badge.plate.sizeDelta = new Vector2(badge.width * (1 - (1 - t) * (1 - t)), LabelHeight);
            badge.label.color = new Color(Cream.r, Cream.g, Cream.b, Mathf.Clamp01(t * 2 - 1));
        }
    }

    Badge MakeBadge() {
        var badge = new Badge { root = Child("Buff", transform) };
        badge.root.anchoredPosition = new Vector2(Edge, Top - badges.Count * Step);

        // The plate starts behind the medallion and grows to the right.
        badge.plate = Child("Label", badge.root);
        badge.plate.pivot = new Vector2(0, .5f);
        Picture(badge.plate).color = Trim;
        var inside = Child("Inside", badge.plate);
        inside.anchorMin = Vector2.zero;
        inside.anchorMax = Vector2.one;
        inside.offsetMin = Vector2.one * 1.5f;
        inside.offsetMax = Vector2.one * -1.5f;
        Picture(inside).color = Plate;
        badge.label = Words(badge.plate, 15, TextAnchor.MiddleLeft);
        badge.label.rectTransform.anchorMin = badge.label.rectTransform.anchorMax = new Vector2(0, .5f);
        badge.label.rectTransform.pivot = new Vector2(0, .5f);
        badge.label.rectTransform.anchoredPosition = new Vector2(Size / 2 + 9, 0);

        var medallion = Child("Medallion", badge.root);
        medallion.sizeDelta = Vector2.one * Size;
        badge.medallion = Picture(medallion);
        badge.amount = Words(badge.root, 21, TextAnchor.MiddleCenter);
        badge.amount.fontStyle = FontStyle.Bold;
        badge.amount.rectTransform.anchoredPosition = new Vector2(0, -17);
        var outline = badge.amount.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0, 0, 0, .9f);
        outline.effectDistance = new Vector2(1.6f, -1.6f);
        return badge;
    }

    static RectTransform Child(string name, Transform parent) {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        return rect;
    }

    static Image Picture(RectTransform rect) {
        var image = rect.gameObject.AddComponent<Image>();
        image.raycastTarget = false;
        return image;
    }

    Text Words(Transform parent, int size, TextAnchor alignment) {
        var text = Child("Text", parent).gameObject.AddComponent<Text>();
        text.font = font;
        text.fontSize = size;
        text.alignment = alignment;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        return text;
    }
}
