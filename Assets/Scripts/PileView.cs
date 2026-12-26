using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Darkens the table and shows every card in a pile, the newest first. The card under the pointer is shown large.
// Any click closes it. On a phone a tap shows a card large, and one beside the cards closes it.
public class PileView : MonoBehaviour {
    // Size of a card with some space around it, and the space for all of them.
    static readonly Vector2 Cell = new Vector2(208, 334), Room = new Vector2(1180, 640);
    const float LargestScale = .72f;
    static float HoverScale => Phone.On ? 1.7f : 1.12f;

    readonly List<RectTransform> cards = new List<RectTransform>();
    readonly List<CardLights> lights = new List<CardLights>();
    readonly List<Vector2> places = new List<Vector2>();
    Text title;
    RectTransform row;
    Canvas canvas;
    float scale;
    int hovered;
    bool touched;

    public bool IsOpen => gameObject.activeSelf;

    public static PileView Create(Transform parent, Font font) {
        var view = new GameObject("Pile view", typeof(RectTransform)).AddComponent<PileView>();
        CardChoice.Fill(view.transform, parent);
        view.canvas = parent.GetComponentInParent<Canvas>().rootCanvas;
        view.gameObject.AddComponent<Image>().color = new Color(.01f, .015f, .04f, .86f);
        var close = view.gameObject.AddComponent<Button>();
        close.transition = Selectable.Transition.None;
        close.onClick.AddListener(() => { if (!Phone.On || view.Under() < 0) view.Close(); });

        view.title = new GameObject("Title", typeof(RectTransform)).AddComponent<Text>();
        CardChoice.Fill(view.title.transform, view.transform);
        view.title.rectTransform.offsetMin = new Vector2(0, 710);
        view.title.font = font;
        view.title.fontSize = 32;
        view.title.alignment = TextAnchor.MiddleCenter;
        view.title.color = new Color(1, .91f, .73f);
        view.title.raycastTarget = false;

        view.row = (RectTransform)new GameObject("Cards", typeof(RectTransform)).transform;
        view.row.SetParent(view.transform, false);
        view.row.anchoredPosition = new Vector2(0, -28);
        view.row.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
        view.gameObject.SetActive(false);
        return view;
    }

    // MakeFace creates the picture of a card under the given parent.
    public void Open(string name, IReadOnlyList<Card> pile, Func<Card, Transform, GameObject> makeFace) {
        Clear();
        SoundPlayer.Play(Sound.Page);
        title.text = name + (pile.Count == 0 ? " is empty" : "  (" + pile.Count + ")");
        // Cards only set themselves up when they are created under something visible.
        gameObject.SetActive(true);
        transform.SetAsLastSibling();
        if (pile.Count == 0) return;

        // As many columns as it takes to show the cards as large as possible.
        int columns = 1;
        scale = 0;
        for (int c = 1; c <= pile.Count; c++) {
            int lines = (pile.Count + c - 1) / c;
            float fits = Mathf.Min(LargestScale, Room.x / (c * Cell.x), Room.y / (lines * Cell.y));
            if (fits <= scale + .001f) continue;
            scale = fits;
            columns = c;
        }
        int rows = (pile.Count + columns - 1) / columns;
        for (int i = 0; i < pile.Count; i++) {
            var face = makeFace(pile[pile.Count - 1 - i], row);
            face.GetComponent<CardMotion>().BecomePicture();
            int line = i / columns;
            int inLine = line == rows - 1 ? pile.Count - line * columns : columns;
            var place = new Vector2((i % columns - (inLine - 1) / 2f) * Cell.x, ((rows - 1) / 2f - line) * Cell.y) * scale;
            var rect = (RectTransform)face.transform;
            rect.anchoredPosition = place;
            rect.localScale = Vector3.one * scale;
            cards.Add(rect);
            lights.Add(face.GetComponent<CardLights>());
            places.Add(place);
        }
    }

    public void Close() {
        if (IsOpen) SoundPlayer.Play(Sound.Close);
        Clear();
        gameObject.SetActive(false);
    }

    // The card at the pointer, or where the finger was last. -1 when there is none.
    int Under() {
        if (Pointer.current == null) return -1;
        var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(row, Pointer.current.position.ReadValue(), camera, out var point);
        return places.FindIndex(p => Mathf.Abs(point.x - p.x) < Cell.x * scale / 2 && Mathf.Abs(point.y - p.y) < Cell.y * scale / 2);
    }

    void Update() {
        // The tap that opened the pile doesn't choose a card in it.
        int over = Phone.On && !touched ? -1 : Under();
        if (Phone.On && Pointer.current != null && Pointer.current.press.wasPressedThisFrame) touched = true;
        if (over != hovered && over >= 0) cards[over].SetAsLastSibling();
        hovered = over;

        // A large card stays completely on the screen.
        var edge = ((RectTransform)transform).rect.size / 2 - Cell * (HoverScale / 2);
        float t = 1 - Mathf.Exp(-16 * Mathf.Min(Time.unscaledDeltaTime, .05f));
        for (int i = 0; i < cards.Count; i++) {
            var place = places[i];
            if (lights[i]) lights[i].Hovered = i == over;
            if (i == over) place = new Vector2(Mathf.Clamp(place.x, -edge.x, edge.x),
                Mathf.Clamp(place.y + row.anchoredPosition.y, -edge.y, edge.y) - row.anchoredPosition.y);
            cards[i].anchoredPosition = Vector2.Lerp(cards[i].anchoredPosition, place, t);
            cards[i].localScale = Vector3.one * Mathf.Lerp(cards[i].localScale.x, i == over ? HoverScale : scale, t);
        }
    }

    void Clear() {
        foreach (var card in cards) Destroy(card.gameObject);
        cards.Clear();
        lights.Clear();
        places.Clear();
        hovered = -1;
        touched = false;
    }
}
