using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// The living picture of the home screen: one champion after the other, with all three forms in front of its painting.
public class ChampionShowcase : MonoBehaviour {
    const float Stay = 7.5f, Change = .8f;
    const int EmberCount = 46;
    static readonly Vector2[] Places = { new Vector2(-214, -8), new Vector2(214, -8), new Vector2(0, 0) };
    static readonly float[] Scales = { 1.02f, 1.02f, 1.42f }, Tilts = { 8, -8, 0 };

    // One champion on screen. Strength goes from 0 to 1 while it appears.
    class Scene {
        public ChampionData champion;
        public Image backdrop;
        public RectTransform stage;
        public CanvasGroup group;
        public readonly RectTransform[] cards = new RectTransform[3];
        public float strength;
        public bool leaving;
    }

    struct Ember { public Image image; public Vector2 place; public float speed, phase, size; }

    // 1 while the champions are what the screen is about, 0 when something else is shown in front of them.
    public float Focus { get; set; } = 1;

    readonly List<Scene> scenes = new List<Scene>();
    List<ChampionData> champions;
    CardView prefab;
    RectTransform backdrops, stages;
    Image ring, halo, curtain;
    CanvasGroup stageGroup;
    Ember[] embers;
    int next;
    float shown;
    Vector2 lean;
    Color light;

    // Stage is the middle of the cards, measured from the middle of the right edge of the screen.
    public static ChampionShowcase Create(Transform parent, CardView prefab, IEnumerable<DeckData> decks, Vector2 stage) {
        var look = ScreenLook.Get;
        var show = new GameObject("Showcase", typeof(RectTransform)).AddComponent<ChampionShowcase>();
        CardChoice.Fill(show.transform, parent);
        show.prefab = prefab;
        // The decks take turns.
        var lists = decks.Select(d => d.cards.OfType<ChampionData>().Where(c => !c.isTroop).OrderBy(c => c == d.cover ? 0 : 1).ToList()).ToList();
        show.champions = Enumerable.Range(0, lists.Max(l => l.Count)).SelectMany(i => lists.Where(l => i < l.Count).Select(l => l[i])).ToList();

        show.backdrops = Layer("Backdrops", show.transform);
        // Darker on the left, where the buttons are.
        var shade = ScreenLook.Add((RectTransform)show.transform, "Shade", look.fade, Vector2.zero, Vector2.zero);
        CardChoice.Fill(shade.transform, show.transform);
        shade.color = new Color(.015f, .02f, .045f, .93f);
        show.curtain = ScreenLook.Add((RectTransform)show.transform, "Curtain", null, Vector2.zero, Vector2.zero);
        CardChoice.Fill(show.curtain.transform, show.transform);
        show.halo = ScreenLook.Add((RectTransform)show.transform, "Halo", look.glow, stage, Vector2.one * 980);
        show.ring = ScreenLook.Add((RectTransform)show.transform, "Ring", look.ring, stage, Vector2.one * 800);
        show.embers = new Ember[EmberCount];
        for (int i = 0; i < EmberCount; i++) {
            float size = Random.Range(4f, 15f);
            show.embers[i] = new Ember {
                image = ScreenLook.Add((RectTransform)show.transform, "Ember", look.glow, Vector2.zero, Vector2.one * size),
                place = new Vector2(Random.value, Random.value), speed = Random.Range(.02f, .07f), phase = Random.value * 10, size = size
            };
        }
        show.stages = Layer("Stages", show.transform);
        show.stageGroup = show.stages.gameObject.AddComponent<CanvasGroup>();
        foreach (var item in new[] { show.halo.rectTransform, show.ring.rectTransform }) item.anchorMin = item.anchorMax = new Vector2(1, .5f);
        show.stages.anchorMin = show.stages.anchorMax = new Vector2(1, .5f);
        show.stages.anchoredPosition = stage;
        return show;
    }

    static RectTransform Layer(string name, Transform parent) {
        var layer = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        CardChoice.Fill(layer, parent);
        return layer;
    }

