using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// The screens before a match: home, the summoning gate, the decks and the options. It covers the table until a match is started.
public class MainMenu : MonoBehaviour {
    const float ButtonStep = 74, SmallStep = 62;

    // One screen. They fade into each other.
    class Page {
        public RectTransform root;
        public CanvasGroup group;
        public float shown;
        // Where the way back leads, and what it does instead of leaving when something is still open.
        public Page parent;
        public Func<bool> stepBack;
    }

    readonly List<Page> pages = new List<Page>();
    Page home, decks, options, friends, summon, exchange, builder, starter, welcome, current;
    DeckBuilder deckBuilder;
    ChampionShowcase showcase;
    CanvasGroup group;
    MenuButton play, solo, friend, lesson, summonButton, deckButton, optionsButton, exit;
    // How far the ways to play are folded out under the play button.
    float unfolded;
    // What the camera of a phone takes from the sides.
    float edge;
    bool choosing, open;
    Action startSolo, startTutorial;
    // Hints for the first visit of a screen.
    Coach coach;
    SummonPage gate;
    FriendRoom room;
    int openedAt;
    Action refreshOptions;

    public bool IsOpen => open;

    // MakeFace creates the picture of a card under the given parent.
    public static MainMenu Create(Transform parent, CardView championPrefab, Func<CardData, Transform, GameObject> makeFace, Action startSolo, Action startTutorial, FriendRoom room) {
        var menu = new GameObject("Main menu", typeof(RectTransform)).AddComponent<MainMenu>();
        CardChoice.Fill(menu.transform, parent);
        Phone.Enlarge((RectTransform)menu.transform, 1.2f);
        var floor = menu.gameObject.AddComponent<Image>();
        floor.color = new Color(.02f, .025f, .05f);
        menu.group = menu.gameObject.AddComponent<CanvasGroup>();
        menu.startSolo = startSolo;
        menu.startTutorial = startTutorial;
        menu.room = room;
        // On a wide phone the champions are in the middle of the room beside the buttons.
        var area = (RectTransform)menu.transform;
        float right = Phone.On ? Mathf.Max(385, (area.rect.width - 480 - Phone.EdgeOf(area)) / 2) : 385;
        menu.showcase = ChampionShowcase.Create(menu.transform, championPrefab, DeckList.Get.decks, new Vector2(-right, -4));
        menu.BuildHome();
        menu.BuildDecks(championPrefab, makeFace);
        menu.BuildSummon(championPrefab, makeFace);
        menu.BuildOptions();
        menu.friends = menu.AddPage("Friends");
        menu.AddHeader(menu.friends, "Play with a friend");
        FriendPage.Create(menu.friends.root, room);
        menu.starter = menu.AddPage("Starter");
        StarterPage.Create(menu.starter.root, () => menu.Go(menu.summon));
        menu.BuildWelcome();
        menu.coach = Coach.Create(menu.transform, true);
        return menu;
    }

    Page AddPage(string name) {
        var page = new Page { root = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>() };
        CardChoice.Fill(page.root, transform);
        page.group = page.root.gameObject.AddComponent<CanvasGroup>();
        pages.Add(page);
        return page;
    }

    // ---------- Home ----------

    void BuildHome() {
        var look = ScreenLook.Get;
        home = AddPage("Home");
        var column = new GameObject("Column", typeof(RectTransform)).GetComponent<RectTransform>();
        column.SetParent(home.root, false);
        column.anchorMin = column.anchorMax = new Vector2(0, .5f);
        edge = Phone.EdgeOf(home.root);
        column.anchoredPosition = new Vector2(246 + edge, 0);

        var title = look.Write(column, Application.productName, 92, new Vector2(60, 226), new Vector2(460, 110), TextAnchor.MiddleLeft, ScreenLook.Cream);
        title.horizontalOverflow = HorizontalWrapMode.Overflow;
        title.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(2, -3);
        var line = ScreenLook.Add(column, "Line", look.fade, new Vector2(20, 160), new Vector2(380, 2));
        line.color = ScreenLook.Gold;
        var gem = ScreenLook.Add(column, "Gem", look.gem, new Vector2(-170, 160), Vector2.one * 24);
        gem.color = ScreenLook.Gold;
        ScreenLook.Add(gem.rectTransform, "Rim", look.gemRim, Vector2.zero, Vector2.one * 26);

        var large = new Vector2(300, 62);
        var small = new Vector2(276, 56);
        play = MenuButton.Create(column, "Play", large, 30, () => choosing = !choosing);
        solo = MenuButton.Create(column, "Solo vs AI", small, 23, () => startSolo(), "");
        friend = MenuButton.Create(column, "Invite a friend", small, 23, () => Go(friends), "With a room code");
        lesson = MenuButton.Create(column, "Tutorial", small, 23, () => startTutorial(), "Learn the basics");
        summonButton = MenuButton.Create(column, "Summon", large, 30, () => Go(summon), "");
        deckButton = MenuButton.Create(column, "Decks", large, 30, () => Go(decks));
        optionsButton = MenuButton.Create(column, "Options", large, 30, () => Go(options));
        exit = MenuButton.Create(column, "Exit", large, 30, Quit);
        // Nobody closes a game on a phone like that.
        exit.gameObject.SetActive(!Phone.On);
        foreach (var button in new[] { solo, friend, lesson })
            if (!button.TryGetComponent<CanvasGroup>(out _)) button.gameObject.AddComponent<CanvasGroup>();
        // Friends need the same version to play together, so everybody can see theirs.
        var version = look.Write(home.root, "Version " + Application.version, 15, new Vector2(-92 - edge, 20), new Vector2(160, 24), TextAnchor.MiddleRight, new Color(.72f, .72f, .78f, .8f));
        version.rectTransform.anchorMin = version.rectTransform.anchorMax = new Vector2(1, 0);
        ArrangeHome();
    }

