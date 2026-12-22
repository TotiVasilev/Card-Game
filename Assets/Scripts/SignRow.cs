using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Shows signs next to each other, centered.
public class SignRow : MonoBehaviour {
    const float Gap = 5;

    readonly List<Text> texts = new List<Text>();
    readonly List<Image> pictures = new List<Image>();
    Text style;
    CanvasGroup group;
    float iconSize;

    public RectTransform Rect => (RectTransform)transform;
    public float Alpha { set => group.alpha = value; }

    // The row appears where the style text is and copies its font. The style text itself stays empty.
    public static SignRow Create(Text style, float iconSize) {
        var row = new GameObject(style.name + " signs", typeof(RectTransform)).AddComponent<SignRow>();
        row.transform.SetParent(style.transform.parent, false);
        row.transform.SetSiblingIndex(style.transform.GetSiblingIndex() + 1);
        row.Rect.anchoredPosition = style.rectTransform.anchoredPosition;
        row.group = row.gameObject.AddComponent<CanvasGroup>();
        row.group.blocksRaycasts = false;
        row.style = style;
        row.iconSize = iconSize;
        return row;
    }

    public void Show(Color color, IReadOnlyList<Sign> signs) {
        while (texts.Count < signs.Count) AddPair();
        float width = -Gap;
        for (int i = 0; i < texts.Count; i++) {
            bool used = i < signs.Count;
            texts[i].gameObject.SetActive(used && !string.IsNullOrEmpty(signs[i].Text));
            pictures[i].gameObject.SetActive(used && signs[i].Icon != Icon.None);
            if (!used) continue;
            texts[i].text = signs[i].Text;
            texts[i].color = color;
            pictures[i].sprite = Icons.Of(signs[i].Icon);
            width += TextWidth(i) + IconWidth(i) + Gap;
        }
        float x = -width / 2;
        for (int i = 0; i < signs.Count; i++) {
            float textWidth = TextWidth(i);
            texts[i].rectTransform.anchoredPosition = new Vector2(x + textWidth / 2, 0);
            pictures[i].rectTransform.anchoredPosition = new Vector2(x + textWidth + iconSize / 2, 0);
            x += textWidth + IconWidth(i) + Gap;
        }
    }

    float TextWidth(int i) => texts[i].gameObject.activeSelf ? texts[i].preferredWidth : 0;
    float IconWidth(int i) => pictures[i].gameObject.activeSelf ? iconSize : 0;

    void AddPair() {
        var text = Instantiate(style, transform);
        text.rectTransform.anchorMin = text.rectTransform.anchorMax = text.rectTransform.pivot = Vector2.one / 2;
        text.alignment = TextAnchor.MiddleCenter;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        texts.Add(text);
        var picture = new GameObject("Icon", typeof(RectTransform)).AddComponent<Image>();
        picture.transform.SetParent(transform, false);
        picture.rectTransform.sizeDelta = Vector2.one * iconSize;
        picture.preserveAspect = true;
        picture.raycastTarget = false;
        pictures.Add(picture);
    }
}
