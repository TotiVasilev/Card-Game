using UnityEngine;
using UnityEngine.UI;

// Display-only component for support and field cards. Their prefabs only differ in looks.
public class SupportCardView : MonoBehaviour {
    public Image artwork, backdrop;
    public Text title, kind, effect;
    [Tooltip("Space for the painting. All of it is always visible.")]
    public Vector2 artworkWindow = new Vector2(164, 120);
    [Tooltip("Only on the support card: the prefab that is used for field cards.")]
    public SupportCardView fieldVersion;

    public void Show(SupportData card) {
        CardArt.Show(card.artwork, artwork, backdrop, artworkWindow);
        title.text = card.displayName;
        kind.text = !string.IsNullOrEmpty(card.faction) ? card.faction : card.IsField ? "Field" : "Support";
        effect.text = card.effectDescription;
    }
}
