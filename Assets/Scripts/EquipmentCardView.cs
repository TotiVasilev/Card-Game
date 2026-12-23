using UnityEngine;
using UnityEngine.UI;

// Display-only component for equipment cards.
public class EquipmentCardView : MonoBehaviour {
    public Image artwork, backdrop;
    public Text title, kind, effect, attack, defense;
    [Tooltip("Space for the painting. All of it is always visible.")]
    public Vector2 artworkWindow = new Vector2(168, 123);

    public void Show(EquipmentData item) {
        CardArt.Show(item.cardArtwork, artwork, backdrop, artworkWindow);
        title.text = item.displayName;
        kind.text = item.signature ? "Signature item" : "Equipment";
        effect.text = !string.IsNullOrEmpty(item.effect) ? item.effect
            : !string.IsNullOrEmpty(item.flavorText) ? item.flavorText
            : item.signature ? "Evolves its champion" : "Fits any champion";
        attack.text = item.attackBonus > 0 ? "+" + item.attackBonus : item.attackBonus.ToString();
        defense.text = item.defenseBonus > 0 ? "+" + item.defenseBonus : item.defenseBonus.ToString();
    }
}
