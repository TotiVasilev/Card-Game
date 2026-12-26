using UnityEngine;
using UnityEngine.UI;

// A small circle at the pointer that fills while a card is held down.
public class HoldRing : MaskableGraphic {
    public float radius = 24, width = 6;

    float progress;

    // Makes a circle for scenes that don't have one, drawn above everything else in the parent.
    public static HoldRing Create(Transform parent) {
        var ring = new GameObject("Hold ring", typeof(RectTransform), typeof(CanvasRenderer)).AddComponent<HoldRing>();
        ring.transform.SetParent(parent, false);
        ring.color = new Color(1, .8f, .4f);
        return ring;
    }

    // Large enough to be seen around a finger.
    public void FitFinger() {
        if (!Phone.On) return;
        radius = 66;
        width = 10;
    }

    protected override void Awake() {
        base.Awake();
        raycastTarget = false;
    }

    // From 0 to 1. Nothing is drawn at 0.
    public float Progress {
        get => progress;
        set {
            value = Mathf.Clamp01(value);
            if (Mathf.Approximately(value, progress)) return;
            progress = value;
            SetVerticesDirty();
        }
    }

    protected override void OnPopulateMesh(VertexHelper vh) {
        vh.Clear();
        if (progress <= 0) return;
        Arc(vh, 1, width + 5, new Color(0, 0, 0, .6f));
        Arc(vh, progress, width, color);
    }

    // Starts at the top and runs clockwise.
    void Arc(VertexHelper vh, float share, float thickness, Color tint) {
        int steps = Mathf.Max(2, Mathf.CeilToInt(48 * share)), first = vh.currentVertCount;
        for (int i = 0; i <= steps; i++) {
            float angle = Mathf.PI / 2 - Mathf.PI * 2 * share * i / steps;
            var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            vh.AddVert(direction * (radius - thickness / 2), tint, Vector4.zero);
            vh.AddVert(direction * (radius + thickness / 2), tint, Vector4.zero);
            if (i == 0) continue;
            int a = first + (i - 1) * 2;
            vh.AddTriangle(a, a + 1, a + 3);
            vh.AddTriangle(a, a + 3, a + 2);
        }
    }
}
