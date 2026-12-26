using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

// The screen where the player puts a deck together: their cards on the left, the deck on the right. A click on a card
// adds it, a click in the list takes it out again, and holding a card shows it large. Every change is kept at once.
public class DeckBuilder : MonoBehaviour {
    const float HeadingHeight = 24;
    // A finger needs larger rows.
    static float ListWidth => Phone.On ? 370 : 330;
    static float RowHeight => Phone.On ? 36 : 21;
    static readonly Color Quiet = new Color(.72f, .72f, .78f), Wrong = new Color(1, .55f, .42f), Fine = new Color(.62f, .9f, .6f);

    public DeckData Deck { get; private set; }

    Func<CardData, Transform, GameObject> makeFace;
    ScreenLook look;
    CardGrid grid;
    CardPreview preview;
    NameField title;
    Text count, state;
    Image bar;
    MenuButton clear, use;
    RectTransform list, panel;
    ScrollRect scroll;
    float clearUntil;
    CardData flashed;
    readonly List<(Image row, float until)> flashes = new List<(Image, float)>();

    public static DeckBuilder Create(RectTransform page, CardView championPrefab, Func<CardData, Transform, GameObject> makeFace, Action done) {
        var builder = page.gameObject.AddComponent<DeckBuilder>();
        builder.look = ScreenLook.Get;
        builder.makeFace = makeFace;
        builder.Build(page, championPrefab, done);
        return builder;
    }

    // What the screen says on the first visit.
    public Coach.Step[] Hints() => new[] {
        new Coach.Step { Title = "Your cards", Words = "Click a card to put it into the deck, and hold it to read it. The buttons above show one kind, the cards you own or the ones you miss, and only one archetype if you like.", Spots = new[] { (RectTransform)grid.transform } },
        new Coach.Step { Title = "Your deck", Words = "A deck has " + DeckData.MinCards + " to " + DeckData.MaxCards + " cards, only one of each, and at least one champion. A smaller deck draws its best cards more often. Everything is saved at once.", Spots = new[] { panel } }
    };

    void Build(RectTransform page, CardView championPrefab, Action done) {
        float Height = Phone.HeightOf(page) - 104;
        // The whole width of a phone is used.
        float half = Phone.On ? page.rect.width / 2 - Phone.EdgeOf(page) - 18 : 621, wide = Phone.On ? half * 2 - ListWidth - 20 : 890;
        var left = new GameObject("Cards", typeof(RectTransform)).GetComponent<RectTransform>();
        left.SetParent(page, false);
        left.sizeDelta = new Vector2(wide, Height);
        left.anchoredPosition = new Vector2(Phone.On ? wide / 2 - half : -172, -44);

        var board = ScreenLook.Add(page, "Deck", null, new Vector2(half - ListWidth / 2, -44), new Vector2(ListWidth, Height));
        board.color = new Color(.03f, .035f, .07f, .94f);
        panel = board.rectTransform;
        look.AddFrame(panel, 3);
        title = NameField.Create(panel, new Vector2(0, Height / 2 - 30), new Vector2(ListWidth - 24, 38), DeckData.LongestTitle);
        title.Changed += name => { Deck.displayName = name; Collection.Mine.KeepDeck(Deck); };
        count = look.Write(panel.transform, "", 20, new Vector2(0, Height / 2 - 78), new Vector2(ListWidth - 24, 28), TextAnchor.MiddleCenter, ScreenLook.Cream);
        var trough = ScreenLook.Add(panel, "Trough", null, new Vector2(0, Height / 2 - 96), new Vector2(ListWidth - 40, 5));
        trough.color = new Color(1, 1, 1, .1f);
        bar = ScreenLook.Add(trough.rectTransform, "Bar", null, Vector2.zero, Vector2.zero);
        bar.rectTransform.anchorMin = Vector2.zero;
        bar.rectTransform.offsetMin = bar.rectTransform.offsetMax = Vector2.zero;
        // Marks the smallest size a deck can have.
        var mark = ScreenLook.Add(trough.rectTransform, "Least", null, new Vector2((ListWidth - 40) * ((float)DeckData.MinCards / DeckData.MaxCards - .5f), 0), new Vector2(2, 11));
        mark.color = ScreenLook.Gold;
        state = look.Write(panel.transform, "", 14, new Vector2(0, Height / 2 - 114), new Vector2(ListWidth - 20, 24), TextAnchor.MiddleCenter, Quiet);

        const float Top = 128, Bottom = 112;
        var view = ScreenLook.Add(panel, "List", null, new Vector2(0, (Bottom - Top) / 2), new Vector2(ListWidth - 16, Height - Top - Bottom));
        view.color = Color.clear;
        view.raycastTarget = true;
        view.gameObject.AddComponent<RectMask2D>();
        list = new GameObject("Rows", typeof(RectTransform)).GetComponent<RectTransform>();
        list.SetParent(view.transform, false);
        list.anchorMin = list.anchorMax = list.pivot = new Vector2(.5f, 1);
        scroll = view.gameObject.AddComponent<ScrollRect>();
        scroll.content = list;
        scroll.viewport = view.rectTransform;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 16;

        MenuButton Add(string words, Vector2 position, float width, Action click) {
            var button = MenuButton.Create(panel.transform, words, new Vector2(width, 42), 17, click);
            button.Rect.anchoredPosition = position;
            return button;
        }
        Add("Fill it up", new Vector2(-79, -Height / 2 + 80), 148, FillUp);
        clear = Add("Empty it", new Vector2(79, -Height / 2 + 80), 148, Clear);
        use = Add("Use this deck", new Vector2(0, -Height / 2 + 32), 306, () => {
            DeckList.Get.Chosen = Deck;
            done();
        });

        preview = CardPreview.Create(page, championPrefab, makeFace);
        grid = CardGrid.Create(left, 5, 2, Enumerable.Range(0, 6), preview, makeFace, true);
        grid.MarkOf = MarkOf;
        grid.Clicked = Toggle;
    }

