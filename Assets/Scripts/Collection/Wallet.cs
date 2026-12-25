using UnityEngine;
using UnityEngine.UI;

// Shows how many crystals and echoes the player has. The numbers run when they change.
public class Wallet : MonoBehaviour {
    static readonly Color CrystalLight = new Color(.62f, .9f, 1), EchoLight = new Color(.9f, .72f, 1);
    Text crystals, echoes;
    RectTransform crystalIcon, echoIcon;
    float shownCrystals, shownEchoes, crystalPulse, echoPulse;
    // While something is on its way to the wallet, this much of it isn't counted yet.
    public int HeldEchoes { get; set; }

    public RectTransform EchoIcon => echoIcon;

    // The right end is at the given place, measured from the right end of the parent.
    public static Wallet Create(RectTransform parent, Vector2 fromRight) {
        var look = ScreenLook.Get;
        var root = new GameObject("Wallet", typeof(RectTransform)).GetComponent<RectTransform>();
        root.SetParent(parent, false);
        root.anchorMin = root.anchorMax = new Vector2(1, .5f);
        root.pivot = new Vector2(1, .5f);
        root.sizeDelta = new Vector2(280, 40);
        root.anchoredPosition = fromRight;
        var wallet = root.gameObject.AddComponent<Wallet>();
        RectTransform Row(string name, Sprite sprite, float x, Color color, out Text words) {
            var plate = ScreenLook.Add(root, name, null, new Vector2(x, 0), new Vector2(130, 34));
            plate.color = new Color(.05f, .055f, .1f, .8f);
            words = look.Write(plate.transform, "", 21, new Vector2(12, 1), new Vector2(96, 34), TextAnchor.MiddleCenter, color);
            var icon = ScreenLook.Add(plate.rectTransform, "Icon", sprite, new Vector2(-62, 0), Vector2.one * 42);
            return icon.rectTransform;
        }
        wallet.echoIcon = Row("Echoes", look.echo, -65 + 140 - 140, EchoLight, out wallet.echoes);
        wallet.crystalIcon = Row("Crystals", look.crystal, 75, CrystalLight, out wallet.crystals);
        wallet.shownCrystals = Collection.Mine.Crystals;
        wallet.shownEchoes = Collection.Mine.Echoes;
        return wallet;
    }

    // Something has arrived.
    public void PulseEchoes() => echoPulse = 1;

    void OnEnable() {
        shownCrystals = Collection.Mine.Crystals;
        shownEchoes = Collection.Mine.Echoes - HeldEchoes;
    }

    static float Run(float shown, float real, float dt) => Mathf.MoveTowards(shown, real, Mathf.Max(60, Mathf.Abs(real - shown) * 6) * dt);

    void Update() {
        float dt = Mathf.Min(Time.unscaledDeltaTime, .05f);
        shownCrystals = Run(shownCrystals, Collection.Mine.Crystals, dt);
        shownEchoes = Run(shownEchoes, Collection.Mine.Echoes - HeldEchoes, dt);
        crystals.text = Mathf.RoundToInt(shownCrystals).ToString("N0");
        echoes.text = Mathf.RoundToInt(shownEchoes).ToString("N0");
        echoPulse = Mathf.MoveTowards(echoPulse, 0, dt * 4);
        crystalPulse = Mathf.MoveTowards(crystalPulse, 0, dt * 4);
        echoIcon.localScale = Vector3.one * (1 + .35f * echoPulse);
        crystalIcon.localScale = Vector3.one * (1 + .35f * crystalPulse);
    }
}
