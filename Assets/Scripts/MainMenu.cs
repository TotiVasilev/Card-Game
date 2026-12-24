using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// The screens before a match: home, the decks and the options. It covers the table until a match is started.
public class MainMenu : MonoBehaviour {
    const float ButtonStep = 76, SmallStep = 66;

    // One screen. They fade into each other.
    class Page {
        public RectTransform root;
        public CanvasGroup group;
        public float shown;
    }

    readonly List<Page> pages = new List<Page>();
    Page home, decks, options, friends, current;
    ChampionShowcase showcase;
    CanvasGroup group;
    MenuButton play, solo, friend, deckButton, optionsButton, exit;
    // How far the two ways to play are folded out under the play button.
    float unfolded;
    bool choosing, open;
    Action startSolo;
    FriendRoom room;
    Action refreshOptions;

    public bool IsOpen => open;

    // MakeFace creates the picture of a card under the given parent.
    public static MainMenu Create(Transform parent, CardView championPrefab, Func<CardData, Transform, GameObject> makeFace, Action startSolo, FriendRoom room) {
        var menu = new GameObject("Main menu", typeof(RectTransform)).AddComponent<MainMenu>();
        CardChoice.Fill(menu.transform, parent);
        var floor = menu.gameObject.AddComponent<Image>();
        floor.color = new Color(.02f, .025f, .05f);
        menu.group = menu.gameObject.AddComponent<CanvasGroup>();
        menu.startSolo = startSolo;
        menu.room = room;
        menu.showcase = ChampionShowcase.Create(menu.transform, championPrefab, DeckList.Get.decks, new Vector2(-385, -4));
        menu.BuildHome();
        menu.BuildDecks(championPrefab, makeFace);
        menu.BuildOptions();
        menu.friends = menu.AddPage("Friends");
        menu.AddHeader(menu.friends, "Play with a friend");
        FriendPage.Create(menu.friends.root, room);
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
        column.anchoredPosition = new Vector2(246, 0);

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
        deckButton = MenuButton.Create(column, "Decks", large, 30, () => Go(decks));
        optionsButton = MenuButton.Create(column, "Options", large, 30, () => Go(options));
        exit = MenuButton.Create(column, "Exit", large, 30, Quit);
        foreach (var button in new[] { solo, friend })
            if (!button.TryGetComponent<CanvasGroup>(out _)) button.gameObject.AddComponent<CanvasGroup>();
        // Friends need the same version to play together, so everybody can see theirs.
        var version = look.Write(home.root, "Version " + Application.version, 15, new Vector2(-92, 20), new Vector2(160, 24), TextAnchor.MiddleRight, new Color(.72f, .72f, .78f, .8f));
        version.rectTransform.anchorMin = version.rectTransform.anchorMax = new Vector2(1, 0);
        ArrangeHome();
    }

