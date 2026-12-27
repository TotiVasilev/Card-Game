using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Pages of cards to choose from, with buttons for the kind, for cards the player has or doesn't have, and for the faction.
// Holding a card shows it large, and wiping to a side turns the page.
public class CardGrid : MonoBehaviour, IScrollHandler, IBeginDragHandler, IDragHandler, IEndDragHandler {
    // Marks that a card can get.
    public struct Mark {
        public string Words;
        public Color Color;
        // Darkens the card: a lot for cards that are missing, and a little for those that are in use.
        public bool Dim, Used;
    }

    class Tile {
        public RectTransform rect;
        public CanvasGroup group;
        public Text words;
        public Image plate, catcher;
        public CardData card;
        public float age;
    }

    static readonly Vector2 CardSize = new Vector2(190, 310);

    public Action<CardData> Clicked;
    // What a card gets written under it. Called again by Refresh.
    public Func<CardData, Mark> MarkOf = c => default;
    // Which cards belong here at all.
    public Func<CardData, bool> Belongs = c => true;
    // What the line under the cards says about how many of the chosen ones are owned.
    public Func<int, int, string> CountWords = (have, all) => "You have " + have + " of " + all;
    // What counts as owned.
    public Func<CardData, bool> Owned = c => Collection.Mine.Has(c);
    public bool ShowsOwned { get; private set; } = true;
    public bool ShowsMissing { get; private set; } = true;

    readonly List<Tile> tiles = new List<Tile>();
    readonly List<MenuButton> kindButtons = new List<MenuButton>();
    ScreenLook look;
    Func<CardData, Transform, GameObject> makeFace;
    CardPreview preview;
    RectTransform area, cards;
    readonly List<MenuButton> factionButtons = new List<MenuButton>();
    MenuButton both, owned, missing, before, after;
    Text pageText, emptyText, countText;
    List<CardData> fitting = new List<CardData>();
    List<string> factions;
    int columns, rows, page, faction, kind = -1, laid;
    bool choosesOwned;
    float scale;
    int PageSize => columns * rows;
    int Pages => Mathf.Max(1, Mathf.CeilToInt(fitting.Count / (float)PageSize));

    // The grid fills its area: the buttons on top, the cards in the middle and the pages at the bottom. Kinds are the kinds
    // of cards to choose from; without any there is only the faction. ChoosesOwned adds buttons for owned and missing cards.
    public static CardGrid Create(RectTransform area, int columns, int rows, IEnumerable<int> kinds, CardPreview preview, Func<CardData, Transform, GameObject> makeFace, bool choosesOwned = false) {
        var grid = area.gameObject.AddComponent<CardGrid>();
        grid.look = ScreenLook.Get;
        grid.area = area;
        grid.columns = columns;
        grid.rows = rows;
        grid.preview = preview;
        grid.makeFace = makeFace;
        grid.choosesOwned = choosesOwned;
        grid.Build(kinds.ToList());
        return grid;
    }

