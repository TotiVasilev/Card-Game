using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Shows a card large, over the whole page. Champions are shown in all three forms beside their signature item. It opens
// when the button is held down on a card while a small circle fills, and any click closes it.
public class CardPreview : MonoBehaviour {
    // Ordinary clicks are over before the circle shows.
    const float HoldTime = .42f, Delay = .13f;
    static readonly Color Quiet = new Color(.74f, .74f, .8f);
    static CardPreview opened;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Forget() => opened = null;

    ScreenLook look;
    CardView championPrefab;
    Func<CardData, Transform, GameObject> makeFace;
    CanvasGroup group;
    RectTransform content;
    HoldRing ring;
    CardData shown, pressed;
    float held, openedAt;

    public bool IsOpen => shown;
    public CardData Shown => shown;
    // The card that is being held down but not shown yet.
    public CardData Held => pressed;
    public bool IsHolding => pressed;

    // Create it after everything it should cover.
    public static CardPreview Create(RectTransform page, CardView championPrefab, Func<CardData, Transform, GameObject> makeFace) {
        var preview = new GameObject("Preview", typeof(RectTransform)).AddComponent<CardPreview>();
        CardChoice.Fill((RectTransform)preview.transform, page);
        preview.look = ScreenLook.Get;
        preview.championPrefab = championPrefab;
        preview.makeFace = makeFace;
        preview.group = preview.gameObject.AddComponent<CanvasGroup>();
        preview.group.blocksRaycasts = false;
        preview.group.alpha = 0;
        var cover = preview.gameObject.AddComponent<Image>();
        cover.color = new Color(.008f, .01f, .025f, .985f);
        preview.content = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>();
        preview.content.SetParent(preview.transform, false);
        preview.ring = HoldRing.Create(page);
        return preview;
    }

    // Closes the card that is shown large on any page. False when there is none.
    public static bool CloseOpen() {
        if (!opened || !opened.IsOpen) return false;
        opened.Hide();
        return true;
    }

    // ---------- Holding ----------

    public void Press(CardData card) {
        if (IsOpen) return;
        pressed = card;
        held = 0;
    }

    // Without a card it doesn't matter which one was held.
    public void Release(CardData card = null) { if (!card || card == pressed) pressed = null; }

    // ---------- Showing ----------

    public void Show(CardData card) {
        if (!card) return;
        shown = card;
        opened = this;
        openedAt = Time.unscaledTime;
        pressed = null;
        SoundPlayer.Play(Sound.Page);
        foreach (Transform child in content) Destroy(child.gameObject);

        // As large as the page allows.
        var champion = ChampionOf(card);
        var page = ((RectTransform)transform).rect.size;
        float scale = Mathf.Min(champion ? 1.36f : 1.6f, (page.x - 70) / CountOf(card) / 206);
        LayOut(card, content, championPrefab, makeFace, scale, -14, 18, 38);

        float top = 155 * scale + (champion ? 92 : 48);
        look.Write(content, card.CardName, 40, new Vector2(0, top + 26), new Vector2(page.x - 60, 52), TextAnchor.MiddleCenter, ScreenLook.Cream);
        look.Write(content, About(card), 18, new Vector2(0, top - 12), new Vector2(page.x - 60, 28), TextAnchor.MiddleCenter, Quiet).font = look.body;
        string words = Explain(card, champion);
        look.Write(content, words, 19, new Vector2(0, -155 * scale - 52), new Vector2(Mathf.Min(1040, page.x - 60), 60), TextAnchor.MiddleCenter, Quiet).font = look.body;
        look.Write(content, "Click anywhere to go back", 15, new Vector2(0, -page.y / 2 + 24), new Vector2(500, 26), TextAnchor.MiddleCenter, new Color(.6f, .6f, .68f));
        transform.SetAsLastSibling();
        ring.transform.SetAsLastSibling();
    }

    // The champion whose forms belong to a card. Null for cards that stand alone.
    static ChampionData ChampionOf(CardData card) => card is ChampionData { isTroop: false } evolving ? evolving : card is EquipmentData { signature: true } own ? DeckList.Get.OwnerOf(own) : null;

    // How many cards LayOut puts side by side.
    public static int CountOf(CardData card) => ChampionOf(card) is { } champion ? DeckList.Get.SignatureOf(champion) ? 4 : 3 : 1;