    void ShowNext() {
        foreach (var old in scenes) old.leaving = true;
        var scene = new Scene { champion = champions[next] };
        next = (next + 1) % champions.Count;
        shown = 0;

        scene.backdrop = new GameObject(scene.champion.CardName, typeof(RectTransform)).AddComponent<Image>();
        CardChoice.Fill(scene.backdrop.transform, backdrops);
        scene.backdrop.sprite = scene.champion.finalForm.artwork;
        scene.backdrop.material = Resources.Load<Material>("Painting Blur");
        scene.backdrop.raycastTarget = false;

        scene.stage = new GameObject(scene.champion.CardName, typeof(RectTransform)).GetComponent<RectTransform>();
        scene.stage.SetParent(stages, false);
        scene.group = scene.stage.gameObject.AddComponent<CanvasGroup>();
        scene.group.blocksRaycasts = false;
        for (int level = 0; level < 3; level++) {
            var card = Instantiate(prefab, scene.stage);
            card.ShowForm(scene.champion, level);
            card.GetComponent<CardMotion>().BecomePicture();
            scene.cards[level] = (RectTransform)card.transform;
        }
        scenes.Add(scene);
        Place(scene);
    }

    void OnEnable() { if (champions != null && scenes.Count == 0) ShowNext(); }

    void Update() {
        if (champions == null) return;
        float dt = Mathf.Min(Time.unscaledDeltaTime, .05f);
        if (scenes.Count == 0 || (shown += dt * Focus) > Stay) ShowNext();
        stageGroup.alpha = Focus;
        stages.gameObject.SetActive(Focus > 0);
        curtain.color = new Color(.015f, .02f, .045f, .72f * (1 - Focus));

        // The cards lean a little toward the pointer.
        var pointer = Pointer.current != null ? Pointer.current.position.ReadValue() / new Vector2(Screen.width, Screen.height) - Vector2.one * .5f : Vector2.zero;
        pointer = new Vector2(Mathf.Clamp(pointer.x, -.5f, .5f), Mathf.Clamp(pointer.y, -.5f, .5f));
        lean = Vector2.Lerp(lean, pointer, 1 - Mathf.Exp(-4 * dt));

        for (int i = scenes.Count - 1; i >= 0; i--) {
            var scene = scenes[i];
            scene.strength = Mathf.MoveTowards(scene.strength, scene.leaving ? 0 : 1, dt / Change);
            if (scene.leaving && scene.strength <= 0) {
                Destroy(scene.backdrop.gameObject);
                Destroy(scene.stage.gameObject);
                scenes.RemoveAt(i);
            } else Place(scene);
        }

        light = Color.Lerp(light, scenes[scenes.Count - 1].champion.auraColor, 1 - Mathf.Exp(-2.5f * dt));
        ring.color = new Color(light.r, light.g, light.b, .42f * Focus);
        ring.transform.Rotate(0, 0, 2.2f * dt);
        halo.color = new Color(light.r, light.g, light.b, (.4f + .05f * Mathf.Sin(Time.unscaledTime)) * Focus);
        for (int i = 0; i < embers.Length; i++) MoveEmber(ref embers[i], dt);
    }

    void Place(Scene scene) {
        float ease = scene.strength * scene.strength * (3 - 2 * scene.strength);
        scene.group.alpha = ease;
        // The new painting covers the old one, so there is no dark moment between them.
        scene.backdrop.color = new Color(1, 1, 1, scene.leaving ? 1 : ease);
        if (scene.leaving && scene.strength > 0) scene.backdrop.transform.SetAsFirstSibling();
        float slide = (1 - ease) * (scene.leaving ? -70 : 70);
        for (int i = 0; i < 3; i++) {
            float bob = Mathf.Sin(Time.unscaledTime * .9f + i * 2.1f) * 6, depth = i == 2 ? 26 : 14;
            scene.cards[i].anchoredPosition = Places[i] * Mathf.Lerp(.55f, 1, ease) + new Vector2(slide, bob) + lean * depth;
            scene.cards[i].localRotation = Quaternion.Euler(0, 0, Tilts[i] * ease - lean.x * 3);
            scene.cards[i].localScale = Vector3.one * (Scales[i] * Mathf.Lerp(.92f, 1, ease));
        }
    }

    void MoveEmber(ref Ember ember, float dt) {
        ember.place.y += ember.speed * dt;
        ember.place.x += Mathf.Sin(Time.unscaledTime * .5f + ember.phase) * .006f * dt;
        if (ember.place.y > 1.03f) ember.place = new Vector2(Random.value, -.03f);
        var rect = ember.image.rectTransform;
        rect.anchorMin = rect.anchorMax = ember.place;
        rect.anchoredPosition = -lean * ember.size * 2;
        var color = Color.Lerp(light, Color.white, .25f);
        color.a = .3f + .3f * Mathf.Sin(Time.unscaledTime * 1.6f + ember.phase * 3);
        ember.image.color = color;
    }
}