    void Build(List<int> kinds) {
        // Catches the mouse wheel between the cards.
        area.gameObject.AddComponent<Image>().color = Color.clear;
        // On a phone the buttons are as large as the room allows.
        float width = area.rect.width, grow = Phone.On ? Mathf.Clamp(width / 866, 1, 1.25f) : 1, high = Phone.On ? 46 : 36, top = area.rect.height / 2 - high / 2 - 2;
        var names = new[] { "Champions", "Signatures", "Troops", "Items", "Support", "Fields" };
        float wide = (choosesOwned ? 86 : 100) * grow;
        float x = -width / 2;
        if (kinds.Count > 1) {
            void AddKind(string words, int number) {
                var button = MenuButton.Create(area, words, new Vector2(number < 0 ? 50 * grow : wide, high), Mathf.RoundToInt((choosesOwned ? 14 : 15) * grow), () => { kind = kind == number ? -1 : number; page = 0; Refresh(); });
                float half = button.Rect.sizeDelta.x / 2;
                button.Rect.anchoredPosition = new Vector2(x + half, top);
                button.name = "Kind " + number;
                x += half * 2 + 4;
                kindButtons.Add(button);
            }
            AddKind("All", -1);
            foreach (int number in kinds) AddKind(names[number], number);
        }
        if (choosesOwned) {
            // Exactly one of the three is on. They work together with whatever kind and faction is chosen.
            MenuButton AddChoice(string words, float place, bool ownedOnes, bool missingOnes) {
                var button = MenuButton.Create(area, words, new Vector2(82 * grow, high), Mathf.RoundToInt(15 * grow), () => { ShowOnly(ownedOnes, missingOnes); Refresh(); });
                button.Rect.anchoredPosition = new Vector2(width / 2 - place * grow, top);
                return button;
            }
            both = AddChoice("Both", 213, true, true);
            owned = AddChoice("Owned", 127, true, false);
            missing = AddChoice("Missing", 41, false, true);
        }

        // One button with a portrait for every faction. A second click shows all of them again.
        factions = DeckList.Get.decks.Select(CardCatalog.FactionOf).Distinct().ToList();
        bool ownRow = kinds.Count > 1;
        // A phone has room for the pages beside the kinds, which leaves more for the cards.
        bool pagesOnTop = Phone.On && ownRow && !choosesOwned;
        float reach = ownRow || !choosesOwned ? width : width - 268 * grow, each = Mathf.Min(150, reach / factions.Count);
        if (ownRow) top -= high + 8;
        for (int i = 0; i < factions.Count; i++) {
            int number = i + 1;
            var button = MenuButton.Create(area, "", new Vector2(each - 4, Phone.On ? 46 : 40), 13, () => { faction = faction == number ? 0 : number; page = 0; Refresh(); });
            button.name = "Faction " + factions[i];
            button.Rect.anchoredPosition = new Vector2(-width / 2 + each * (i + .5f), top);
            var deck = DeckList.Get.decks.Find(d => CardCatalog.FactionOf(d) == factions[number - 1]);
            button.Label.text = factions[i];
            // In a narrow button the name needs all the room, so it stands there without a portrait.
            bool narrow = each < 96;
            button.Label.rectTransform.anchoredPosition = new Vector2(narrow ? 0 : 16, 1);
            button.Label.rectTransform.sizeDelta = new Vector2(narrow ? each - 24 : each - 48, 38);
            button.Label.horizontalOverflow = HorizontalWrapMode.Wrap;
            if (narrow) button.Label.fontSize = 12;
            button.Label.lineSpacing = .85f;
            // Without room for a name that can be read on a phone, a larger portrait stands alone.
            bool alone = Phone.On && each < 125 && deck.cover;
            button.Label.enabled = !alone;
            Phone.Fit(button.Label, 14);
            if (alone || !narrow) AddPortrait(button.Rect, deck.cover, new Vector2(alone ? 0 : -each / 2 + 25, 0), alone ? 38 : 30);
            button.gameObject.AddComponent<CanvasGroup>();
            factionButtons.Add(button);
        }

        cards = new GameObject("Cards", typeof(RectTransform)).GetComponent<RectTransform>();
        cards.SetParent(area, false);
        var size = new Vector2(width, area.rect.height - (Phone.On ? ownRow ? 106 : 50 : ownRow ? 84 : 40) - (pagesOnTop ? 0 : Phone.On ? 52 : 44));
        cards.sizeDelta = size;
        cards.anchoredPosition = new Vector2(0, pagesOnTop ? -53 : Phone.On ? ownRow ? -27 : 1 : ownRow ? -20 : 2);
        // More cards side by side on a wide screen.
        if (Phone.On) columns = Mathf.Max(columns, Mathf.FloorToInt(width / ((size.y / rows - 32) / CardSize.y * CardSize.x + 12)));
        scale = Mathf.Min((size.x / columns - 8) / CardSize.x, (size.y / rows - (Phone.On ? 32 : 26)) / CardSize.y);

        before = MenuButton.Create(area, "<", new Vector2(Phone.On ? 96 : 64, high), 20, () => Turn(-1));
        after = MenuButton.Create(area, ">", new Vector2(Phone.On ? 96 : 64, high), 20, () => Turn(1));
        before.Rect.anchoredPosition = new Vector2(-110, -area.rect.height / 2 + high / 2);
        after.Rect.anchoredPosition = new Vector2(110, -area.rect.height / 2 + high / 2);
        pageText = look.Write(area, "", 18, new Vector2(0, -area.rect.height / 2 + high / 2), new Vector2(150, 30), TextAnchor.MiddleCenter, ScreenLook.Cream);
        countText = look.Write(area, "", 16, new Vector2(-width / 2 + 134, -area.rect.height / 2 + high / 2), new Vector2(260, 30), TextAnchor.MiddleLeft, new Color(.72f, .72f, .78f));
        countText.font = look.body;
        if (pagesOnTop) {
            var corner = new Vector2(width / 2 - 158, area.rect.height / 2 - high / 2 - 2);
            before.Rect.anchoredPosition = corner - new Vector2(110, 0);
            after.Rect.anchoredPosition = corner + new Vector2(110, 0);
            pageText.rectTransform.anchoredPosition = corner;
        }
        emptyText = look.Write(area, "", 22, Vector2.zero, new Vector2(500, 80), TextAnchor.MiddleCenter, new Color(.72f, .72f, .78f));
    }