    // Puts a card into the middle of its parent. Champions get all three forms and their signature item, with a word above each.
    public static void LayOut(CardData card, RectTransform parent, CardView championPrefab, Func<CardData, Transform, GameObject> makeFace, float scale, float y, int letters, float above) {
        var champion = ChampionOf(card);
        var cards = new List<(string words, Func<GameObject> make)>();
        if (champion) {
            var signature = DeckList.Get.SignatureOf(champion);
            void Form(string words, int level) => cards.Add((words, () => {
                var view = Instantiate(championPrefab, parent);
                view.ShowForm(champion, level);
                return view.gameObject;
            }));
            Form("Base form", 0);
            if (signature) cards.Add(("Its signature item", () => makeFace(signature, parent)));
            Form("With the signature item", 1);
            Form("With any second item", 2);
        } else cards.Add(("", () => makeFace(card, parent)));
        float step = 206 * scale;
        for (int i = 0; i < cards.Count; i++) {
            var face = cards[i].make();
            face.GetComponent<CardMotion>().BecomePicture();
            if (face.TryGetComponent<CardLights>(out var lights)) lights.InPlay = true;
            var place = new Vector2((i - (cards.Count - 1) / 2f) * step, y);
            face.transform.localScale = Vector3.one * scale;
            ((RectTransform)face.transform).anchoredPosition = place;
            if (champion) ScreenLook.Get.Write(parent, cards[i].words, letters, place + new Vector2(0, 155 * scale + above), new Vector2(step, 30), TextAnchor.MiddleCenter, ScreenLook.Cream);
        }
    }

    static string KindOf(CardData card) => card switch {
        ChampionData champion => champion.isTroop ? "Troop" : "Champion",
        EquipmentData item => item.signature ? "Signature item" : "Equipment",
        FieldData => "Field card",
        _ => "Support card"
    };

    // Its rank, what it is, and the faction it was made for.
    public static string About(CardData card) {
        var rarity = Rarities.Of(card);
        string about = "<color=#" + ColorUtility.ToHtmlStringRGB(rarity.Color()) + ">" + rarity.Name() + "</color>  •  " + KindOf(card);
        return CardCatalog.FactionOf(card) is { Length: > 0 } faction ? about + "  •  " + faction : about;
    }

    static string Explain(CardData card, ChampionData champion) {
        string mine = Collection.Mine.Has(card) ? "This card is yours." : "You don't have this card yet.";
        return champion && champion.ability ? champion.ability.displayName + " grows with every form. " + mine
            : card is ChampionData ? "Troops never evolve and hold one item. " + mine
            : card is EquipmentData ? "Fits any champion or troop with a free item slot. " + mine
            : card is FieldData ? "It stays on your side of the table until you play another one. " + mine : mine;
    }

    public void Hide() {
        if (shown) SoundPlayer.Play(Sound.Close);
        shown = null;
    }

    void OnDisable() {
        shown = pressed = null;
        if (group) { group.alpha = 0; group.blocksRaycasts = false; }
        if (ring) ring.Progress = 0;
    }

    void Update() {
        float dt = Mathf.Min(Time.unscaledDeltaTime, .05f);
        group.alpha = Mathf.MoveTowards(group.alpha, shown ? 1 : 0, dt * 8);
        group.blocksRaycasts = shown;
        content.localScale = Vector3.one * Mathf.Lerp(.94f, 1, group.alpha);
        var pointer = Pointer.current;
        // The press that opened it is still being held at first.
        if (shown && pointer != null && pointer.press.wasPressedThisFrame && Time.unscaledTime > openedAt + .05f) { Hide(); return; }

        if (pressed) held += dt;
        ring.Progress = pressed ? (held - Delay) / (HoldTime - Delay) : 0;
        if (!pressed) return;
        if (pointer != null) {
            var canvas = GetComponentInParent<Canvas>();
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            var area = (RectTransform)transform;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(area, pointer.position.ReadValue(), camera, out var point)) {
                // Near the edge the circle moves inward, so it is never cut off.
                var room = area.rect.size / 2 - Vector2.one * (ring.radius + ring.width * 2);
                ring.rectTransform.anchoredPosition = new Vector2(Mathf.Clamp(point.x, -room.x, room.x), Mathf.Clamp(point.y, -room.y, room.y));
            }
        }
        if (held >= HoldTime) Show(pressed);
    }
}