    void ArrangeHome() {
        float ease = unfolded * unfolded * (3 - 2 * unfolded), y = 102;
        // Everything moves up a little to make room for the buttons that unfold.
        ((RectTransform)play.transform.parent).anchoredPosition = new Vector2(246 + edge, 40 * ease);
        void Put(MenuButton button, float x, float step) {
            button.Rect.anchoredPosition = new Vector2(x, y);
            y -= step;
        }
        Put(play, 0, ButtonStep - 5 * ease);
        float strength = Mathf.Clamp01(unfolded * 2 - 1);
        Put(solo, 26, SmallStep * ease);
        Put(friend, 26, SmallStep * ease);
        Put(lesson, 26, (SmallStep + 5) * ease);
        Put(summonButton, 0, ButtonStep);
        Put(deckButton, 0, ButtonStep);
        Put(optionsButton, 0, ButtonStep);
        Put(exit, 0, ButtonStep);
        foreach (var button in new[] { solo, friend, lesson }) {
            button.gameObject.SetActive(strength > 0);
            var fade = button.GetComponent<CanvasGroup>();
            fade.alpha = strength;
            fade.blocksRaycasts = strength >= 1;
        }
    }

    static void Quit() {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // ---------- Decks and options ----------

    // A bar along the top with the name of the screen and the way back. Clear ones let the page shine through.
    RectTransform AddHeader(Page page, string words, bool clear = false) {
        var look = ScreenLook.Get;
        var bar = new GameObject("Header", typeof(RectTransform)).AddComponent<Image>();
        bar.transform.SetParent(page.root, false);
        bar.color = clear ? Color.clear : new Color(.02f, .025f, .05f);
        bar.raycastTarget = !clear;
        var rect = bar.rectTransform;
        rect.anchorMin = new Vector2(0, 1);
        rect.anchorMax = rect.pivot = Vector2.one;
        rect.sizeDelta = new Vector2(0, 84);
        var line = ScreenLook.Add(rect, "Line", null, Vector2.zero, new Vector2(0, 1.5f));
        line.rectTransform.anchorMin = Vector2.zero;
        line.rectTransform.anchorMax = new Vector2(1, 0);
        line.color = new Color(1, .74f, .3f, clear ? 0 : .55f);
        look.Write(rect, words, 44, Vector2.zero, new Vector2(500, 70), TextAnchor.MiddleCenter, ScreenLook.Cream);
        var back = MenuButton.Create(rect, "Back", new Vector2(150, 48), 22, () => StepBack());
        back.Rect.anchorMin = back.Rect.anchorMax = new Vector2(0, .5f);
        back.Rect.anchoredPosition = new Vector2(110 + Phone.EdgeOf(rect), 0);
        return rect;
    }

    void BuildDecks(CardView championPrefab, Func<CardData, Transform, GameObject> makeFace) {
        decks = AddPage("Decks");
        // The list slides under the header.
        var list = new GameObject("Browser", typeof(RectTransform)).GetComponent<RectTransform>();
        CardChoice.Fill(list, decks.root);
        Wallet.Create(AddHeader(decks, "Decks"), new Vector2(-30 - edge, 0));
        builder = AddPage("Deck builder");
        builder.parent = decks;
        AddHeader(builder, "Build your deck");
        deckBuilder = DeckBuilder.Create(builder.root, championPrefab, makeFace, () => Go(decks));
        decks.stepBack = DeckBrowser.Create(list, championPrefab, makeFace, deck => {
            Go(builder);
            deckBuilder.Open(deck);
        }).CloseStart;
    }

    void BuildSummon(CardView championPrefab, Func<CardData, Transform, GameObject> makeFace) {
        summon = AddPage("Summon");
        gate = SummonPage.Create(summon.root, championPrefab, makeFace, () => Go(exchange));
        var header = AddHeader(summon, "", true);
        gate.Use(Wallet.Create(header, new Vector2(-30 - edge, 0)), header.GetComponentInChildren<MenuButton>());
        summon.stepBack = gate.StepBack;
        exchange = AddPage("Exchange");
        exchange.parent = summon;
        Wallet.Create(AddHeader(exchange, "Exchange"), new Vector2(-30 - edge, 0));
        ExchangePage.Create(exchange.root, championPrefab, makeFace);
    }

    void BuildOptions() {
        var look = ScreenLook.Get;
        options = AddPage("Options");
        AddHeader(options, "Options");
        // On a phone everything moves together, and the last lines are wider.
        float less = 800 - Phone.HeightOf(options.root), high = 522 - less * .33f;
        var panel = ScreenLook.Add(options.root, "Panel", null, new Vector2(0, -40 + less * .21f), new Vector2(Phone.On ? 900 : 640, high));
        panel.color = new Color(.03f, .035f, .07f, .94f);
        look.AddFrame(panel.rectTransform, 3);
        look.AddCrest(panel.rectTransform);

        float step = high / 5.44f, y = step * 2, room = Phone.On ? 620 : 380, middle = Phone.On ? -105 : -90;
        void Row(string words, string note, Func<string> value, Action change) {
            look.Write(panel.transform, words, Phone.On ? 30 : 26, new Vector2(middle, y + (Phone.On ? 15 : 11)), new Vector2(room, 38), TextAnchor.MiddleLeft, ScreenLook.Cream);
            look.Write(panel.transform, note, 16, new Vector2(middle, y - 17), new Vector2(room, 24), TextAnchor.MiddleLeft, new Color(.72f, .72f, .78f));
            MenuButton button = null;
            button = MenuButton.Create(panel.transform, "", new Vector2(170, Phone.On ? 62 : 52), 22, () => { change(); refreshOptions(); });
            button.Rect.anchoredPosition = new Vector2(Phone.On ? 325 : 195, y);
            refreshOptions += () => button.Label.text = value();
            y -= step;
        }
        if (Phone.On) Row("Battery saver", "Fewer pictures per second, and less sharp ones", () => OnOff(GameOptions.Saver), () => GameOptions.Saver = !GameOptions.Saver);
        else Row("Fullscreen", "The game fills the whole screen", () => OnOff(GameOptions.Fullscreen), () => GameOptions.Fullscreen = !GameOptions.Fullscreen);
        Row("Music", "In the menu and during a match", () => Volume(GameOptions.MusicVolume), GameOptions.NextMusicVolume);
        Row("Sounds", "Cards, fights and buttons", () => Volume(GameOptions.SoundVolume), GameOptions.NextSoundVolume);
        Row("Screen shake", "The table rattles when something hits hard", () => OnOff(GameOptions.ScreenShake), () => GameOptions.ScreenShake = !GameOptions.ScreenShake);
        Row("Opponent speed", "How long the computer waits between moves", () => GameOptions.OpponentPaceName, GameOptions.NextOpponentPace);
        // Their licenses ask for this.
        var credits = look.Write(options.root, "Music by Alexandr Zhelanov: Dark Lands, Inevitability, Dark Forest, Dark Quest, Darkness March, Intrigue, Magic of the North (CC BY 4.0), " +
            "Caves of Sorrow (CC BY 3.0). Sounds, changed for this game: Fantasy SFX Pack Vol. 1 by JC Sounds (CC BY 4.0), Fantasy Sound Library by Little Robot Sound Factory (CC BY 3.0). " +
            "All from opengameart.org, licenses at creativecommons.org", 14, new Vector2(0, Phone.On ? less / 2 - 361 : -372), new Vector2(Phone.On ? Mathf.Min(1300, options.root.rect.width - 60) : 860, Phone.On ? 68 : 90), TextAnchor.UpperCenter, new Color(.72f, .72f, .78f, .85f));
        credits.lineSpacing = Phone.On ? .95f : 1.1f;
        Phone.Fit(credits, 14);
    }

    static string OnOff(bool on) => on ? "On" : "Off";
    static string Volume(float volume) => volume > 0 ? Mathf.RoundToInt(volume * 100) + "%" : "Off";

    // ---------- First steps ----------

    void BuildWelcome() {
        var look = ScreenLook.Get;
        welcome = AddPage("Welcome");
        var panel = ScreenLook.Add(welcome.root, "Panel", null, Vector2.zero, new Vector2(760, 420));
        panel.color = new Color(.03f, .035f, .07f, .94f);
        look.AddFrame(panel.rectTransform, 3);
        look.AddCrest(panel.rectTransform);
        look.Write(panel.transform, "Welcome", 54, new Vector2(0, 130), new Vector2(700, 70), TextAnchor.MiddleCenter, ScreenLook.Cream);
        look.Write(panel.transform, "Is this your first time here? A short match shows you everything you need.\nIt takes about three minutes and gives you " + Collection.LessonCrystals.ToString("N0") + " crystals.", 20,
            new Vector2(0, 54), new Vector2(740, 70), TextAnchor.MiddleCenter, new Color(.84f, .84f, .9f)).font = look.body;
        MenuButton.Create(panel.transform, "Play the tutorial", new Vector2(360, 66), 27, () => startTutorial()).Rect.anchoredPosition = new Vector2(0, -46);
        MenuButton.Create(panel.transform, "I know how to play", new Vector2(300, 50), 20, () => {
            Collection.Mine.Learn(false);
            Go(starter);
        }).Rect.anchoredPosition = new Vector2(0, -124);
    }

    // A few words on the first visit of a screen.
    IEnumerator GiveHints(Page page) {
        string name = page == summon ? "gate" : page == decks ? "decks" : page == builder ? "builder" : null;
        if (name == null || !Collection.Mine.HasStarted || !Collection.Mine.NeedsHint(name)) yield break;
        while (page.shown < 1) yield return null;
        yield return null;
        var steps = page == summon ? gate.Hints() : page == decks ? new[] {
            new Coach.Step { Title = "Your decks", Words = "Click a deck to see every card in it, and point at a card to see it large. Decks you don't own can be purchased with crystals, and they get cheaper with every card you find." },
            new Coach.Step { Title = "Build your own", Words = "Mix any cards you like. You can begin with nothing, or with the cards you have of a ready-made deck.", Spots = new[] { (RectTransform)decks.root.GetComponentInChildren<DeckBrowser>().NewDeck } }
        } : deckBuilder.Hints();
        for (int i = 0; i < steps.Length; i++) yield return coach.Show(steps[i], i == steps.Length - 1 ? "Got it" : "Next");
        Collection.Mine.MarkHint(name);
    }

    // ---------- Moving around ----------

    public void Open() {
        open = true;
        openedAt = Time.frameCount;
        choosing = false;
        unfolded = 0;
        gameObject.SetActive(true);
        transform.SetAsLastSibling();
        foreach (var page in pages) page.shown = 0;
        // New players learn the game if they want to, and choose their first deck.
        Go(Collection.Mine.HasStarted ? home : Collection.Mine.HasLearned ? starter : welcome);
    }

    public void Close() {
        open = false;
        coach.Stop();
    }

    void Go(Page page) {
        // Nobody waits in a room that isn't on the screen.
        if (page != friends) room.Close();
        current = page;
        solo.Note.text = "Your deck: " + DeckList.Get.Chosen.Title;
        int summons = Collection.Mine.Crystals / Summoning.Price;
        summonButton.Note.text = summons == 0 ? "Win matches for crystals" : summons == 1 ? "One summon is ready" : summons + " summons are ready";
        refreshOptions();
        Arrange();
        StopAllCoroutines();
        coach.Stop();
        StartCoroutine(GiveHints(page));
    }

    // From the way back of a screen, or the escape key.
    void StepBack() {
        if (coach.IsBusy) { coach.GoOn(); return; }
        if (CardPreview.CloseOpen()) return;
        if (current.stepBack != null && current.stepBack()) return;
        if (current == home && Phone.On && !choosing) LeaveToPhone();
        else if (current == home) choosing = false;
        else if (current != starter && current != welcome) Go(current.parent ?? home);
    }

    // The game waits in the background, like every app after the way back of the phone.
    static void LeaveToPhone() {
#if UNITY_ANDROID && !UNITY_EDITOR
        using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
        using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
        activity.Call<bool>("moveTaskToBack", true);
#endif
    }

    void Update() {
        float dt = Mathf.Min(Time.unscaledDeltaTime, .05f);
        group.alpha = Mathf.MoveTowards(group.alpha, open ? 1 : 0, dt * 2.5f);
        group.blocksRaycasts = open;
        if (!open && group.alpha <= 0) { gameObject.SetActive(false); return; }

        if (Phone.Escapes && open && Time.frameCount > openedAt) StepBack();
        foreach (var page in pages) page.shown = Mathf.MoveTowards(page.shown, page == current ? 1 : 0, dt * 4);
        showcase.Focus = home.shown;
        unfolded = Mathf.MoveTowards(unfolded, choosing ? 1 : 0, dt * 3.6f);
        Arrange();
    }

    void Arrange() {
        foreach (var page in pages) {
            float ease = page.shown * page.shown * (3 - 2 * page.shown);
            page.root.gameObject.SetActive(page.shown > 0 || page == current);
            page.group.alpha = ease;
            page.group.blocksRaycasts = page == current;
            page.root.anchoredPosition = new Vector2(0, -18 * (1 - ease));
        }
        ArrangeHome();
    }
}
