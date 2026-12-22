using UnityEngine;
using UnityEngine.UI;

// The arrow from an attacking champion to the pointer. It is drawn as one small mesh, so it costs almost nothing.
public class TargetArrow : MaskableGraphic {
    public enum Aim { Searching, CanHit, CanHelp, Blocked }

    [Tooltip("Position and font of what the attack would do, shown on the target and on the attacker.")]
    public Text targetLabel, attackerLabel;
    public Color searching = new Color(1, .82f, .45f), canHit = new Color(1, .2f, .1f), canHelp = new Color(.3f, 1, .5f), blocked = new Color(.55f, .55f, .6f);

    public Aim State { get; private set; }
    public bool Visible { get; private set; }
    // Where the target's label is, seen from the target.
    public Vector2 LabelOffset { get; set; }

    SignRow onTarget, onAttacker;
    Vector2 from, to, tip;
    float alpha, lockOn;
    Color tint;

    protected override void Awake() {
        base.Awake();
        raycastTarget = false;
        if (Application.isPlaying) Hide();
    }

    // Call this every frame while aiming. Positions are local to this object.
    public void Show(Vector2 start, Vector2 end, Aim aim) {
        if (!Visible) {
            // Grows out of the attacker.
            tip = start;
            lockOn = 0;
            tint = searching;
            enabled = true;
        }
        Visible = true;
        from = start;
        to = end;
        State = aim;
    }

    // Unity doesn't call Awake on this object when Play starts without reloading the scene, so the rows are made when
    // they are first needed.
    void NeedRows() {
        if (!onTarget) onTarget = SignRow.Create(targetLabel, 44);
        if (!onAttacker) onAttacker = SignRow.Create(attackerLabel, 44);
    }

    public void SetSigns(Sign[] target, Sign[] attacker) {
        NeedRows();
        onTarget.Show(targetLabel.color, target);
        onAttacker.Show(attackerLabel.color, attacker);
    }

    public void Hide() {
        if (!Visible && alpha <= 0) enabled = false;
        if (!Visible) return;
        Visible = false;
        SetSigns(Sign.None, Sign.None);
    }

    void Update() {
        float dt = Mathf.Min(Time.unscaledDeltaTime, .05f);
        alpha = Mathf.MoveTowards(alpha, Visible ? 1 : 0, dt * 9);
        if (!Visible && alpha <= 0) { enabled = false; return; }
        tip = Vector2.Lerp(tip, to, 1 - Mathf.Exp(-32 * dt));
        lockOn = Mathf.MoveTowards(lockOn, State == Aim.Searching ? 0 : 1, dt * 8);
        tint = Color.Lerp(tint, State == Aim.CanHit ? canHit : State == Aim.CanHelp ? canHelp : State == Aim.Blocked ? blocked : searching, 1 - Mathf.Exp(-18 * dt));
        NeedRows();
        onTarget.Rect.anchoredPosition = to + LabelOffset;
        onAttacker.Rect.anchoredPosition = from;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh) {
        vh.Clear();
        var line = tip - from;
        float length = line.magnitude;
        if (alpha <= 0 || length < 30) return;

        // Bends upward the further it reaches to a side.
        var control = (from + tip) / 2 + new Vector2(-line.y, line.x) * (.2f * Mathf.Clamp(line.x / 260, -1, 1));
        float head = Mathf.Min(length * .5f, Mathf.Lerp(34, 44, lockOn));
        float end = 1 - head * .75f / length;
        var forward = (tip - control).normalized;

        DrawBody(vh, control, end, length, 5, new Color(0, 0, 0, .55f), false);
        DrawHead(vh, tip + forward * 5, forward, head + 11, head * .62f + 7, new Color(0, 0, 0, .55f), new Color(0, 0, 0, .55f));
        DrawBody(vh, control, end, length, 0, tint, true);
        DrawHead(vh, tip, forward, head, head * .62f, tint, Color.Lerp(tint, Color.white, .65f));
        if (lockOn > 0) DrawReticle(vh);
    }

    // Three soft-edged strips along the curve, with light running toward the target.
    void DrawBody(VertexHelper vh, Vector2 control, float end, float length, float extra, Color color, bool flowing) {
        int steps = Mathf.Clamp((int)(length / 9), 6, 80), first = vh.currentVertCount;
        for (int i = 0; i <= steps; i++) {
            float t = end * i / steps;
            var point = Vector2.Lerp(Vector2.Lerp(from, control, t), Vector2.Lerp(control, tip, t), t);
            var tangent = Vector2.Lerp(control - from, tip - control, t).normalized;
            var side = new Vector2(-tangent.y, tangent.x);
            float width = Mathf.Lerp(3, 8, t) + extra;
            float wave = flowing ? Mathf.Pow(.5f + .5f * Mathf.Sin(t * length * .11f - Time.unscaledTime * 13), 2) : 0;
            var edge = color;
            edge.a *= Mathf.Clamp01(t * 5) * (flowing ? .65f + .35f * wave : 1);
            var middle = Color.Lerp(edge, new Color(1, 1, 1, edge.a), flowing ? .2f + .6f * wave : 0);
            Vert(vh, point - side * (width * 2), Clear(edge));
            Vert(vh, point - side * width, edge);
            Vert(vh, point, middle);
            Vert(vh, point + side * width, edge);
            Vert(vh, point + side * (width * 2), Clear(edge));
            if (i == 0) continue;
            for (int k = 0; k < 4; k++) {
                int a = first + (i - 1) * 5 + k;
                vh.AddTriangle(a, a + 1, a + 6);
                vh.AddTriangle(a, a + 6, a + 5);
            }
        }
    }

    void DrawHead(VertexHelper vh, Vector2 point, Vector2 forward, float length, float width, Color edge, Color middle) {
        var side = new Vector2(-forward.y, forward.x);
        int first = vh.currentVertCount;
        Vert(vh, point, middle);
        Vert(vh, point - forward * length - side * width, edge);
        Vert(vh, point - forward * (length * .72f), middle);
        Vert(vh, point - forward * length + side * width, edge);
        vh.AddTriangle(first, first + 1, first + 2);
        vh.AddTriangle(first, first + 2, first + 3);
    }

    // Four turning arcs that close in on the target.
    void DrawReticle(VertexHelper vh) {
        const int Arcs = 4, Steps = 8;
        float radius = Mathf.Lerp(90, 50, lockOn) + 2.5f * Mathf.Sin(Time.unscaledTime * 7), turn = Time.unscaledTime * 1.1f;
        var color = tint;
        color.a *= lockOn;
        for (int arc = 0; arc < Arcs; arc++) {
            int first = vh.currentVertCount;
            for (int i = 0; i <= Steps; i++) {
                float angle = turn + (arc + .62f * i / Steps) * Mathf.PI * 2 / Arcs;
                var out1 = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                Vert(vh, tip + out1 * (radius - 7), Clear(color));
                Vert(vh, tip + out1 * radius, color);
                Vert(vh, tip + out1 * (radius + 7), Clear(color));
                if (i == 0) continue;
                for (int k = 0; k < 2; k++) {
                    int a = first + (i - 1) * 3 + k;
                    vh.AddTriangle(a, a + 1, a + 4);
                    vh.AddTriangle(a, a + 4, a + 3);
                }
            }
        }
    }

    static Color Clear(Color color) { color.a = 0; return color; }

    void Vert(VertexHelper vh, Vector2 position, Color color) {
        color.a *= alpha;
        vh.AddVert(position, color, Vector4.zero);
    }
}
