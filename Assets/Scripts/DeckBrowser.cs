using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// The list of decks. Clicking a deck unfolds it and shows every card in it, and a card under the pointer is shown large.
public class DeckBrowser : MonoBehaviour {
    const float Width = 1160, BannerHeight = 168, Gap = 22, CardScale = .5f, CardStep = 105, RowHeight = 206, TopSpace = 104;
    static readonly Color Dark = new Color(.03f, .035f, .07f, .94f), Quiet = new Color(.78f, .76f, .8f);

    // One deck in the list.
    class Entry {
        public DeckData deck;
        public RectTransform root, body;
        public MenuButton use;
        public Image arrow, frame;
        public float bodyHeight, unfolded;
        public readonly List<Tile> tiles = new List<Tile>();
    }

    // A small card that grows into its place when the deck unfolds.
    class Tile {
        public RectTransform rect;
        public CanvasGroup group;
        public float age;
    }

    readonly List<Entry> entries = new List<Entry>();
    Func<CardData, Transform, GameObject> makeFace;
    CardView championPrefab;
    ScreenLook look;
    ScrollRect scroll;
    RectTransform preview;
    CanvasGroup previewGroup;
    CardData previewed;
    Entry open;

    // MakeFace creates the picture of a card under the given parent.
    public static DeckBrowser Create(RectTransform page, CardView championPrefab, Func<CardData, Transform, GameObject> makeFace) {
        var browser = page.gameObject.AddComponent<DeckBrowser>();
        browser.look = ScreenLook.Get;
        browser.championPrefab = championPrefab;
        browser.makeFace = makeFace;
        browser.Build(page);
        return browser;
    }

    void Build(RectTransform page) {
        var view = new GameObject("List", typeof(RectTransform)).AddComponent<Image>();
        CardChoice.Fill(view.transform, page);
        view.color = Color.clear;
        var content = Box("Decks", view.transform, 0, 0);
        content.anchorMin = content.anchorMax = content.pivot = new Vector2(.5f, 1);
        scroll = view.gameObject.AddComponent<ScrollRect>();
        scroll.content = content;
        scroll.viewport = view.rectTransform;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 16;
        foreach (var deck in DeckList.Get.decks) entries.Add(MakeEntry(deck, content));

        preview = Box("Preview", page, 0, 0);
        previewGroup = preview.gameObject.AddComponent<CanvasGroup>();
        previewGroup.blocksRaycasts = false;
        previewGroup.alpha = 0;
    }

    // A box that hangs from the top middle of its parent.
    static RectTransform Box(string name, Transform parent, float y, float height) {
        var box = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        box.SetParent(parent, false);
        box.anchorMin = box.anchorMax = box.pivot = new Vector2(.5f, 1);
        box.sizeDelta = new Vector2(Width, height);
        box.anchoredPosition = new Vector2(0, -y);
        return box;
    }

    // ---------- Building the list ----------

    Entry MakeEntry(DeckData deck, RectTransform content) {
        var entry = new Entry { deck = deck, root = Box(deck.Title, content, 0, BannerHeight) };
        entry.body = Box("Cards", entry.root, BannerHeight, 0);

        var banner = Box("Banner", entry.root, 0, BannerHeight);
        var face = banner.gameObject.AddComponent<Image>();
        face.color = Dark;
        var click = banner.gameObject.AddComponent<Button>();
        click.transition = Selectable.Transition.None;
        click.onClick.AddListener(() => Toggle(entry));

        // A strip of the painting of the deck's best known champion, as alive as on its card.
        if (deck.cover) {
            const float PictureWidth = 780;
            var picture = new GameObject("Picture", typeof(RectTransform)).AddComponent<RawImage>();
            picture.transform.SetParent(banner, false);
            picture.rectTransform.sizeDelta = new Vector2(PictureWidth, BannerHeight);
            picture.rectTransform.anchoredPosition = new Vector2((Width - PictureWidth) / 2, 0);
            picture.raycastTarget = false;
            var art = deck.cover.finalForm.artwork;
            picture.texture = art.texture;
            LivingPicture.Show(picture, deck.cover.livingPicture, deck.cover.finalFormMaterial);
            float height = BannerHeight / PictureWidth * art.rect.width / art.rect.height;
            picture.uvRect = new Rect(0, Mathf.Clamp(deck.coverFocus - height / 2, 0, 1 - height), 1, height);
            var fade = ScreenLook.Add(banner, "Fade", look.fade, new Vector2((Width - PictureWidth) / 2 - PictureWidth * .2f - 1, 0), new Vector2(PictureWidth * .6f + 2, BannerHeight));
            fade.color = new Color(Dark.r, Dark.g, Dark.b, 1);
        }
        entry.frame = ScreenLook.Add(banner, "Frame", look.thinFrame, Vector2.zero, new Vector2(Width + 6, BannerHeight + 6));
        entry.frame.type = Image.Type.Sliced;

        entry.arrow = ScreenLook.Add(banner, "Gem", look.gem, new Vector2(-Width / 2 + 46, 34), Vector2.one * 30);
        entry.arrow.color = deck.cover ? deck.cover.auraColor : ScreenLook.Gold;
        ScreenLook.Add(entry.arrow.rectTransform, "Rim", look.gemRim, Vector2.zero, Vector2.one * 33);
        void Line(string words, int size, float y, Color color) =>
            look.Write(banner, words, size, new Vector2(-Width / 2 + 78 + 310, y), new Vector2(620, 40), TextAnchor.MiddleLeft, color);
        Line(deck.Title, 40, 36, ScreenLook.Cream);
        Line(deck.description, 16, -2, Quiet);
        Line(deck.cards.Count + " cards   <color=#A7A9B8>" + Contents(deck) + "</color>", 16, -38, ScreenLook.Gold);

        entry.use = MenuButton.Create(banner, "", new Vector2(190, 50), 20, () => {
            DeckList.Get.Chosen = deck;
            ShowChosen();
        });
        entry.use.Rect.anchoredPosition = new Vector2(Width / 2 - 122, 0);
        return entry;
    }

