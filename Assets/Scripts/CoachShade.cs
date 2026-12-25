using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

// Darkens the screen with rectangular holes in it, each with a golden edge.
[RequireComponent(typeof(CanvasRenderer))]
public class CoachShade : MaskableGraphic {
    public readonly List<Rect> Holes = new List<Rect>();
    public float Pulse { get; set; }

    protected override void OnPopulateMesh(VertexHelper vh) {
        vh.Clear();
        var all = rectTransform.rect;
        // The screen is cut along the edges of all holes, and every piece outside of them is dark.
        List<float> Cuts(float from, float to, IEnumerable<float> edges) =>
            edges.Where(e => e > from && e < to).Append(from).Append(to).Distinct().OrderBy(e => e).ToList();
        var xs = Cuts(all.xMin, all.xMax, Holes.SelectMany(h => new[] { h.xMin, h.xMax }));
        var ys = Cuts(all.yMin, all.yMax, Holes.SelectMany(h => new[] { h.yMin, h.yMax }));
        for (int x = 1; x < xs.Count; x++)
            for (int y = 1; y < ys.Count; y++) {
                var piece = Rect.MinMaxRect(xs[x - 1], ys[y - 1], xs[x], ys[y]);
                if (!Holes.Exists(h => h.Contains(piece.center))) Add(vh, piece, color);
            }
        var gold = new Color(1, .78f, .36f, (.55f + .45f * Pulse) * color.a / .66f);
        const float Thick = 2.5f;
        foreach (var hole in Holes) {
            Add(vh, Rect.MinMaxRect(hole.xMin, hole.yMax - Thick, hole.xMax, hole.yMax), gold);
            Add(vh, Rect.MinMaxRect(hole.xMin, hole.yMin, hole.xMax, hole.yMin + Thick), gold);
            Add(vh, Rect.MinMaxRect(hole.xMin, hole.yMin, hole.xMin + Thick, hole.yMax), gold);
            Add(vh, Rect.MinMaxRect(hole.xMax - Thick, hole.yMin, hole.xMax, hole.yMax), gold);
        }
    }

    static void Add(VertexHelper vh, Rect rect, Color32 tint) {
        int first = vh.currentVertCount;
        vh.AddVert(new Vector3(rect.xMin, rect.yMin), tint, Vector4.zero);
        vh.AddVert(new Vector3(rect.xMin, rect.yMax), tint, Vector4.zero);
        vh.AddVert(new Vector3(rect.xMax, rect.yMax), tint, Vector4.zero);
        vh.AddVert(new Vector3(rect.xMax, rect.yMin), tint, Vector4.zero);
        vh.AddTriangle(first, first + 1, first + 2);
        vh.AddTriangle(first, first + 2, first + 3);
    }

    // The holes only show what they are about. Everything still goes to the panel first.
    public override bool Raycast(Vector2 point, Camera eventCamera) => raycastTarget;
}
