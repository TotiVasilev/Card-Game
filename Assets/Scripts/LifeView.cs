using UnityEngine;
using UnityEngine.UI;

// A player's life points. The number counts down and the panel shakes when life is lost.
public class LifeView : MonoBehaviour {
    public Text number;
    public Image bar, glow;
    public Button button;
    public Color full = new Color(.45f, .85f, .5f), low = new Color(.95f, .3f, .2f);

    public RectTransform Rect => (RectTransform)transform;

    // How large the panel is when nothing happens.
    public float Size { get; private set; } = 1;

    float shown, shake;
    bool aimed;
    int life;
    Color targetGlow = Color.clear, numberColor;
    Vector2 home;

    void Awake() {
        home = Rect.anchoredPosition;
        numberColor = number.color;
        glow.color = Color.clear;
    }

    public void Place(Vector2 place, float size) {
        home = place;
        Size = size;
        Rect.localScale = Vector3.one * size;
    }

    public void ResetTo(int value) {
        life = value;
        shown = value;
        shake = 0;
    }

    public void SetLife(int value) {
        if (value < life) shake = 1;
        life = value;
    }

    public void SetGlow(Color color) => targetGlow = color;

    // Grows a little while an attack is pointed at this player.
    public void SetAimed(bool value) => aimed = value;

    void Update() {
        float dt = Mathf.Min(Time.unscaledDeltaTime, .05f);
        shown = Mathf.MoveTowards(shown, life, dt * Mathf.Max(12, Mathf.Abs(shown - life) * 4));
        shake = Mathf.MoveTowards(shake, 0, dt * 2);

        number.text = Mathf.CeilToInt(shown).ToString();
        number.color = Color.Lerp(numberColor, low, shake);
        float share = Mathf.Clamp01(shown / MatchState.StartingLife);
        bar.rectTransform.anchorMax = new Vector2(share, 1);
        bar.color = Color.Lerp(low, full, share);
        glow.color = Color.Lerp(glow.color, targetGlow, 1 - Mathf.Exp(-11 * dt));
        Rect.localScale = Vector3.one * Mathf.Lerp(Rect.localScale.x, aimed ? 1.08f * Size : Size, 1 - Mathf.Exp(-16 * dt));
        Rect.anchoredPosition = home + Random.insideUnitCircle * (shake * shake * 12);
    }
}