    // The face of a champion in a small square.
    static void AddPortrait(RectTransform parent, ChampionData champion, Vector2 place, float size) {
        if (!champion) return;
        var picture = new GameObject("Portrait", typeof(RectTransform)).AddComponent<RawImage>();
        picture.transform.SetParent(parent, false);
        picture.raycastTarget = false;
        picture.rectTransform.sizeDelta = Vector2.one * size;
        picture.rectTransform.anchoredPosition = place;
        var texture = champion.baseForm.artwork.texture;
        picture.texture = texture;
        float wide = Mathf.Min(1, champion.faceSize), high = wide * texture.width / texture.height;
        picture.uvRect = new Rect(Mathf.Clamp(champion.face.x - wide / 2, 0, 1 - wide), Mathf.Clamp(1 - champion.face.y - high / 2, 0, 1 - high), wide, high);
        var frame = ScreenLook.Add(picture.rectTransform, "Frame", ScreenLook.Get.thinFrame, Vector2.zero, Vector2.one * (size + 3));
        frame.type = Image.Type.Sliced;
    }

    // Shows all kinds of all factions again.
    public void StartOver(bool ownedOnes, bool missingOnes) {
        kind = -1;
        faction = 0;
        ShowOnly(ownedOnes, missingOnes);
    }

    // Chooses between owned and missing cards. The kind and the faction stay.
    public void ShowOnly(bool ownedOnes, bool missingOnes) {
        ShowsOwned = ownedOnes;
        ShowsMissing = missingOnes;
        page = 0;
    }

    void Turn(int step) {
        int next = Mathf.Clamp(page + step, 0, Pages - 1);
        if (next == page) return;
        page = next;
        SoundPlayer.Play(Sound.Page);
        Refresh();
    }

    public void OnScroll(PointerEventData e) {
        if (Mathf.Abs(e.scrollDelta.y) > .01f) Turn(e.scrollDelta.y > 0 ? -1 : 1);
    }

    public void OnBeginDrag(PointerEventData e) => preview.Release();
    public void OnDrag(PointerEventData e) { }

    public void OnEndDrag(PointerEventData e) {
        var way = e.position - e.pressPosition;
        if (Mathf.Abs(way.x) > Screen.height * .07f && Mathf.Abs(way.x) > Mathf.Abs(way.y)) Turn(way.x < 0 ? 1 : -1);
    }

    // Shows the page with this card, whatever is chosen above.
    public void GoTo(CardData card) {
        kind = -1;
        faction = 0;
        Collect();
        page = Mathf.Max(0, fitting.IndexOf(card)) / PageSize;
        Refresh();
    }

    // Equipment and support cards belong to no faction, so that choice doesn't count for them.
    bool FitsEveryone => kind == 3 || kind == 4;

    void Collect() {
        string wanted = faction == 0 || FitsEveryone ? null : factions[faction - 1];
        var chosen = CardCatalog.All.Where(c => Belongs(c) && (kind < 0 || CardCatalog.KindOf(c) == kind) && (wanted == null || CardCatalog.FactionOf(c) == wanted)).ToList();
        if (choosesOwned) {
            countText.text = CountWords(chosen.Count(Owned), chosen.Count);
            chosen.RemoveAll(c => Owned(c) ? !ShowsOwned : !ShowsMissing);
        }
        fitting = CardCatalog.Sorted(chosen).ToList();
    }

    // Brings the cards and their marks up to date. Cards that stay on the page don't move.
    public void Refresh() {
        Collect();
        page = Mathf.Clamp(page, 0, Pages - 1);
        for (int i = 0; i < kindButtons.Count; i++) kindButtons[i].Chosen = kindButtons[i].name == "Kind " + kind;
        for (int i = 0; i < factionButtons.Count; i++) {
            factionButtons[i].Chosen = faction == i + 1 && !FitsEveryone;
            factionButtons[i].Button.interactable = !FitsEveryone;
            factionButtons[i].GetComponent<CanvasGroup>().alpha = FitsEveryone ? .35f : 1;
        }
        if (choosesOwned) {
            both.Chosen = ShowsOwned && ShowsMissing;
            owned.Chosen = ShowsOwned && !ShowsMissing;
            missing.Chosen = ShowsMissing && !ShowsOwned;
        }
        pageText.text = (page + 1) + " / " + Pages;
        before.Button.interactable = page > 0;
        after.Button.interactable = page < Pages - 1;
        emptyText.text = fitting.Count > 0 ? "" : choosesOwned && ShowsOwned ? "You don't have any of these yet" : "You have all of these already";

        var wanted = fitting.Skip(page * PageSize).Take(PageSize).ToList();
        if (!wanted.SequenceEqual(tiles.Select(t => t.card))) {
            preview.Release();
            // Those that were chosen a moment ago may not be there yet.
            foreach (var tile in tiles) if (tile.rect) Destroy(tile.rect.gameObject);
            tiles.Clear();
            foreach (var card in wanted) tiles.Add(new Tile { card = card });
            laid = 0;
        }
        foreach (var tile in tiles) if (tile.rect) Dress(tile);
    }

