using UnityEngine;
using UnityEngine.UI;

// Display-only component for support and field cards. Their prefabs only differ in looks.
public class SupportCardView : MonoBehaviour {
    public Image artwork, backdrop;
    public Text title, kind, effect;
    [Tooltip("Space for the painting. All of it is always visible.")]
    public Vector2 artworkWindow = new Vector2(164, 120);

    void Awake() => ClearFace.Add(this, title, 10, 130, new[] { effect, kind });

    Text counter;
    string counted;

    // The number stays readable on cards that face the other player.
    void LateUpdate() { if (counted != null) counter.transform.parent.localRotation = Quaternion.Inverse(transform.localRotation); }

    // A number in a red gem on the lower edge, for cards that count down to something. Null hides it.
    public string Counter {
        set {
            if (value == counted) return;
            counted = value;
            if (!counter) {
                var look = ScreenLook.Get;
                var gem = ScreenLook.Add((RectTransform)effect.transform.parent, "Counter", look.attackGem, new Vector2(0, -150), Vector2.one * 58);
                counter = Instantiate(title, gem.transform);
                counter.name = "Number";
                counter.rectTransform.anchoredPosition = new Vector2(0, 1.5f);
                counter.rectTransform.sizeDelta = Vector2.one * 50;
                counter.resizeTextForBestFit = false;
                counter.fontSize = 34;
                counter.color = Color.white;
            }
            counter.text = value;
            counter.transform.parent.gameObject.SetActive(value != null);
        }
    }

    public void Show(SupportData card) {
        CardArt.Show(card.artwork, artwork, backdrop, artworkWindow);
        title.text = card.displayName;
        kind.text = !string.IsNullOrEmpty(card.faction) ? card.faction : card.IsField ? "Field" : "Support";
        effect.text = card.effectDescription;
    }
}
