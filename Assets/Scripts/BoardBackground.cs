using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Living table: layers shift with the pointer, embers drift and scatter, clicks and plays send out a ripple.
public class BoardBackground : MonoBehaviour, IPointerClickHandler {
    public RectTransform backdrop, tableRing;
    public Image pointerGlow, ripple, emberTemplate;
    public int emberCount = 45;
    public float backdropShift = 14, ringShift = 28, ringSpin = 1.5f;

    public event Action Clicked;

    struct Ember { public Image image; public Vector2 position, velocity; public float phase, size; }

    static readonly Vector2 Area = new Vector2(1600, 960);
    Ember[] embers;
    Vector2 pointer;
    float rippleAge = 1, shake;
    Color rippleColor;
    Canvas canvas;
    public Canvas Canvas => canvas;

    void Awake() {
        canvas = GetComponentInParent<Canvas>().rootCanvas;
        ripple.color = Color.clear;
        emberTemplate.gameObject.SetActive(false);
        embers = new Ember[emberCount];
        for (int i = 0; i < emberCount; i++) {
            var image = Instantiate(emberTemplate, emberTemplate.transform.parent);
            image.gameObject.SetActive(true);
            float size = UnityEngine.Random.Range(5f, 16f);
            image.rectTransform.sizeDelta = Vector2.one * size;
            embers[i] = new Ember {
                image = image, size = size, phase = UnityEngine.Random.value * 10,
                position = new Vector2((UnityEngine.Random.value - .5f) * Area.x, (UnityEngine.Random.value - .5f) * Area.y)
            };
        }
    }

    public void OnPointerClick(PointerEventData e) {
        if (e.dragging) return;
        Pulse(ToLocal(e.position), new Color(1, .8f, .45f, .7f));
        Clicked?.Invoke();
    }

    public void PulseAt(Transform target, Color color) => Pulse(transform.InverseTransformPoint(target.position), color);

    // Rattles the table. 1 is a heavy hit.
    public void Shake(float strength) { if (GameOptions.ScreenShake) shake = Mathf.Max(shake, strength); }

    void Pulse(Vector2 position, Color color) {
        ripple.rectTransform.anchoredPosition = position;
        rippleColor = color;
        rippleAge = 0;
        for (int i = 0; i < embers.Length; i++) {
            var away = embers[i].position - position;
            embers[i].velocity += away.normalized * (420 * Mathf.Clamp01(1 - away.magnitude / 380));
        }
    }

    Vector2 ToLocal(Vector2 screen) {
        var cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, screen, cam, out var point);
        return point;
    }

    void Update() {
        float dt = Mathf.Min(Time.unscaledDeltaTime, .05f);
        if (Pointer.current != null) pointer = Vector2.Lerp(pointer, ToLocal(Pointer.current.position.ReadValue()), 1 - Mathf.Exp(-8 * dt));

        var look = new Vector2(Mathf.Clamp(pointer.x / 700, -1, 1), Mathf.Clamp(pointer.y / 400, -1, 1));
        shake = Mathf.MoveTowards(shake, 0, dt * 2.5f);
        var rattle = UnityEngine.Random.insideUnitCircle * (shake * shake * 22);
        backdrop.anchoredPosition = -look * backdropShift + rattle;
        tableRing.anchoredPosition = -look * ringShift + rattle;
        tableRing.Rotate(0, 0, ringSpin * dt);
        pointerGlow.rectTransform.anchoredPosition = pointer;

        rippleAge = Mathf.Min(1, rippleAge + dt * 1.6f);
        ripple.rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(60, 620, 1 - (1 - rippleAge) * (1 - rippleAge));
        var color = rippleColor;
        color.a *= 1 - rippleAge;
        ripple.color = color;

        for (int i = 0; i < embers.Length; i++) MoveEmber(ref embers[i], dt);
    }

    void MoveEmber(ref Ember ember, float dt) {
        var away = ember.position - pointer;
        if (away.magnitude < 130) ember.velocity += away.normalized * ((130 - away.magnitude) * 4 * dt);
        ember.velocity *= Mathf.Exp(-1.8f * dt);
        var drift = new Vector2(Mathf.Sin(Time.unscaledTime * .6f + ember.phase) * 12, 10 + ember.size);
        ember.position += (ember.velocity + drift) * dt;

        var half = Area / 2;
        if (ember.position.y > half.y) ember.position.y = -half.y;
        if (ember.position.x > half.x) ember.position.x = -half.x;
        else if (ember.position.x < -half.x) ember.position.x = half.x;

        ember.image.rectTransform.anchoredPosition = ember.position;
        ember.image.color = new Color(1, .65f, .28f, .25f + .3f * Mathf.Sin(Time.unscaledTime * 1.7f + ember.phase * 3) * .8f);
    }
}
