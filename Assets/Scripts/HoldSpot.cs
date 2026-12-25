using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Makes a small card answer to the pointer: a thin outline while the pointer rests on it, a click, and a look at the
// details for holding the button down.
public class HoldSpot : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler {
    public Action Clicked;
    // Instead of the outline, for things that show the pointer in their own way.
    public Action<bool> Pointed;

    CardData card;
    CardPreview preview;
    Image outline;
    float lit;
    bool over;

    // Size is that of the card. Without one there is no outline.
    public static HoldSpot Create(GameObject on, CardData card, CardPreview preview, Vector2 size = default) {
        var spot = on.AddComponent<HoldSpot>();
        spot.card = card;
        spot.preview = preview;
        if (size == default) return spot;
        spot.outline = ScreenLook.Add((RectTransform)on.transform, "Outline", ScreenLook.Get.thinFrame, Vector2.zero, size + Vector2.one * 8);
        spot.outline.type = Image.Type.Sliced;
        spot.outline.color = Color.clear;
        return spot;
    }

    public void OnPointerEnter(PointerEventData e) => Point(true);
    public void OnPointerExit(PointerEventData e) { Point(false); preview.Release(card); }
    public void OnPointerUp(PointerEventData e) => preview.Release(card);

    public void OnPointerDown(PointerEventData e) {
        if (e.button == PointerEventData.InputButton.Left) preview.Press(card);
        // The right button is a shortcut.
        else if (e.button == PointerEventData.InputButton.Right) preview.Show(card);
    }

    public void OnPointerClick(PointerEventData e) {
        if (e.button == PointerEventData.InputButton.Left && !preview.IsOpen) Clicked?.Invoke();
    }

    void Point(bool on) {
        over = on;
        Pointed?.Invoke(on);
    }

    void OnDisable() {
        over = false;
        lit = 0;
        if (outline) outline.color = Color.clear;
    }

    void Update() {
        if (!outline) return;
        lit = Mathf.MoveTowards(lit, over && !preview.IsOpen ? 1 : 0, Time.unscaledDeltaTime * 8);
        outline.color = new Color(1, .84f, .5f, lit * .95f);
        outline.transform.SetAsLastSibling();
    }
}
