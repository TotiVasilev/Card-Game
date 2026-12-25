using UnityEngine;
using UnityEngine.UI;

// A soft shadow behind words that lie on a painting. It has no edge: the painting only gets a little darker toward
// the middle and the lower end of it.
[RequireComponent(typeof(CanvasRenderer))]
public class TextShade : MaskableGraphic {
    [Tooltip("How dark it is at the height of the first line, and at its lower end.")]
    public float upper = .5f, lower = .72f;
    [Tooltip("Share of the height in which it fades in.")]
    public float fade = .3f;

    protected override void OnPopulateMesh(VertexHelper mesh) {
        mesh.Clear();
        var r = rectTransform.rect;
        const int Rows = 12, Columns = 8;
        for (int y = 0; y <= Rows; y++)
            for (int x = 0; x <= Columns; x++) {
                float down = (float)y / Rows, side = Mathf.Abs((float)x / Columns - .5f) * 2;
                float strength = down < fade ? upper * Mathf.SmoothStep(0, 1, down / fade) : Mathf.Lerp(upper, lower, (down - fade) / (1 - fade));
                // A bit lighter at the sides, where no words are.
                strength *= Mathf.Lerp(1, .7f, side * side * side);
                mesh.AddVert(new Vector3(Mathf.Lerp(r.xMin, r.xMax, (float)x / Columns), Mathf.Lerp(r.yMax, r.yMin, down)),
                    new Color(color.r, color.g, color.b, color.a * strength), Vector2.one * .5f);
                if (x == 0 || y == 0) continue;
                int v = y * (Columns + 1) + x, above = v - Columns - 1;
                mesh.AddTriangle(above - 1, above, v);
                mesh.AddTriangle(above - 1, v, v - 1);
            }
    }
}