    // Opens the screen for a deck. Call it while the page is visible.
    public void Open(DeckData deck) {
        Deck = deck;
        grid.StartOver(true, false);
        clearUntil = 0;
        title.Value = deck.Title;
        scroll.verticalNormalizedPosition = 1;
        Show();
    }

    CardGrid.Mark MarkOf(CardData card) {
        if (!Collection.Mine.Has(card)) return new CardGrid.Mark { Words = "Not yours yet", Color = Quiet, Dim = true };
        if (Deck.cards.Contains(card)) return new CardGrid.Mark { Words = "In the deck", Color = Fine, Used = true };
        if (PartnerOf(card) is { } partner && Deck.cards.Contains(partner)) return new CardGrid.Mark { Words = "Fits " + partner.CardName, Color = ScreenLook.Gold };
        return default;
    }

    // What belongs to a card: the signature item of a champion, or the champion of a signature item.
    static CardData PartnerOf(CardData card) => card is ChampionData champion ? DeckList.Get.SignatureOf(champion)
        : card is EquipmentData item ? (CardData)DeckList.Get.OwnerOf(item) : null;

    // ---------- Changing the deck ----------

    void Toggle(CardData card) {
        if (!Collection.Mine.Has(card)) { Refuse("You don't have " + card.CardName + " yet."); return; }
        if (Deck.cards.Remove(card)) SoundPlayer.Play(Sound.CardDiscard);
        else if (Deck.cards.Count >= DeckData.MaxCards) { Refuse("The deck is full. Take a card out first."); return; }
        else {
            Deck.cards.Add(card);
            flashed = card;
            SoundPlayer.Play(Sound.CardPlace);
        }
        Changed();
    }

    void Refuse(string why) {
        SoundPlayer.Play(Sound.Denied);
        state.text = why;
        state.color = Wrong;
    }

    void Changed() {
        Collection.Mine.KeepDeck(Deck);
        Show();
    }

    void FillUp() {
        if (Deck.cards.Count >= DeckFiller.Enough) { Refuse("That's plenty of cards already."); return; }
        DeckFiller.Fill(Deck, CardCatalog.All.Where(Collection.Mine.Has));
        SoundPlayer.Play(Sound.CardShuffle);
        Changed();
    }

    // Emptying a deck takes two clicks.
    void Clear() {
        if (Deck.cards.Count == 0) return;
        if (Time.unscaledTime > clearUntil) { clearUntil = Time.unscaledTime + 3; return; }
        clearUntil = 0;
        Deck.cards.Clear();
        SoundPlayer.Play(Sound.CardDiscard);
        Changed();
    }

    // ---------- Display ----------

