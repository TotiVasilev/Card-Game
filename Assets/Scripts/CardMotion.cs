using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Makes a card glide to wherever the game wants it and reports clicks, hovers and drags.
public class CardMotion : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler,
    IBeginDragHandler, IDragHandler, IEndDragHandler {
    public Image glow;
    public GameObject back;
    public float speed = 11f;

    public event Action<CardMotion> Clicked, HoverStarted, HoverEnded, DragStarted;
    public event Action<CardMotion, PointerEventData> Dropped;

    public Card Card { get; set; }
    public bool CanDrag { get; set; }
    public bool Dragging { get; private set; }
    public RectTransform Rect => (RectTransform)transform;

    Vector2 targetPosition;
    float targetScale = 1, targetAngle, flip = 1;
    bool faceUp = true;
    Color targetGlow = Color.clear;

    public void MoveTo(Vector2 position, float scale, float angle = 0) {
        targetPosition = position;
        targetScale = scale;
        targetAngle = angle;
    }

    // Places the card immediately, for cards that have just been created.
    public void Place(Vector2 position, float scale, bool showFace) {
        MoveTo(position, scale);
        Rect.anchoredPosition = position;
        faceUp = showFace;
        back.SetActive(!showFace);
        glow.color = Color.clear;
        Rect.localScale = new Vector3(scale, scale, 1);
    }

    public void SetFaceUp(bool value) => faceUp = value;
    public void SetGlow(Color color) => targetGlow = color;

    void Update() {
        float dt = Mathf.Min(Time.unscaledDeltaTime, .05f);
        float t = 1 - Mathf.Exp(-(Dragging ? speed * 2.5f : speed) * dt);
        var before = Rect.anchoredPosition;
        Rect.anchoredPosition = Vector2.Lerp(before, targetPosition, t);

        // Lean into the direction of travel.
        float lean = Mathf.Clamp((before.x - targetPosition.x) * .06f, -14, 14);
        Rect.localRotation = Quaternion.Slerp(Rect.localRotation, Quaternion.Euler(0, 0, targetAngle + lean), t);

        // Turn over: squash to nothing, swap the side, open again.
        bool showingFace = !back.activeSelf;
        flip = Mathf.MoveTowards(flip, showingFace == faceUp ? 1 : 0, dt * 7);
        if (flip <= 0) back.SetActive(!faceUp);

        float scale = Mathf.Lerp(Rect.localScale.y, targetScale, t);
        Rect.localScale = new Vector3(scale * Mathf.Max(flip, .02f), scale, 1);
        glow.color = Color.Lerp(glow.color, targetGlow, t);
    }

    public void OnPointerEnter(PointerEventData e) => HoverStarted?.Invoke(this);
    public void OnPointerExit(PointerEventData e) => HoverEnded?.Invoke(this);

    public void OnPointerClick(PointerEventData e) {
        if (!e.dragging) Clicked?.Invoke(this);
    }

    public void OnBeginDrag(PointerEventData e) {
        if (!CanDrag) return;
        Dragging = true;
        DragStarted?.Invoke(this);
        OnDrag(e);
    }

    public void OnDrag(PointerEventData e) {
        if (!Dragging) return;
        RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)Rect.parent, e.position, e.pressEventCamera, out var point);
        MoveTo(point, .8f);
    }

    public void OnEndDrag(PointerEventData e) {
        if (!Dragging) return;
        Dragging = false;
        Dropped?.Invoke(this, e);
    }

    public void CancelDrag() => Dragging = false;
}
