using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// A strip of signs along a rounded rectangle, for the borders of support and field cards.
[RequireComponent(typeof(CanvasRenderer))]
public class CardBand : MaskableGraphic {
    public Texture2D signs;
    [Tooltip("Radius of the corners, measured in the middle of the strip.")]
    public float topRadius = 21, bottomRadius = 21;
    public float width = 13;
    [Tooltip("How often the picture is repeated on the way around.")]
    public int repeats = 2;

    public override Texture mainTexture => signs ? signs : base.mainTexture;

    protected override void OnPopulateMesh(VertexHelper mesh) {
        mesh.Clear();
        var points = Outline(rectTransform.rect);
        float length = 0;
        for (int i = 1; i < points.Count; i++) length += Vector2.Distance(points[i - 1], points[i]);
        float walked = 0;
        for (int i = 0; i < points.Count; i++) {
            if (i > 0) walked += Vector2.Distance(points[i - 1], points[i]);
            // The first and the last point are the same.
            var before = points[i == 0 ? points.Count - 2 : i - 1];
            var after = points[i == points.Count - 1 ? 1 : i + 1];
            var direction = (after - before).normalized;
            var outward = new Vector2(-direction.y, direction.x) * (width / 2);
            float u = walked / length * repeats;
            mesh.AddVert(points[i] - outward, color, new Vector2(u, 0));
            mesh.AddVert(points[i] + outward, color, new Vector2(u, 1));
            if (i == 0) continue;
            int v = i * 2;
            mesh.AddTriangle(v - 2, v - 1, v + 1);
            mesh.AddTriangle(v - 2, v + 1, v);
        }
    }

    // Clockwise from the top left corner.
    List<Vector2> Outline(Rect r) {
        const int Steps = 14;
        var points = new List<Vector2>();
        void Corner(Vector2 center, float radius, float from) {
            for (int i = 0; i <= Steps; i++) {
                float a = (from - 90f * i / Steps) * Mathf.Deg2Rad;
                points.Add(center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius);
            }
        }
        Corner(new Vector2(r.xMin + topRadius, r.yMax - topRadius), topRadius, 180);
        Corner(new Vector2(r.xMax - topRadius, r.yMax - topRadius), topRadius, 90);
        Corner(new Vector2(r.xMax - bottomRadius, r.yMin + bottomRadius), bottomRadius, 0);
        Corner(new Vector2(r.xMin + bottomRadius, r.yMin + bottomRadius), bottomRadius, -90);
        points.Add(points[0]);
        return points;
    }
}
