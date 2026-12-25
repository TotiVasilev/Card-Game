using System.Collections.Generic;
using UnityEngine;

// The solid shapes of the summoning gate, made by calculation.
public static class SummonShapes {
    static readonly Dictionary<string, Mesh> made = new Dictionary<string, Mesh>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Forget() => made.Clear();

    class Maker {
        readonly List<Vector3> points = new List<Vector3>(), normals = new List<Vector3>();
        readonly List<Vector2> uvs = new List<Vector2>();
        readonly List<Color> colors = new List<Color>();
        readonly List<int> triangles = new List<int>();

        // Face tells the shader of the metal which side it is. Shapes made of light have none and stay white.
        public int Add(Vector3 point, Vector3 normal, Vector2 uv, float face = -1) {
            points.Add(point);
            normals.Add(normal);
            uvs.Add(uv);
            colors.Add(face < 0 ? Color.white : new Color(face, 0, 0, 1));
            return points.Count - 1;
        }

        public void Triangle(int a, int b, int c) { triangles.Add(a); triangles.Add(b); triangles.Add(c); }

        public Mesh Finish(string name) {
            var mesh = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(points);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true);
            return mesh;
        }
    }

    static Mesh Once(string name, System.Action<Maker> make) {
        if (made.TryGetValue(name, out var mesh) && mesh) return mesh;
        var maker = new Maker();
        make(maker);
        return made[name] = maker.Finish(name);
    }

    // A flat ring around the z axis with slanted edges. The broad faces have the runes, repeated this many times.
    public static Mesh Ring(float inner, float outer, float depth, float repeat) => Once($"Ring {inner} {outer} {depth} {repeat}", maker => {
        const int Steps = 192;
        float slant = Mathf.Min(depth, outer - inner) * .28f, half = depth / 2;
        // The outline of a cut through the ring, counterclockwise. The first side is the front.
        var cut = new[] {
            new Vector2(inner + slant, -half), new Vector2(outer - slant, -half), new Vector2(outer, -half + slant), new Vector2(outer, half - slant),
            new Vector2(outer - slant, half), new Vector2(inner + slant, half), new Vector2(inner, half - slant), new Vector2(inner, -half + slant)
        };
        for (int side = 0; side < cut.Length; side++) {
            var a = cut[side];
            var b = cut[(side + 1) % cut.Length];
            var along = (b - a).normalized;
            var flat = new Vector2(along.y, -along.x);
            bool broad = side == 0 || side == 4;
            int first = -1;
            for (int i = 0; i <= Steps; i++) {
                float angle = i * Mathf.PI * 2 / Steps;
                var outward = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle));
                var normal = outward * flat.x + Vector3.forward * flat.y;
                float u = (side == 4 ? 1 - (float)i / Steps : (float)i / Steps) * repeat;
                int p = maker.Add(outward * a.x + Vector3.forward * a.y, normal, new Vector2(u, side == 4 ? 1 : 0), broad ? 1 : 0);
                int q = maker.Add(outward * b.x + Vector3.forward * b.y, normal, new Vector2(u, side == 4 ? 0 : 1), broad ? 1 : 0);
                if (i > 0) {
                    maker.Triangle(first, q, first + 1);
                    maker.Triangle(first, p, q);
                }
                first = p;
            }
        }
    });

    // A long cut crystal. Every facet is flat, and its corners are numbered for the light on the edges.
    public static Mesh Gem(int sides, float height, float width, float waist) => Once($"Gem {sides} {height} {width} {waist}", maker => {
        Vector3 At(int i, float y) {
            float angle = i * Mathf.PI * 2 / sides;
            return new Vector3(Mathf.Cos(angle) * width, y, Mathf.Sin(angle) * width);
        }
        void Facet(Vector3 a, Vector3 b, Vector3 c) {
            var normal = Vector3.Cross(b - a, c - a).normalized;
            if (Vector3.Dot(normal, a + b + c) < 0) { (b, c) = (c, b); normal = -normal; }
            maker.Triangle(maker.Add(a, normal, new Vector2(1, 0)), maker.Add(b, normal, new Vector2(0, 1)), maker.Add(c, normal, Vector2.zero));
        }
        for (int i = 0; i < sides; i++) {
            Vector3 a = At(i, waist), b = At(i + 1, waist), c = At(i, -waist), d = At(i + 1, -waist);
            Facet(a, b, Vector3.up * height);
            Facet(c, d, Vector3.down * height);
            if (waist <= 0) continue;
            Facet(a, b, c);
            Facet(b, d, c);
        }
    });

    public static Mesh Quad => Once("Quad", maker => {
        for (int i = 0; i < 4; i++) maker.Add(new Vector3(i % 2 - .5f, i / 2 - .5f), Vector3.back, new Vector2(i % 2, i / 2));
        maker.Triangle(0, 2, 1);
        maker.Triangle(1, 2, 3);
    });

    // A tube along the z axis, seen from inside. Its end is at 1.
    public static Mesh Tube => Once("Tube", maker => {
        const int Steps = 64, Rows = 12;
        for (int row = 0; row <= Rows; row++)
            for (int i = 0; i <= Steps; i++) {
                float angle = i * Mathf.PI * 2 / Steps;
                var outward = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle));
                int at = maker.Add(outward + Vector3.forward * row / Rows, -outward, new Vector2((float)i / Steps, (float)row / Rows));
                if (row == 0 || i == 0) continue;
                maker.Triangle(at, at - 1, at - Steps - 1);
                maker.Triangle(at - 1, at - Steps - 2, at - Steps - 1);
            }
    });

    public static Mesh Ball => Once("Ball", maker => {
        const int Rows = 24, Steps = 48;
        for (int row = 0; row <= Rows; row++)
            for (int i = 0; i <= Steps; i++) {
                float up = Mathf.PI * row / Rows, around = 2 * Mathf.PI * i / Steps;
                var point = new Vector3(Mathf.Sin(up) * Mathf.Cos(around), Mathf.Cos(up), Mathf.Sin(up) * Mathf.Sin(around));
                int at = maker.Add(point, -point, new Vector2((float)i / Steps, (float)row / Rows));
                if (row == 0 || i == 0) continue;
                maker.Triangle(at, at - 1, at - Steps - 1);
                maker.Triangle(at - 1, at - Steps - 2, at - Steps - 1);
            }
    });
}
