using UnityEngine;
using UnityEngine.UI;

// On a phone the words on a small card can't be read. As long as a card is small, it shows a large name and large
// numbers instead. Its words are back when it is large, and one tap shows them beside it.
public class ClearFace : MonoBehaviour {
    const float SmallerThan = .9f;

    // For cards whose words are written beside them, or whose size on the screen can't be measured.
    public bool Always { get; set; }

    Text title, name;
    Text[] words;
    Component[] numbers;
    Canvas canvas;
    bool clear;

    // Name is lent its lettering from the title. Middle and height are the room for it.
    public static void Add(Component card, Text title, float top, float height, Text[] words, params Component[] numbers) {
        if (!Phone.On) return;
        var face = card.gameObject.AddComponent<ClearFace>();
        face.title = title;
        face.words = words;
        face.numbers = numbers;
        // The line with the kind of the card is too small to be read, so the effect gets its room.
        var effect = words[0];
        words[1].enabled = false;
        effect.rectTransform.sizeDelta += new Vector2(2, 11);
        effect.rectTransform.anchoredPosition += new Vector2(0, 5.5f);
        effect.resizeTextForBestFit = true;
        effect.resizeTextMaxSize = 20;
        effect.resizeTextMinSize = 10;
        effect.verticalOverflow = VerticalWrapMode.Truncate;
        var name = face.name = Instantiate(title, title.transform.parent);
        name.gameObject.name = "Large name";
        name.transform.SetSiblingIndex(title.transform.GetSiblingIndex() + 1);
        name.rectTransform.sizeDelta = new Vector2(174, height);
        name.rectTransform.anchoredPosition = new Vector2(0, top - height / 2);
        name.alignment = TextAnchor.UpperCenter;
        name.horizontalOverflow = HorizontalWrapMode.Wrap;
        name.verticalOverflow = VerticalWrapMode.Truncate;
        name.lineSpacing = .85f;
        name.resizeTextForBestFit = true;
        name.resizeTextMinSize = 16;
        name.resizeTextMaxSize = 37;
        name.raycastTarget = false;
        var rim = name.gameObject.AddComponent<Outline>();
        rim.effectColor = new Color(.01f, .01f, .03f, .85f);
        rim.effectDistance = new Vector2(1.4f, -1.4f);
        name.enabled = false;
    }

    void OnEnable() => canvas = null;

    void LateUpdate() {
        if (!canvas) {
            canvas = GetComponentInParent<Canvas>();
            if (!canvas) return;
            canvas = canvas.rootCanvas;
        }
        bool wanted = Always || canvas.renderMode != RenderMode.WorldSpace && transform.lossyScale.x < SmallerThan * canvas.transform.lossyScale.x;
        if (wanted != clear) {
            clear = wanted;
            title.enabled = !clear;
            name.enabled = clear;
            words[0].enabled = !clear;
            foreach (var part in numbers) part.transform.localScale = Vector3.one * (clear ? 1.34f : 1);
        }
        if (clear && name.text != title.text) name.text = title.text;
    }
}
