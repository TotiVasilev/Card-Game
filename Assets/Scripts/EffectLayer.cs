using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// The order is the one in the Battle Light shader.
public enum LightShape { Ember, Smoke, Fire, Wave, Cut, Stream, Band, Column, Glow, Ash, Lightning }

// Draws all fire, smoke and light of the battle in one mesh. Everything moves by itself and disappears at the end of its life.
[RequireComponent(typeof(CanvasRenderer))]
public class EffectLayer : MaskableGraphic {
    public struct Particle {
        public LightShape Shape;
        public Vector2 Position, Velocity, Pull; // Pull changes the speed all the time, like gravity.
        public float Drag;       // How quickly it loses the speed it started with.
        public Vector2 From, To; // Its size at the start and at the end.
        public float Angle, Turn; // In degrees, and in degrees per second.
        public bool Along;       // Points where it flies.
        public float Delay, Life;
        public Color Color;
        public float Seed, Age;
    }

    readonly List<Particle> particles = new List<Particle>();

    public static EffectLayer Create(Transform parent) {
        var layer = new GameObject("Lights", typeof(RectTransform)).AddComponent<EffectLayer>();
        layer.transform.SetParent(parent, false);
        layer.transform.SetAsFirstSibling();
        layer.rectTransform.anchorMin = Vector2.zero;
        layer.rectTransform.anchorMax = Vector2.one;
        layer.rectTransform.sizeDelta = Vector2.zero;
        layer.raycastTarget = false;
        layer.material = Resources.Load<Material>("Battle Light");
        return layer;
    }

    public void Add(Particle particle) {
        particle.Seed = Random.Range(.05f, .95f);
        particles.Add(particle);
        SetVerticesDirty();
    }

    public void Clear() {
        particles.Clear();
        SetVerticesDirty();
    }

    void Update() {
        if (particles.Count == 0) return;
        for (int i = particles.Count - 1; i >= 0; i--) {
            var particle = particles[i];
            particle.Age += Time.deltaTime;
            // The order matters: smoke lies under the fire that was added after it.
            if (particle.Age >= particle.Delay + particle.Life) particles.RemoveAt(i);
            else particles[i] = particle;
        }
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh) {
        mesh.Clear();
        foreach (var particle in particles) {
            float time = particle.Age - particle.Delay;
            if (time < 0) continue;
            float age = time / particle.Life, left = Mathf.Exp(-particle.Drag * time), open = 1 - (1 - age) * (1 - age) * (1 - age);
            var middle = particle.Position + particle.Pull * (time * time / 2) +
                particle.Velocity * (particle.Drag > 0 ? (1 - left) / particle.Drag : time);
            var half = Vector2.Lerp(particle.From, particle.To, open) / 2;
            float angle = particle.Angle + particle.Turn * time;
            if (particle.Along) {
                var way = particle.Velocity * left + particle.Pull * time;
                angle = Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg;
                // Slow embers are short.
                half.x = Mathf.Max(half.y * 1.4f, half.x * Mathf.Clamp01(way.magnitude / 260));
            }
            angle *= Mathf.Deg2Rad;
            var right = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            var up = new Vector2(-right.y, right.x);
            right *= half.x;
            up *= half.y;
            float shape = (int)particle.Shape + particle.Seed;
            float proportions = Mathf.Floor(Mathf.Min(half.x / Mathf.Max(half.y, .01f), 90) * 10) + Mathf.Clamp(age, .001f, .998f);
            int first = mesh.currentVertCount;
            Corner(mesh, middle - right - up, new Vector4(0, 0, shape, proportions), particle.Color);
            Corner(mesh, middle - right + up, new Vector4(0, 1, shape, proportions), particle.Color);
            Corner(mesh, middle + right + up, new Vector4(1, 1, shape, proportions), particle.Color);
            Corner(mesh, middle + right - up, new Vector4(1, 0, shape, proportions), particle.Color);
            mesh.AddTriangle(first, first + 1, first + 2);
            mesh.AddTriangle(first, first + 2, first + 3);
        }
    }

    static void Corner(VertexHelper mesh, Vector2 position, Vector4 uv, Color color) {
        var corner = UIVertex.simpleVert;
        corner.position = position;
        corner.color = color;
        corner.uv0 = uv;
        mesh.AddVert(corner);
    }
}
