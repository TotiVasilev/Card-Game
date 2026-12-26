using UnityEngine;
using UnityEngine.UI;

// Display-only component for equipment cards. A signature item wears the portrait and the color of its champion.
public class EquipmentCardView : MonoBehaviour {
    public Image artwork, backdrop;
    public Text title, kind, effect, attack, defense;
    [Tooltip("Space for the painting. All of it is always visible.")]
    public Vector2 artworkWindow = new Vector2(168, 123);

    GameObject ownerSigns;

    void Awake() {
        ClearFace.Add(this, title, 6, 98, new[] { effect, kind }, attack, defense, transform.Find("Front/Attack gem"), transform.Find("Front/Defense gem"));
    }

    public void Show(EquipmentData item) {
        CardArt.Show(item.cardArtwork, artwork, backdrop, artworkWindow);
        title.text = item.displayName;
        var owner = DeckList.Get.OwnerOf(item);
        kind.text = owner ? owner.CardName + "'s signature" : item.signature ? "Signature item" : "Equipment";
        if (owner) ShowOwner(owner);
        effect.text = !string.IsNullOrEmpty(item.effect) ? item.effect
            : !string.IsNullOrEmpty(item.flavorText) ? item.flavorText
            : item.signature ? "Evolves its champion" : "Fits any champion or troop";
        attack.text = item.attackBonus > 0 ? "+" + item.attackBonus : item.attackBonus.ToString();
        defense.text = item.defenseBonus > 0 ? "+" + item.defenseBonus : item.defenseBonus.ToString();
    }

    // The portrait takes the place of the seal. Gems like the ones of the champion sit on the plates of the border.
    void ShowOwner(ChampionData owner) {
        if (ownerSigns) return;
        const float Size = 58, PlateX = 85, GemSize = 20;
        var look = ScreenLook.Get;
        var seal = (RectTransform)transform.Find("Front/Seal");
        seal.gameObject.SetActive(false);
        kind.color = Color.Lerp(owner.auraColor, Color.white, .3f);

        ownerSigns = new GameObject("Owner", typeof(RectTransform));
        var signs = (RectTransform)ownerSigns.transform;
        signs.SetParent(seal.parent, false);
        foreach (int side in new[] { -1, 1 }) {
            var gem = ScreenLook.Add(signs, "Gem", look.gem, new Vector2(PlateX * side, 0), Vector2.one * GemSize);
            gem.color = owner.auraColor;
            ScreenLook.Add(gem.rectTransform, "Rim", look.gemRim, Vector2.zero, Vector2.one * (GemSize + 2));
        }

        var window = ScreenLook.Add(signs, "Portrait", look.medallion, seal.anchoredPosition, Vector2.one * Size);
        window.gameObject.AddComponent<Mask>().showMaskGraphic = false;
        var painting = owner.baseForm.artwork;
        if (painting) {
            float height = Size / owner.faceSize, width = height * painting.rect.width / painting.rect.height;
            ScreenLook.Add(window.rectTransform, "Painting", painting, new Vector2((.5f - owner.face.x) * width, (owner.face.y - .5f) * height), new Vector2(width, height));
        }
        ScreenLook.Add(signs, "Rim", look.medallionRim, seal.anchoredPosition, Vector2.one * (Size + 6));
    }
}