    void Show() {
        int cards = Deck.cards.Count;
        count.text = cards + " / " + DeckData.MaxCards + " cards";
        count.color = cards > DeckData.MaxCards ? Wrong : ScreenLook.Cream;
        bar.rectTransform.anchorMax = new Vector2(Mathf.Clamp01((float)cards / DeckData.MaxCards), 1);
        var problems = Deck.Problems();
        bar.color = problems.Count > 0 ? cards > DeckData.MaxCards ? Wrong : ScreenLook.Gold : Fine;
        state.text = problems.Count > 0 ? problems[0] : Advice() ?? "Ready to play. Hold a card to read it.";
        state.color = problems.Count > 0 ? Wrong : Advice() != null ? ScreenLook.Gold : Fine;
        use.Button.interactable = problems.Count == 0;
        use.Label.canvasRenderer.SetAlpha(problems.Count == 0 ? 1 : .4f);
        ShowList();
        grid.Refresh();
    }

    // A hint for decks that can be played, but have cards without any use. Null when there is nothing to say.
    string Advice() {
        var lonely = Deck.cards.OfType<EquipmentData>().FirstOrDefault(i => i.signature && !Deck.cards.Contains(DeckList.Get.OwnerOf(i)));
        return lonely ? lonely.CardName + " needs " + DeckList.Get.OwnerOf(lonely).CardName : null;
    }

    void ShowList() {
        foreach (Transform child in list) Destroy(child.gameObject);
        flashes.Clear();
        float y = 0;
        int kind = -1;
        foreach (var card in CardCatalog.Sorted(Deck.cards)) {
            if (CardCatalog.KindOf(card) != kind) {
                kind = CardCatalog.KindOf(card);
                int number = Deck.cards.Count(c => CardCatalog.KindOf(c) == kind);
                var heading = look.Write(list, CardCatalog.Kinds[kind] + "  <color=#FFBD4D>" + number + "</color>", 14, Vector2.zero, new Vector2(ListWidth - 30, HeadingHeight), TextAnchor.LowerLeft, Quiet);
                Hang(heading.rectTransform, y);
                y += HeadingHeight;
            }
            AddRow(card, y);
            y += RowHeight;
        }
        list.sizeDelta = new Vector2(ListWidth - 16, y + 6);
    }

    static void Hang(RectTransform rect, float y) {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, 1);
        rect.anchoredPosition = new Vector2(0, -y);
    }

    void AddRow(CardData card, float y) {
        var row = ScreenLook.Add(list, card.CardName, null, Vector2.zero, new Vector2(ListWidth - 20, RowHeight - 2));
        Hang(row.rectTransform, y);
        row.color = new Color(1, 1, 1, .045f);
        row.raycastTarget = true;
        bool lonely = card is EquipmentData { signature: true } item && !Deck.cards.Contains(DeckList.Get.OwnerOf(item));
        var gem = ScreenLook.Add(row.rectTransform, "Gem", look.gem, new Vector2(-ListWidth / 2 + 22, 0), Vector2.one * (Phone.On ? 17 : 13));
        gem.color = Rarities.Of(card).Color();
        var words = look.Write(row.transform, card.CardName, Phone.On ? 18 : 15, new Vector2(Phone.On ? 18 : 14, 0), new Vector2(ListWidth - 60, RowHeight), TextAnchor.MiddleLeft, lonely ? Wrong : ScreenLook.Cream);
        words.horizontalOverflow = HorizontalWrapMode.Overflow;
        string numbers = card is ChampionData fighter ? fighter.baseForm.attack + "/" + fighter.baseForm.defense
            : card is EquipmentData thing ? "+" + thing.attackBonus + "/+" + thing.defenseBonus : "";
        look.Write(row.transform, numbers, Phone.On ? 16 : 14, new Vector2(ListWidth / 2 - 50, 0), new Vector2(60, RowHeight), TextAnchor.MiddleRight, Quiet);
        var spot = HoldSpot.Create(row.gameObject, card, preview);
        spot.Pointed = on => row.color = on ? new Color(1, .74f, .3f, .22f) : new Color(1, 1, 1, .045f);
        spot.Clicked = () => Toggle(card);
        if (card == flashed) {
            flashes.Add((row, Time.unscaledTime + .7f));
            flashed = null;
        }
    }

    void Update() {
        if (!Deck) return;
        clear.Label.text = Time.unscaledTime < clearUntil ? Phone.Words("Click again") : "Empty it";
        foreach (var (row, until) in flashes)
            if (row && until > Time.unscaledTime) row.color = Color.Lerp(new Color(1, 1, 1, .045f), new Color(1, .74f, .3f, .6f), until - Time.unscaledTime);
    }
}
