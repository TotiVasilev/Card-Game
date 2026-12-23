using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Turns a card to ash. It is added to a card the first time that is needed.
public class CardDissolve : MonoBehaviour {
    static readonly int Amount = Shader.PropertyToID("_Amount"), Edge = Shader.PropertyToID("_Edge"),
        Seed = Shader.PropertyToID("_Seed"), ToCard = Shader.PropertyToID("_ToCard");

    readonly List<Graphic> parts = new List<Graphic>();
    readonly List<Material> originals = new List<Material>();
    // Lights and blurs. They fade out before the card itself burns.
    readonly List<Graphic> lights = new List<Graphic>();
    Material material;

    public static CardDissolve On(Component card, Color edge) {
        if (!card.TryGetComponent<CardDissolve>(out var dissolve)) {
            dissolve = card.gameObject.AddComponent<CardDissolve>();
            dissolve.material = new Material(Resources.Load<Material>("Card Dissolve"));
        }
        dissolve.material.SetColor(Edge, edge);
        dissolve.material.SetFloat(Seed, Random.Range(0f, 50f));
        return dissolve;
    }

    // From 0 (whole) to 1 (gone), or back. The card has its normal look again afterwards.
    public IEnumerator Run(float from, float to, float seconds) {
        GetComponentsInChildren(parts);
        originals.Clear();
        lights.Clear();
        foreach (var part in parts) if (part.material.GetTag("CardEffect", false) != "") lights.Add(part);
        parts.RemoveAll(lights.Contains);
        foreach (var part in parts) {
            originals.Add(part.material);
            part.material = material;
        }
        for (float t = 0; t < 1; t += Time.deltaTime / seconds) {
            SetAmount(Mathf.Lerp(from, to, t));
            yield return null;
        }
        for (int i = 0; i < parts.Count; i++) parts[i].material = originals[i];
        foreach (var light in lights) light.canvasRenderer.SetAlpha(to > 0 ? 0 : 1);
    }

    // Shows the card again after it was gone.
    public void Restore() { foreach (var light in lights) light.canvasRenderer.SetAlpha(1); }

    void SetAmount(float amount) {
        var canvas = parts[0].canvas.rootCanvas.transform;
        var toCard = transform.worldToLocalMatrix * canvas.localToWorldMatrix;
        foreach (var part in parts) {
            // Parts inside a mask draw with their own copy of the material.
            var used = part.materialForRendering;
            used.SetFloat(Amount, amount);
            used.SetMatrix(ToCard, toCard);
        }
        foreach (var light in lights) light.canvasRenderer.SetAlpha(Mathf.Clamp01(1 - amount * 5));
    }

    void OnDestroy() => Destroy(material);
}