    void ArrangeHome() {
        float ease = unfolded * unfolded * (3 - 2 * unfolded), y = 96;
        void Put(MenuButton button, float x, float step) {
            button.Rect.anchoredPosition = new Vector2(x, y);
            y -= step;
        }
        Put(play, 0, ButtonStep - 5 * ease);
        float strength = Mathf.Clamp01(unfolded * 2 - 1);
        Put(solo, 26, SmallStep * ease);
        Put(friend, 26, (SmallStep + 5) * ease);
        Put(deckButton, 0, ButtonStep);
        Put(optionsButton, 0, ButtonStep);
        Put(exit, 0, ButtonStep);
        foreach (var button in new[] { solo, friend }) {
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

    // A bar along the top with the name of the screen and the way back.
    void AddHeader(Page page, string words) {
        var look = ScreenLook.Get;
        var bar = new GameObject("Header", typeof(RectTransform)).AddComponent<Image>();
        bar.transform.SetParent(page.root, false);
        bar.color = new Color(.02f, .025f, .05f);
        var rect = bar.rectTransform;
        rect.anchorMin = new Vector2(0, 1);
        rect.anchorMax = rect.pivot = Vector2.one;
        rect.sizeDelta = new Vector2(0, 84);
        var line = ScreenLook.Add(rect, "Line", null, Vector2.zero, new Vector2(0, 1.5f));
        line.rectTransform.anchorMin = Vector2.zero;
        line.rectTransform.anchorMax = new Vector2(1, 0);
        line.color = new Color(1, .74f, .3f, .55f);
        look.Write(rect, words, 44, Vector2.zero, new Vector2(500, 70), TextAnchor.MiddleCenter, ScreenLook.Cream);
        var back = MenuButton.Create(rect, "Back", new Vector2(150, 48), 22, () => Go(home));
        back.Rect.anchorMin = back.Rect.anchorMax = new Vector2(0, .5f);
        back.Rect.anchoredPosition = new Vector2(110, 0);
    }

    void BuildDecks(CardView championPrefab, Func<CardData, Transform, GameObject> makeFace) {
        decks = AddPage("Decks");
        // The list slides under the header.
        var list = new GameObject("Browser", typeof(RectTransform)).GetComponent<RectTransform>();
        CardChoice.Fill(list, decks.root);
        AddHeader(decks, "Decks");
        DeckBrowser.Create(list, championPrefab, makeFace);
    }

    void BuildOptions() {
        var look = ScreenLook.Get;
        options = AddPage("Options");
        AddHeader(options, "Options");
        var panel = ScreenLook.Add(options.root, "Panel", null, new Vector2(0, -40), new Vector2(640, 522));
        panel.color = new Color(.03f, .035f, .07f, .94f);
        look.AddFrame(panel.rectTransform, 3);
        look.AddCrest(panel.rectTransform);

        float y = 192;
        void Row(string words, string note, Func<string> value, Action change) {
            look.Write(panel.transform, words, 26, new Vector2(-90, y + 11), new Vector2(380, 34), TextAnchor.MiddleLeft, ScreenLook.Cream);
            look.Write(panel.transform, note, 16, new Vector2(-90, y - 17), new Vector2(380, 24), TextAnchor.MiddleLeft, new Color(.72f, .72f, .78f));
            MenuButton button = null;
            button = MenuButton.Create(panel.transform, "", new Vector2(170, 52), 22, () => { change(); refreshOptions(); });
            button.Rect.anchoredPosition = new Vector2(195, y);
            refreshOptions += () => button.Label.text = value();
            y -= 96;
        }
        Row("Fullscreen", "The game fills the whole screen", () => OnOff(GameOptions.Fullscreen), () => GameOptions.Fullscreen = !GameOptions.Fullscreen);
        Row("Music", "In the menu and during a match", () => Volume(GameOptions.MusicVolume), GameOptions.NextMusicVolume);
        Row("Sounds", "Cards, fights and buttons", () => Volume(GameOptions.SoundVolume), GameOptions.NextSoundVolume);
        Row("Screen shake", "The table rattles when something hits hard", () => OnOff(GameOptions.ScreenShake), () => GameOptions.ScreenShake = !GameOptions.ScreenShake);
        Row("Opponent speed", "How long the computer waits between moves", () => GameOptions.OpponentPaceName, GameOptions.NextOpponentPace);
        // Their licenses ask for this.
        var credits = look.Write(options.root, "Music by Alexandr Zhelanov: Dark Lands, Inevitability, Dark Forest, Dark Quest, Darkness March, Intrigue, Magic of the North (CC BY 4.0), " +
            "Caves of Sorrow (CC BY 3.0). Sounds, changed for this game: Fantasy SFX Pack Vol. 1 by JC Sounds (CC BY 4.0), Fantasy Sound Library by Little Robot Sound Factory (CC BY 3.0). " +
            "All from opengameart.org, licenses at creativecommons.org", 14, new Vector2(0, -372), new Vector2(860, 90), TextAnchor.UpperCenter, new Color(.72f, .72f, .78f, .85f));
        credits.lineSpacing = 1.1f;
    }

    static string OnOff(bool on) => on ? "On" : "Off";
    static string Volume(float volume) => volume > 0 ? Mathf.RoundToInt(volume * 100) + "%" : "Off";

    // ---------- Moving around ----------

    public void Open() {
        open = true;
        choosing = false;
        unfolded = 0;
        gameObject.SetActive(true);
        transform.SetAsLastSibling();
        foreach (var page in pages) page.shown = 0;
        Go(home);
    }

    public void Close() => open = false;

    void Go(Page page) {
        // Nobody waits in a room that isn't on the screen.
        if (page != friends) room.Close();
        current = page;
        solo.Note.text = "Your deck: " + DeckList.Get.Chosen.Title;
        refreshOptions();
        Arrange();
    }

    void Update() {
        float dt = Mathf.Min(Time.unscaledDeltaTime, .05f);
        group.alpha = Mathf.MoveTowards(group.alpha, open ? 1 : 0, dt * 2.5f);
        group.blocksRaycasts = open;
        if (!open && group.alpha <= 0) { gameObject.SetActive(false); return; }

        if (open && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) {
            if (current != home) Go(home);
            else choosing = false;
        }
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
