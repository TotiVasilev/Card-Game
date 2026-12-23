using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Runs the animated border of a card. It always plays while the card is in play, and otherwise only under the pointer.
public class CardLights : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler {
    static readonly int Clock = Shader.PropertyToID("_Clock"), Life = Shader.PropertyToID("_Life");
    // Keep Sweep the same as in CardSheen.shader.
    const float Sweep = .9f, Every = 1.8f;

    [Tooltip("Signs that travel along the border (Card Band shader).")]
    public Graphic band;
    [Tooltip("The border that gets polished from corner to corner (Card Sheen shader).")]
    public Graphic polished;

    public bool InPlay { get; set; }
    public bool Hovered { get; set; }
    public bool Playing => InPlay || Hovered;

    Material bandMaterial, polishMaterial;
    float travelled, life, shine = -1;

    void Awake() {
        // Every card has its own material, because every card keeps its own time.
        if (band) band.material = bandMaterial = new Material(band.material);
        if (polished) polished.material = polishMaterial = new Material(polished.material);
        Apply();
    }

    void Update() {
        if (!Playing && life <= 0 && shine < 0) return;
        float dt = Mathf.Min(Time.deltaTime, .05f);
        // The signs start and stop gently and stay where they are.
        life = Mathf.MoveTowards(life, Playing ? 1 : 0, dt * 3);
        travelled += dt * life;
        // A shine that has started always reaches the other corner.
        if (shine >= 0) shine += dt;
        if (shine < 0 && Playing || shine >= Every && Playing) shine = 0;
        else if (shine >= Sweep && !Playing) shine = -1;
        Apply();
    }

    void Apply() {
        if (bandMaterial) {
            bandMaterial.SetFloat(Clock, travelled);
            bandMaterial.SetFloat(Life, life);
        }
        if (polishMaterial) polishMaterial.SetFloat(Clock, shine);
    }

    public void OnPointerEnter(PointerEventData e) => Hovered = true;
    public void OnPointerExit(PointerEventData e) => Hovered = false;

    // A card that is switched off doesn't hear that the pointer has left.
    void OnDisable() => Hovered = false;

    void OnDestroy() {
        Destroy(bandMaterial);
        Destroy(polishMaterial);
    }
}
