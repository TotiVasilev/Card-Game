using UnityEngine;
using UnityEngine.UI;

// The time left in a turn: a bar under the two turn buttons that shrinks toward the seconds in its middle.
public class TurnClock : MonoBehaviour {
    public const float Hurry = 10;
    const float Width = 236;
    static readonly Color Mine = new Color(1, .74f, .3f), Theirs = new Color(.5f, .68f, .95f), Late = new Color(1, .28f, .18f);

    Image bar;
    Text number;
    CanvasGroup group;
    int shownSeconds = -1;
    float beat;

    public static TurnClock Create(RectTransform left, RectTransform right) {
        var look = ScreenLook.Get;
        var root = new GameObject("Turn clock", typeof(RectTransform)).GetComponent<RectTransform>();
        root.SetParent(right.parent, false);
        root.SetSiblingIndex(right.GetSiblingIndex() + 1);
        root.sizeDelta = new Vector2(Width, 24);
        root.position = (left.TransformPoint(left.rect.center) + right.TransformPoint(right.rect.center)) / 2;
        root.anchoredPosition += new Vector2(0, -right.rect.height / 2 - 15);

        var clock = root.gameObject.AddComponent<TurnClock>();
        clock.group = root.gameObject.AddComponent<CanvasGroup>();
        clock.group.blocksRaycasts = false;
        ScreenLook.Add(root, "Groove", null, Vector2.zero, new Vector2(Width, 6)).color = new Color(.02f, .025f, .05f, .8f);
        clock.bar = ScreenLook.Add(root, "Bar", null, Vector2.zero, new Vector2(Width - 2, 4));
        var plate = ScreenLook.Add(root, "Plate", look.button, Vector2.zero, new Vector2(62, 27));
        plate.type = Image.Type.Sliced;
        plate.pixelsPerUnitMultiplier = 2.2f;
        clock.number = look.Write(root, "", 20, new Vector2(0, 1), new Vector2(60, 26), TextAnchor.MiddleCenter, ScreenLook.Cream);
        clock.Hide();
        return clock;
    }

    public void Hide() {
        group.alpha = 0;
        shownSeconds = -1;
    }

    // Paused while cards are doing something, because that time isn't taken from the player.
    public void Show(float seconds, float outOf, bool mine, bool paused) {
        bool late = seconds <= Hurry;
        int whole = Mathf.CeilToInt(seconds);
        if (whole != shownSeconds) {
            shownSeconds = whole;
            number.text = whole.ToString();
            if (late) beat = 1;
        }
        beat = Mathf.MoveTowards(beat, 0, Time.unscaledDeltaTime * 2.5f);
        number.transform.localScale = Vector3.one * (1 + .35f * beat * beat);
        var color = late ? Late : mine ? Mine : Theirs;
        bar.color = color;
        bar.rectTransform.sizeDelta = new Vector2((Width - 2) * Mathf.Clamp01(seconds / outOf), 4);
        number.color = late ? Color.Lerp(Late, Color.white, .35f) : ScreenLook.Cream;
        group.alpha = Mathf.MoveTowards(group.alpha, paused ? .55f : 1, Time.unscaledDeltaTime * 4);
    }
}