    Vector2 PlaceOf(int index) {
        var step = new Vector2(cards.rect.width / columns, cards.rect.height / rows);
        return new Vector2((index % columns - (columns - 1) / 2f) * step.x, ((rows - 1) / 2f - index / columns) * step.y + 9);
    }

    void Lay(Tile tile, int index) {
        var spot = new GameObject(tile.card.CardName, typeof(RectTransform));
        tile.rect = (RectTransform)spot.transform;
        tile.rect.SetParent(cards, false);
        tile.rect.anchoredPosition = PlaceOf(index);
        tile.rect.sizeDelta = CardSize * scale;
        tile.group = spot.AddComponent<CanvasGroup>();
        tile.group.alpha = 0;
        var face = makeFace(tile.card, tile.rect);
        face.GetComponent<CardMotion>().BecomePicture();
        face.transform.localScale = Vector3.one * scale;
        ((RectTransform)face.transform).anchoredPosition = Vector2.zero;
        foreach (var part in face.GetComponentsInChildren<Graphic>()) part.raycastTarget = false;

        tile.catcher = ScreenLook.Add(tile.rect, "Catcher", null, Vector2.zero, CardSize * scale);
        tile.catcher.color = Color.clear;
        tile.catcher.raycastTarget = true;
        tile.plate = ScreenLook.Add(tile.rect, "Plate", null, new Vector2(0, -CardSize.y * scale / 2 - 11), new Vector2(CardSize.x * scale - 14, 21));
        tile.words = look.Write(tile.plate.transform, "", 14, new Vector2(0, 1), new Vector2(CardSize.x * scale + 20, 22), TextAnchor.MiddleCenter, Color.white);
        var card = tile.card;
        HoldSpot.Create(tile.catcher.gameObject, card, preview, CardSize * scale).Clicked = () => Clicked?.Invoke(card);
        Dress(tile);
    }

    void Dress(Tile tile) {
        var mark = MarkOf(tile.card);
        tile.words.text = mark.Words ?? "";
        tile.words.color = mark.Color;
        tile.plate.color = string.IsNullOrEmpty(mark.Words) ? Color.clear : new Color(.02f, .025f, .05f, .9f);
        foreach (var part in tile.rect.GetComponentsInChildren<CanvasGroup>()) if (part != tile.group) part.alpha = 1;
        var face = tile.rect.GetChild(0).gameObject;
        if (!face.TryGetComponent<CanvasGroup>(out var faded)) faded = face.AddComponent<CanvasGroup>();
        faded.alpha = mark.Dim ? .3f : mark.Used ? .6f : 1;
    }

    // Where the card is on the screen right now, or null when it is on another page.
    public Vector3? PositionOf(CardData card) => tiles.Find(t => t.card == card && t.rect) is { } tile ? tile.rect.position : null;

    void Update() {
        float dt = Mathf.Min(Time.unscaledDeltaTime, .05f);
        // A few cards in every frame, so that the screen keeps moving.
        for (int i = 0; i < 2 && laid < tiles.Count; i++, laid++) Lay(tiles[laid], laid);
        for (int i = 0; i < laid; i++) {
            var tile = tiles[i];
            if (tile.age >= 1) continue;
            tile.age = Mathf.Min(1, tile.age + dt * 5);
            float grown = 1 - (1 - tile.age) * (1 - tile.age);
            tile.group.alpha = grown;
            tile.rect.localScale = Vector3.one * Mathf.Lerp(.85f, 1, grown);
        }
        var keyboard = Keyboard.current;
        if (keyboard == null || preview.IsOpen) return;
        if (keyboard.rightArrowKey.wasPressedThisFrame) Turn(1);
        if (keyboard.leftArrowKey.wasPressedThisFrame) Turn(-1);
    }

    // Nothing stays in memory while the page is closed.
    void OnDisable() {
        foreach (var tile in tiles) if (tile.rect) Destroy(tile.rect.gameObject);
        tiles.Clear();
        laid = 0;
    }
}
