using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// The list of decks: those the player has built, then the ready-made ones. Clicking a deck unfolds it and shows every card
// in it, and holding a card shows it large. Ready-made decks can be bought, or copied into a new one.
public class DeckBrowser : MonoBehaviour {
    const float Width = 1160, BannerHeight = 168, Gap = 22, CardScale = .5f, CardStep = 105, RowHeight = 206, TopSpace = 104, NewHeight = 66;
    static readonly Color Dark = new Color(.03f, .035f, .07f, .94f), Quiet = new Color(.78f, .76f, .8f);

    // One deck in the list.
    class Entry {
        public DeckData deck;
        public RectTransform root, body;
        public MenuButton use, remove, buy;
        public float removeUntil, buyUntil;
        public Image arrow, frame;
        public float bodyHeight, unfolded;
        public readonly List<Tile> tiles = new List<Tile>();
    }

    // A small card that grows into its place when the deck unfolds.
    class Tile {
        public RectTransform rect;
        public CanvasGroup group;
        public float age;
        // The player doesn't have the card.
        public bool missing;
    }

    readonly List<Entry> entries = new List<Entry>();
    Func<CardData, Transform, GameObject> makeFace;
    ScreenLook look;
    ScrollRect scroll;
    CardPreview preview;
    CardBubble bubble;
    Entry open;
    RectTransform newDeck, start;
    float message;
    Text told;
    Action<DeckData> edit;
    int shownVersion = -1;

    public RectTransform NewDeck => (RectTransform)newDeck.GetChild(0);

    // MakeFace creates the picture of a card under the given parent. Edit opens the deck builder.
    public static DeckBrowser Create(RectTransform page, CardView championPrefab, Func<CardData, Transform, GameObject> makeFace, Action<DeckData> edit) {
        var browser = page.gameObject.AddComponent<DeckBrowser>();
        browser.look = ScreenLook.Get;
        browser.makeFace = makeFace;
        browser.edit = edit;
        browser.Build(page, championPrefab);
        return browser;
    }