    static string Contents(DeckData deck) {
        var parts = new List<string>();
        foreach (var group in Groups(deck)) parts.Add(group.Cards.Count + " " + group.Name.ToLower().Replace("signature items", "signatures"));
        return string.Join("  •  ", parts);
    }

    struct Group { public string Name; public List<CardData> Cards; }

    // The cards of a deck by kind. Signature items are in the same order as their champions.
    static List<Group> Groups(DeckData deck) {
        var champions = deck.cards.OfType<ChampionData>().Where(c => !c.isTroop).ToList();
        var troops = deck.cards.OfType<ChampionData>().Where(c => c.isTroop);
        var items = deck.cards.OfType<EquipmentData>().ToList();
        var support = deck.cards.OfType<SupportData>().ToList();
        return new List<Group> {
            new Group { Name = "Champions", Cards = champions.Cast<CardData>().ToList() },
            new Group { Name = "Signature items", Cards = items.Where(i => i.signature).OrderBy(i => champions.FindIndex(c => c.championId == i.requiredChampionId)).Cast<CardData>().ToList() },
            new Group { Name = "Troops", Cards = troops.Cast<CardData>().ToList() },
            new Group { Name = "Equipment", Cards = items.Where(i => !i.signature).Cast<CardData>().ToList() },
            new Group { Name = "Support", Cards = support.Where(s => !s.IsField).Cast<CardData>().ToList() },
            new Group { Name = "Fields", Cards = support.Where(s => s.IsField).Cast<CardData>().ToList() }
        }.Where(g => g.Cards.Count > 0).ToList();
    }

    public void ShowChosen() {
        var chosen = DeckList.Get.Chosen;
        foreach (var entry in entries) {
            bool used = entry.deck == chosen;
            entry.use.Label.text = used ? "In use" : "Use this deck";
            entry.use.Button.interactable = !used;
            entry.frame.color = used ? Color.white : new Color(.62f, .62f, .68f);
        }
    }

    // ---------- Unfolding ----------

    void Toggle(Entry entry) {
        StopAllCoroutines();
        Preview(null, Vector2.zero);
        open = open == entry ? null : entry;
        SoundPlayer.Play(open != null ? Sound.Page : Sound.Close);
        if (open != null) StartCoroutine(Fill(open));
    }

    // Lays out the cards row by row, a few in every frame so that the menu keeps moving.
    IEnumerator Fill(Entry entry) {
        Empty(entry);
        float x = 0, y = 14;
        var rows = new List<(CardData card, Vector2 place)>();
        int most = Mathf.FloorToInt(Width / CardStep), used = 0;
        foreach (var group in Groups(entry.deck)) {
            // Small groups share a row with the one before.
            if (used > 0 && used + group.Cards.Count > most) { y += RowHeight; used = 0; }
            x = (used - most / 2f) * CardStep;
            var heading = look.Write(entry.body, group.Name + "  <color=#FFBD4D>" + group.Cards.Count + "</color>", 21, Vector2.zero, new Vector2(CardStep * group.Cards.Count, 30), TextAnchor.MiddleLeft, ScreenLook.Cream);
            Hang(heading.rectTransform, new Vector2(x + CardStep * group.Cards.Count / 2 + 6, -y - 13));
            for (int i = 0; i < group.Cards.Count; i++) {
                // A group that is too large for one row goes on in the next.
                int column = used % most;
                if (i > 0 && column == 0) y += RowHeight - 30;
                rows.Add((group.Cards[i], new Vector2((column - most / 2f + .5f) * CardStep, -y - 32 - 155 * CardScale)));
                used++;
            }
            used = (used - 1) % most + 1;
        }
        entry.bodyHeight = y + RowHeight;

        for (int i = 0; i < rows.Count; i++) {
            entry.tiles.Add(MakeTile(entry, rows[i].card, rows[i].place));
            if (i % 2 == 1) yield return null;
        }
    }

