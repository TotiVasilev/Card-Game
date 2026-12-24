using UnityEngine;
using UnityEngine.UI;

// Shows a player's field card on their half of the table, under everything the table draws on top of itself
// (click ripples, the pointer glow and embers).
public class FieldView : MonoBehaviour {
    static readonly int Aspect = Shader.PropertyToID("_Aspect"), FadeTop = Shader.PropertyToID("_FadeTop"),
        Reveal = Shader.PropertyToID("_Reveal"), PulseId = Shader.PropertyToID("_Pulse"), HeatId = Shader.PropertyToID("_Heat"), Origin = Shader.PropertyToID("_Origin");

    // The two halves overlap a little at the middle of the table, where both fade out.
    const float Middle = 40, Overlap = 26;

    Image image;
    Material material;
    bool nearSide;
    float reveal, pulse, target, heat;

    // From 0 to 1, for arenas that change while something builds up.
    public float Heat { get; set; }

    // Behind is the object the field is drawn on top of.
    public static FieldView Create(Transform behind, bool nearSide) {
        var view = new GameObject(nearSide ? "Player arena" : "Opponent arena", typeof(RectTransform)).AddComponent<FieldView>();
        var rect = (RectTransform)view.transform;
        rect.SetParent(behind.parent, false);
        rect.SetSiblingIndex(behind.GetSiblingIndex() + 1);
        rect.anchorMin = new Vector2(0, nearSide ? 0 : .5f);
        rect.anchorMax = new Vector2(1, nearSide ? .5f : 1);
        rect.offsetMin = new Vector2(0, nearSide ? 0 : Middle - Overlap);
        rect.offsetMax = new Vector2(0, nearSide ? Middle + Overlap : 0);
        view.nearSide = nearSide;
        view.image = view.gameObject.AddComponent<Image>();
        view.image.raycastTarget = false;
        view.image.enabled = false;
        return view;
    }

    // Slot is the field slot the new arena spreads out from.
    public void Show(FieldData data, RectTransform slot) {
        if (material) Destroy(material);
        material = new Material(data.arenaMaterial);
        image.sprite = data.artwork;
        image.material = material;
        image.enabled = true;
        var rect = ((RectTransform)transform).rect;
        Vector2 origin = transform.InverseTransformPoint(slot.position);
        material.SetFloat(Aspect, rect.width / rect.height);
        material.SetFloat(FadeTop, nearSide ? 1 : 0);
        material.SetVector(Origin, new Vector2((origin.x - rect.xMin) / rect.width, (origin.y - rect.yMin) / rect.height));
        reveal = pulse = heat = Heat = 0;
        target = 1;
        Apply();
    }

    public void Clear() {
        image.enabled = false;
        target = reveal = pulse = 0;
    }

    // Sends a wave of light across the field.
    public void Pulse() => pulse = 1;

    void Update() {
        if (!image.enabled || reveal == target && pulse <= 0 && heat == Heat) return;
        reveal = Mathf.MoveTowards(reveal, target, Time.deltaTime / 1.3f);
        pulse = Mathf.MoveTowards(pulse, 0, Time.deltaTime / 1.4f);
        heat = Mathf.MoveTowards(heat, Heat, Time.deltaTime);
        Apply();
    }

    void Apply() {
        material.SetFloat(Reveal, reveal * reveal * (3 - 2 * reveal));
        material.SetFloat(PulseId, pulse);
        material.SetFloat(HeatId, heat);
    }

    void OnDestroy() { if (material) Destroy(material); }
}
