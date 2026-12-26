using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// A button of the menu. Under the pointer it grows a little, brightens and shows a gem at its left end.
public class MenuButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler {
    public Button Button { get; private set; }
    public Text Label { get; private set; }
    // Small words below the label, or at the right end of a wide button.
    public Text Note { get; private set; }

    static readonly Color Resting = new Color(.8f, .8f, .84f);
    Image face, gem;
    bool hovered, wasUsable = true;
    float lit;

    // Stays bright, for the one that is chosen in a row of buttons.
    public bool Chosen { get; set; }

    public RectTransform Rect => (RectTransform)transform;

    // Without a click the button can't be used yet and is dimmed.
    public static MenuButton Create(Transform parent, string words, Vector2 size, int fontSize, Action click, string note = null) {
        var look = ScreenLook.Get;
        var image = ScreenLook.Add((RectTransform)parent, words, look.button, Vector2.zero, size);
        image.type = Image.Type.Sliced;
        image.raycastTarget = true;
        var button = image.gameObject.AddComponent<MenuButton>();
        button.face = image;
        button.Button = image.gameObject.AddComponent<Button>();
        button.Button.transition = Selectable.Transition.None;
        button.Label = look.Write(image.transform, words, fontSize, new Vector2(0, note == null ? 1 : 9), size, TextAnchor.MiddleCenter, ScreenLook.Cream);
        if (note != null) button.Note = look.Write(image.transform, note, 14, new Vector2(0, -size.y * .24f), size, TextAnchor.MiddleCenter, new Color(.78f, .74f, .68f));
        Phone.Fit(button.Label, 13);
        if (Phone.On) button.Label.rectTransform.sizeDelta = new Vector2(size.x - (size.x < 130 ? 16 : 34), note != null ? 40 : words.Length > 0 && !words.Contains(" ") ? Mathf.Min(size.y - 6, button.Label.fontSize * 1.4f) : size.y - 6);
        button.gem = ScreenLook.Add(image.rectTransform, "Gem", look.gem, new Vector2(-size.x / 2 + 2, 0), Vector2.one * 24);
        if (click != null) {
            image.gameObject.AddComponent<ButtonSound>();
            button.Button.onClick.AddListener(() => click());
        }
        else {
            button.Button.interactable = false;
            image.gameObject.AddComponent<CanvasGroup>().alpha = .55f;
        }
        button.Paint();
        return button;
    }

    public void OnPointerEnter(PointerEventData e) => hovered = true;
    public void OnPointerExit(PointerEventData e) => hovered = false;
    void OnDisable() { hovered = false; lit = 0; Paint(); }

    void Update() {
        float target = Chosen || hovered && Button.interactable ? 1 : 0;
        bool usable = Button.interactable;
        if (lit == target && usable == wasUsable) return;
        lit = Mathf.MoveTowards(lit, target, Time.unscaledDeltaTime * 7);
        Paint();
    }

    void Paint() {
        float ease = lit * lit * (3 - 2 * lit);
        wasUsable = Button.interactable;
        transform.localScale = Vector3.one * (1 + (Chosen ? 0 : .045f * ease));
        // One that can't be used right now is dark.
        float usable = Button.interactable || Chosen ? 1 : .5f;
        face.color = Color.Lerp(Resting, Color.white, ease) * new Color(usable, usable, usable, 1);
        Label.color = Color.Lerp(ScreenLook.Cream, Color.white, ease) * new Color(usable, usable, usable, 1);
        var gold = ScreenLook.Gold;
        gold.a = ease;
        gem.color = gold;
    }
}
