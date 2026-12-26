using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Makes a card glide to wherever the game wants it and reports clicks, hovers and drags.
public class CardMotion : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler,
    IPointerDownHandler, IPointerUpHandler,
    IBeginDragHandler, IDragHandler, IEndDragHandler {
    public Image glow;
    public GameObject back;
    [Tooltip("Everything that is hidden while the back is showing.")]
    public GameObject front;
    public float speed = 11f;

    public event Action<CardMotion> Clicked, HoverStarted, HoverEnded, DragStarted, Inspected;
    // The left button went down on the card. Released also comes when the press turns into a drag.
    public event Action<CardMotion> Pressed, Released;
    public event Action<CardMotion, PointerEventData> Dropped;

    public Card Card { get; set; }
    public bool CanDrag { get; set; }
    // Set when a press was used for something else, so letting go is not a click.
    public bool SkipClick { get; set; }
    public bool Dragging { get; private set; }
    // Dragging an attacker aims an arrow, so the card itself stays in its slot.
    public bool DragAims { get; set; }
    public bool Carried => Dragging && !DragAims;
    // While held, the card stays where it is instead of gliding to its place.
    public bool Held { get; set; }
    // Defeated, but still in its slot until it has crumbled.
    public bool Fallen { get; set; }
    // Soft pulsing light around the card when nothing else is highlighting it.
    public Color Aura { get; set; }
    public RectTransform Rect => (RectTransform)transform;

    Vector2 position, targetPosition;
    float targetScale = 1, targetAngle, flip = 1, shake, angle, turnSpeed;
    bool faceUp = true;
    Color targetGlow = Color.clear;

    public void MoveTo(Vector2 destination, float scale, float angle = 0) {
        targetPosition = destination;
        targetScale = scale;
        targetAngle = angle;
    }

    // Places the card immediately, for cards that have just been created.
    public void Place(Vector2 destination, float scale, bool showFace, float facing = 0) {
        MoveTo(destination, scale, facing);
        angle = facing;
        turnSpeed = 0;
        Rect.localRotation = Quaternion.Euler(0, 0, facing);
        Rect.anchoredPosition = position = destination;
        faceUp = showFace;
        Turn(showFace);
        glow.color = Color.clear;
        Rect.localScale = new Vector3(scale, scale, 1);
    }

    // For cards outside of the match: it stays where it is put and doesn't react to anything.
    public void BecomePicture() {
        enabled = false;
        glow.color = Color.clear;
    }

    void Turn(bool showFace) {
        back.SetActive(!showFace);
        front.SetActive(showFace);
    }

    // Skips the rest of the way to where it is going.
    public void Arrive() => Place(targetPosition, targetScale, faceUp, targetAngle);

    public void SetFaceUp(bool value) => faceUp = value;
    public void SetGlow(Color color) => targetGlow = color;

    public void Shake() => shake = 1;

    // Pulls back, rushes at the target and calls hit on contact. The card glides home by itself afterwards.
    public IEnumerator Strike(Vector2 target, Action hit) {
        Held = true;
        var start = position;
        var direction = (target - start).normalized;
        float scale = Rect.localScale.y;
        for (float t = 0; t < 1; t += Time.deltaTime / .24f) {
            float ease = 1 - (1 - t) * (1 - t);
            position = start - direction * (45 * ease);
            Rect.localScale = Vector3.one * (scale * (1 + .18f * ease));
            yield return null;
        }
        var from = position;
        var contact = target - direction * 45;
        for (float t = 0; t < 1; t += Time.deltaTime / .13f) {
            position = Vector2.Lerp(from, contact, t * t);
            yield return null;
        }
        position = contact;
        hit();
        yield return new WaitForSeconds(.09f);
        Held = false;
    }

    void Update() {
        float dt = Mathf.Min(Time.unscaledDeltaTime, .05f);
        float t = 1 - Mathf.Exp(-(Carried ? speed * 2.5f : speed) * dt);
        // Lean into the direction of travel.
        float lean = 0;
        if (!Held) {
            lean = Mathf.Clamp((position.x - targetPosition.x) * .06f, -14, 14);
            position = Vector2.Lerp(position, targetPosition, t);
        }
        shake = Mathf.MoveTowards(shake, 0, dt * 2.5f);
        Rect.anchoredPosition = position + UnityEngine.Random.insideUnitCircle * (shake * shake * 16);
        // Turns start and stop gently, which matters most when a card turns all the way around.
        angle = Mathf.SmoothDamp(angle, targetAngle + lean, ref turnSpeed, .09f, Mathf.Infinity, Mathf.Max(dt, .0001f));
        Rect.localRotation = Quaternion.Euler(0, 0, angle);

        // Turn over: squash to nothing, swap the side, open again.
        bool showingFace = !back.activeSelf;
        flip = Mathf.MoveTowards(flip, showingFace == faceUp ? 1 : 0, dt * 7);
        if (flip <= 0) Turn(faceUp);

        float scale = Held ? Rect.localScale.y : Mathf.Lerp(Rect.localScale.y, targetScale, t);
        Rect.localScale = new Vector3(scale * Mathf.Max(flip, .02f), scale, 1);
        var light = targetGlow;
        if (light.a <= 0) {
            light = Aura;
            light.a *= .6f + .25f * Mathf.Sin(Time.unscaledTime * 2.2f);
        }
        glow.color = Color.Lerp(glow.color, light, t);
    }

    public void OnPointerEnter(PointerEventData e) => HoverStarted?.Invoke(this);
    public void OnPointerExit(PointerEventData e) => HoverEnded?.Invoke(this);

    public void OnPointerDown(PointerEventData e) {
        if (e.button != PointerEventData.InputButton.Left) return;
        SkipClick = false;
        Pressed?.Invoke(this);
    }

    public void OnPointerUp(PointerEventData e) {
        if (e.button == PointerEventData.InputButton.Left) Released?.Invoke(this);
    }

    public void OnPointerClick(PointerEventData e) {
        if (e.dragging) return;
        if (e.button == PointerEventData.InputButton.Left && SkipClick) { SkipClick = false; return; }
        if (e.button == PointerEventData.InputButton.Left) Clicked?.Invoke(this);
        else Inspected?.Invoke(this);
    }

    public void OnBeginDrag(PointerEventData e) {
        Released?.Invoke(this);
        if (!CanDrag) return;
        Dragging = true;
        DragStarted?.Invoke(this);
        OnDrag(e);
    }

    public void OnDrag(PointerEventData e) {
        if (!Carried) return;
        RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)Rect.parent, e.position, e.pressEventCamera, out var point);
        // On a phone the card stays visible above the finger.
        MoveTo(Phone.On ? point + new Vector2(0, 80) : point, .8f);
    }

    public void OnEndDrag(PointerEventData e) {
        if (!Dragging) return;
        Dragging = false;
        Dropped?.Invoke(this, e);
    }

    public void CancelDrag() => Dragging = false;
}
