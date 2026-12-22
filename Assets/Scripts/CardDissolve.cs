using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Turns a card to ash, or brings it back. It is added to a card the first time that is needed.
public class CardDissolve : MonoBehaviour {
    static readonly int Amount = Shader.PropertyToID("_Amount"), Edge = Shader.PropertyToID("_Edge"),
        Seed = Shader.PropertyToID("_Seed"), ToCard = Shader.PropertyToID("_ToCard");

    readonly List<Graphic> parts = new List<Graphic>();
    readonly List<Material> originals = new List<Material>();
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
        foreach (var part in parts) {
            originals.Add(part.material);
            part.material = material;
        }
        for (float t = 0; t < 1; t += Time.deltaTime / seconds) {
            SetAmount(Mathf.Lerp(from, to, t));
            yield return null;
        }
        for (int i = 0; i < parts.Count; i++) parts[i].material = originals[i];
    }

    void SetAmount(float amount) {
        var canvas = parts[0].canvas.rootCanvas.transform;
        var toCard = transform.worldToLocalMatrix * canvas.localToWorldMatrix;
        foreach (var part in parts) {
            // Parts inside a mask draw with their own copy of the material.
            var used = part.materialForRendering;
            used.SetFloat(Amount, amount);
            used.SetMatrix(ToCard, toCard);
        }
    }

    void OnDestroy() => Destroy(material);
}