    void Build(RectTransform page, CardView championPrefab) {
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
        told = look.Write(page, "", 24, Vector2.zero, new Vector2(900, 50), TextAnchor.MiddleCenter, ScreenLook.Gold);
        told.rectTransform.anchorMin = told.rectTransform.anchorMax = new Vector2(.5f, 0);
        told.rectTransform.anchoredPosition = new Vector2(0, 40);
        told.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, .9f);
        // Over the header as well, which lies above the list.
        preview = CardPreview.Create((RectTransform)page.parent, championPrefab, makeFace);
        bubble = CardBubble.Create((RectTransform)page.parent, championPrefab, preview, makeFace);
        MakeList();
    }

    // Starts the list over, after decks or cards have changed.
    void MakeList() {
        shownVersion = Collection.Mine.Version;
        foreach (Transform child in scroll.content) Destroy(child.gameObject);
        entries.Clear();
        open = null;
        newDeck = Box("New deck", scroll.content, TopSpace, NewHeight);
        var build = MenuButton.Create(newDeck, "Build a new deck", new Vector2(420, 58), 26, OpenStart);
        build.Rect.anchoredPosition = Vector2.zero;
        foreach (var deck in Collection.Mine.Decks.Concat(DeckList.Get.decks)) entries.Add(MakeEntry(deck, scroll.content));
        ShowChosen();
    }

    // ---------- A new deck ----------

    // The choice what a new deck begins with: nothing, or the cards the player has of a ready-made one.
    void OpenStart() {
        CloseStart();
        var page = (RectTransform)transform;
        start = new GameObject("New deck", typeof(RectTransform)).GetComponent<RectTransform>();
        CardChoice.Fill(start, page);
        var cover = start.gameObject.AddComponent<Image>();
        cover.color = new Color(0, 0, 0, .72f);
        var away = start.gameObject.AddComponent<Button>();
        away.transition = Selectable.Transition.None;
        away.onClick.AddListener(() => CloseStart());
        var choices = new List<DeckData> { null };
        choices.AddRange(DeckList.Get.decks);
        int columns = 4;
        var tile = new Vector2(236, 156);
        var size = new Vector2(1030, 640);
        if (Phone.On) {
            // Lower, and wider if there is room.
            size.y -= 800 - Phone.HeightOf(page);
            columns = Mathf.Clamp(Mathf.FloorToInt((page.rect.width - 2 * Phone.EdgeOf(page) - 40) / (tile.x + 14)), 4, 6);
            size.x = columns * (tile.x + 14) + 30;
            tile.y = Mathf.Min(156, (size.y - 124) / Mathf.Ceil(choices.Count / (float)columns) - 12);
        }
        var panel = ScreenLook.Add(start, "Panel", null, new Vector2(0, -36), size);
        panel.color = new Color(.03f, .035f, .07f);
        panel.raycastTarget = true;
        look.AddFrame(panel.rectTransform, 3);
        look.AddCrest(panel.rectTransform);
        look.Write(panel.transform, "Build a new deck", 34, new Vector2(0, size.y / 2 - 44), new Vector2(700, 46), TextAnchor.MiddleCenter, ScreenLook.Cream);
        look.Write(panel.transform, "Begin with nothing, or copy a ready-made deck. A copy has all of its cards that are yours.", 17, new Vector2(0, size.y / 2 - 82), new Vector2(900, 28), TextAnchor.MiddleCenter, Quiet);
        var close = MenuButton.Create(panel.transform, "Close", new Vector2(110, 38), 17, () => CloseStart());
        close.Rect.anchoredPosition = new Vector2(size.x / 2 - 72, size.y / 2 - 36);

        for (int i = 0; i < choices.Count; i++) {
            var place = new Vector2((i % columns - (columns - 1) / 2f) * (tile.x + 14), size.y / 2 - 112 - tile.y / 2 - i / columns * (tile.y + 12));
            AddStart(panel.rectTransform, choices[i], place, tile);
        }
        SoundPlayer.Play(Sound.Page);
    }

    void AddStart(RectTransform panel, DeckData deck, Vector2 place, Vector2 size) {
        var tile = ScreenLook.Add(panel, deck ? deck.Title : "Empty", null, place, size);
        tile.color = Dark;
        tile.raycastTarget = true;
        int have = deck ? Collection.Mine.CountOf(deck) : 0;
        if (deck && deck.cover) {
            var picture = new GameObject("Picture", typeof(RectTransform)).AddComponent<RawImage>();
            picture.transform.SetParent(tile.transform, false);
            picture.rectTransform.sizeDelta = size;
            picture.raycastTarget = false;
            var art = deck.cover.finalForm.artwork;
            picture.texture = art.texture;
            float height = size.y / size.x * art.rect.width / art.rect.height;
            picture.uvRect = new Rect(0, Mathf.Clamp(deck.coverFocus - height / 2, 0, 1 - height), 1, height);
            picture.color = have > 0 ? Color.white : new Color(.35f, .35f, .4f);
        }
        float high = Phone.On ? 64 : 58;
        var plate = ScreenLook.Add(tile.rectTransform, "Plate", null, new Vector2(0, deck ? -size.y / 2 + high / 2 : 0), new Vector2(size.x, high));
        plate.color = deck ? new Color(.015f, .02f, .045f, .88f) : Color.clear;
        Phone.Fit(look.Write(plate.transform, deck ? deck.Title : "Empty deck", 22, new Vector2(0, Phone.On ? 15 : 11), new Vector2(size.x - 16, 32), TextAnchor.MiddleCenter, ScreenLook.Cream), 15);
        Phone.Fit(look.Write(plate.transform, !deck ? "Choose every card yourself" : have == deck.cards.Count ? "All " + have + " cards" : "Your " + have + " of " + deck.cards.Count + " cards", 15,
            new Vector2(0, -14), new Vector2(size.x - 16, Phone.On ? 28 : 24), TextAnchor.MiddleCenter, have > 0 || !deck ? Quiet : new Color(1, .6f, .5f)), 15);
        var frame = ScreenLook.Add(tile.rectTransform, "Frame", look.thinFrame, Vector2.zero, size + Vector2.one * 6);
        frame.type = Image.Type.Sliced;
        var calm = new Color(.55f, .55f, .62f);
        frame.color = calm;
        var hover = tile.gameObject.AddComponent<HoverSpot>();
        hover.Entered += () => frame.color = new Color(1, .84f, .5f);
        hover.Left += () => frame.color = calm;
        var button = tile.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.onClick.AddListener(() => {
            if (deck && have == 0) { SoundPlayer.Play(Sound.Denied); return; }
            CloseStart();
            SoundPlayer.Play(Sound.CardShuffle);
            Edit(Collection.Mine.AddDeck(deck));
        });
    }

    // True when there was something to close.
    public bool CloseStart() {
        if (!start) return false;
        start.gameObject.SetActive(false);
        Destroy(start.gameObject);
        start = null;
        return true;
    }

    void Purchase(Entry entry) {
        int lacking = Collection.Mine.PriceOf(entry.deck) - Collection.Mine.Crystals;
        if (lacking > 0) {
            SoundPlayer.Play(Sound.Denied);
            Tell("You need " + lacking.ToString("N0") + " more crystals. You earn them with every match.");
            return;
        }
        // Buying takes two clicks.
        if (Time.unscaledTime > entry.buyUntil) { entry.buyUntil = Time.unscaledTime + 3; return; }
        if (!Collection.Mine.Purchase(entry.deck)) return;
        SoundPlayer.Play(Sound.RevealSuper);
        float place = scroll.verticalNormalizedPosition;
        MakeList();
        scroll.verticalNormalizedPosition = place;
        Tell(entry.deck.Title + " is yours now, with all " + entry.deck.cards.Count + " cards.");
    }

    void Tell(string words) {
        told.text = words;
        message = 4;
    }

    // Null when there is no room for another deck.
    void Edit(DeckData deck) {
        if (deck) edit(deck);
        else { SoundPlayer.Play(Sound.Denied); Tell("You have " + Collection.MostDecks + " decks already. Delete one first."); }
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
            // The larger words of a phone reach further into the painting, so it is darker behind them.
            if (Phone.On) ScreenLook.Add(banner, "Deep fade", look.fade, new Vector2((Width - PictureWidth) / 2 - 1, 0), new Vector2(PictureWidth + 2, BannerHeight)).color = fade.color;
        }
        entry.frame = ScreenLook.Add(banner, "Frame", look.thinFrame, Vector2.zero, new Vector2(Width + 6, BannerHeight + 6));
        entry.frame.type = Image.Type.Sliced;

        entry.arrow = ScreenLook.Add(banner, "Gem", look.gem, new Vector2(-Width / 2 + 46, 34), Vector2.one * 30);
        entry.arrow.color = deck.cover ? deck.cover.auraColor : ScreenLook.Gold;
        ScreenLook.Add(entry.arrow.rectTransform, "Rim", look.gemRim, Vector2.zero, Vector2.one * 33);
        // The small lines are larger on a phone and take all the room up to the button.
        void Line(string words, int size, float y, Color color) {
            float room = Phone.On && size < 27 ? 800 : 620;
            Phone.Fit(look.Write(banner, words, size, new Vector2(-Width / 2 + 78 + room / 2, y), new Vector2(room, Phone.On ? size < 27 ? 32 : 52 : 40), TextAnchor.MiddleLeft, color), 15);
        }
        Line(deck.Title, 40, Phone.On ? 42 : 36, ScreenLook.Cream);
        Line(deck.IsOwn ? "Your own deck" + (deck.Problems().Count > 0 ? "   <color=#FF8C6B>" + deck.Problems()[0] + "</color>" : "") : deck.description, 16, Phone.On ? -4 : -2, Quiet);
        int have = Collection.Mine.CountOf(deck);
        Line((have < deck.cards.Count ? have + " of " + deck.cards.Count + " cards" : deck.cards.Count + " cards") + "   <color=#" + (Phone.On ? "D6D7E2" : "A7A9B8") + ">" + Contents(deck) + "</color>", 16, -38, ScreenLook.Gold);

        entry.use = MenuButton.Create(banner, "", new Vector2(190, 50), 20, () => {
            DeckList.Get.Chosen = deck;
            ShowChosen();
        });
        entry.use.Rect.anchoredPosition = new Vector2(Width / 2 - 122, 31);
        if (deck.IsOwn) {
            var change = MenuButton.Create(banner, "Change", new Vector2(92, 44), 17, () => Edit(deck));
            change.Rect.anchoredPosition = new Vector2(Width / 2 - 171, -31);
            entry.remove = MenuButton.Create(banner, "", new Vector2(92, 44), 17, () => {
                // Deleting a deck takes two clicks.
                if (Time.unscaledTime > entry.removeUntil) { entry.removeUntil = Time.unscaledTime + 3; return; }
                Collection.Mine.RemoveDeck(deck);
                SoundPlayer.Play(Sound.CardDiscard);
                MakeList();
            });
            entry.remove.Rect.anchoredPosition = new Vector2(Width / 2 - 73, -31);
        } else if (have < deck.cards.Count) {
            entry.use.gameObject.SetActive(false);
            int price = Collection.Mine.PriceOf(deck);
            entry.buy = MenuButton.Create(banner, "Purchase", new Vector2(190, 74), 23, () => Purchase(entry), price.ToString("N0"));
            entry.buy.Rect.anchoredPosition = new Vector2(Width / 2 - 122, 0);
            entry.buy.Note.fontSize = 20;
            entry.buy.Note.font = look.heading;
            entry.buy.Note.color = price <= Collection.Mine.Crystals ? new Color(.62f, .9f, 1) : new Color(1, .6f, .5f);
            entry.buy.Note.rectTransform.anchoredPosition = new Vector2(13, -17);
            ScreenLook.Add(entry.buy.Rect, "Crystal", look.crystal, new Vector2(-34, -17), Vector2.one * 30);
        } else entry.use.Rect.anchoredPosition = new Vector2(Width / 2 - 122, 0);
        return entry;
    }

    static string Contents(DeckData deck) {
        var parts = new List<string>();
        foreach (var group in Groups(deck)) {
            string name = group.Name.ToLower().Replace("signature items", "signatures");
            parts.Add(group.Cards.Count + " " + (group.Cards.Count == 1 ? name.TrimEnd('s') : name));
        }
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
            bool usable = Collection.Mine.CanUse(entry.deck);
            entry.use.Label.text = used ? "In use" : usable ? "Use this deck" : "Not ready";
            entry.use.Button.interactable = !used && usable;
            entry.frame.color = used ? Color.white : new Color(.62f, .62f, .68f);
        }
    }

    // ---------- Unfolding ----------

    void Toggle(Entry entry) {
        StopAllCoroutines();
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
        // Here a look at the details needs no holding.
        var spot = HoldSpot.Create(face, card, preview, new Vector2(190, 310));
        if (Phone.On) spot.Clicked = () => preview.Show(card);
        else spot.Pointed = on => {
            if (on) bubble.Point(card, tile.rect); else bubble.Leave(card);
        };
        tile.missing = !Collection.Mine.Has(card);
        return tile;
    }

    static void Empty(Entry entry) {
        entry.tiles.Clear();
        foreach (Transform child in entry.body) Destroy(child.gameObject);
    }

    // ---------- Movement ----------

    void OnEnable() {
        if (!look) return;
        if (shownVersion != Collection.Mine.Version) MakeList();
        else ShowChosen();
    }

    // Leaving the page folds everything up again.
    void OnDisable() {
        open = null;
        CloseStart();
        if (bubble) bubble.Clear();
        message = 0;
        foreach (var entry in entries) {
            entry.unfolded = 0;
            Empty(entry);
        }
    }

    void Update() {
        float dt = Mathf.Min(Time.unscaledDeltaTime, .05f), y = TopSpace + NewHeight + Gap - 8;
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
                tile.group.alpha = grown * (tile.missing ? .3f : 1);
                tile.rect.localScale = Vector3.one * (CardScale * Mathf.Lerp(.8f, 1, grown));
            }
            if (entry.buy) entry.buy.Label.text = Time.unscaledTime < entry.buyUntil ? "Sure?" : "Purchase";
            if (entry.remove) entry.remove.Label.text = Time.unscaledTime < entry.removeUntil ? "Sure?" : "Delete";
            entry.root.anchoredPosition = new Vector2(0, -y);
            float height = BannerHeight + (entry.bodyHeight + 10) * ease;
            entry.root.sizeDelta = new Vector2(Width, height);
            y += height + Gap;
        }
        scroll.content.sizeDelta = new Vector2(Width, y + 20);
        message = Mathf.Max(0, message - dt);
        var color = told.color;
        color.a = Mathf.Clamp01(message * 2);
        told.color = color;
    }
}