    static void Hang(RectTransform rect, Vector2 place) {
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, 1);
        rect.anchoredPosition = place;
    }

    Tile MakeTile(Entry entry, CardData card, Vector2 place) {
        var face = makeFace(card, entry.body);
        face.name = card.CardName;
        face.GetComponent<CardMotion>().BecomePicture();
        var tile = new Tile { rect = (RectTransform)face.transform, group = face.AddComponent<CanvasGroup>() };
        Hang(tile.rect, place);
        tile.rect.localScale = Vector3.zero;
        tile.group.alpha = 0;
        var hover = face.AddComponent<HoverSpot>();
        hover.Entered += () => Preview(card, tile.rect.position);
        hover.Left += () => { if (previewed == card) Preview(null, Vector2.zero); };
        return tile;
    }

    static void Empty(Entry entry) {
        entry.tiles.Clear();
        foreach (Transform child in entry.body) Destroy(child.gameObject);
    }

    // ---------- The large card ----------

    // Champions are shown in all three forms. Point is where the small card is.
    void Preview(CardData card, Vector2 point) {
        previewed = card;
        if (card) SoundPlayer.Play(Sound.CardHover);
        if (!card) return; // It fades out with what it was showing.
        foreach (Transform child in preview) Destroy(child.gameObject);
        const float Scale = 1.2f, Step = 190 * Scale + 16;
        var champion = card is ChampionData { isTroop: false } evolving ? evolving : null;
        int count = champion ? 3 : 1;
        var size = new Vector2(Step * count + 24, 310 * Scale + (champion ? 74 : 40));
        var panel = ScreenLook.Add(preview, "Panel", null, Vector2.zero, size);
        panel.color = new Color(.02f, .025f, .05f);
        look.AddFrame(panel.rectTransform, 3);
        for (int i = 0; i < count; i++) {
            GameObject face;
            var place = new Vector2((i - (count - 1) / 2f) * Step, champion ? -14 : 0);
            if (champion) {
                var view = Instantiate(championPrefab, preview);
                view.ShowForm(champion, i);
                face = view.gameObject;
                look.Write(preview, i == 0 ? "Base form" : i == 1 ? "With its signature item" : "Final form", 18, place + new Vector2(0, 155 * Scale + 18), new Vector2(Step, 30), TextAnchor.MiddleCenter, ScreenLook.Cream);
            } else face = makeFace(card, preview);
            face.GetComponent<CardMotion>().BecomePicture();
            if (face.TryGetComponent<CardLights>(out var lights)) lights.InPlay = true;
            face.transform.localScale = Vector3.one * Scale;
            ((RectTransform)face.transform).anchoredPosition = place;
        }

        // Beside the small card, on the side with more room, and always completely on the screen.
        var page = (RectTransform)transform;
        Vector2 spot = page.InverseTransformPoint(point);
        var room = page.rect.size / 2 - size / 2 - Vector2.one * 12;
        float aside = size.x / 2 + 95 * CardScale + 14;
        preview.anchorMin = preview.anchorMax = preview.pivot = Vector2.one * .5f;
        preview.sizeDelta = Vector2.zero;
        preview.anchoredPosition = new Vector2(Mathf.Clamp(spot.x + (spot.x > 0 ? -aside : aside), -room.x, room.x), Mathf.Clamp(spot.y, -room.y, room.y));
    }

    // ---------- Movement ----------

    void OnEnable() { if (look) ShowChosen(); }

    // Leaving the page folds everything up again.
    void OnDisable() {
        open = null;
        previewed = null;
        if (previewGroup) previewGroup.alpha = 0;
        foreach (var entry in entries) {
            entry.unfolded = 0;
            Empty(entry);
        }
    }

    void Update() {
        float dt = Mathf.Min(Time.unscaledDeltaTime, .05f), y = TopSpace;
        foreach (var entry in entries) {
            float before = entry.unfolded;
            entry.unfolded = Mathf.MoveTowards(entry.unfolded, entry == open ? 1 : 0, dt * 2.6f);
            if (before > 0 && entry.unfolded <= 0) Empty(entry);
            float ease = entry.unfolded * entry.unfolded * (3 - 2 * entry.unfolded);
            entry.arrow.transform.localRotation = Quaternion.Euler(0, 0, -90 * ease);
            foreach (var tile in entry.tiles) {
                // Cards appear one after the other and leave together.
                tile.age = entry == open ? Mathf.Min(1, tile.age + dt * 3.5f) : Mathf.Min(tile.age, ease);
                float grown = 1 - (1 - tile.age) * (1 - tile.age);
                tile.group.alpha = grown;
                tile.rect.localScale = Vector3.one * (CardScale * Mathf.Lerp(.8f, 1, grown));
            }
            entry.root.anchoredPosition = new Vector2(0, -y);
            float height = BannerHeight + (entry.bodyHeight + 10) * ease;
            entry.root.sizeDelta = new Vector2(Width, height);
            y += height + Gap;
        }
        scroll.content.sizeDelta = new Vector2(Width, y + 20);
        previewGroup.alpha = Mathf.MoveTowards(previewGroup.alpha, previewed ? 1 : 0, dt * 7);
    }
}
