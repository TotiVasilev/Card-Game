using System;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// The screen of the summoning gate: the wish, all chances, and the summons themselves.
public class SummonPage : MonoBehaviour, IPointerMoveHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler {
    static readonly Color Quiet = new Color(.8f, .8f, .86f), Dark = new Color(.02f, .025f, .05f);

    ScreenLook look;
    CardView championPrefab;
    Func<CardData, Transform, GameObject> makeFace;
    Action exchange;
    RectTransform page;
    RawImage picture;
    SummonStage stage;
    SummonShow show;
    Wallet wallet;

    CanvasGroup choice, showing;
    MenuButton one, many, skip, all, again, done, change, back, exchangeButton;
    Text title, about, wishName, wishWords, dueWords, ultraWords, superWords, poor, hint, holdHint;
    RectTransform wishSpot, dueBar, ultraBar, superBar;
    ChampionData wishShown;
    // The champion and its signature item, dark while the player has them already.
    readonly GameObject[] wishFaces = new GameObject[2];

    // Panels over the gate: the chances, and the choice of a wish.
    RectTransform chances, wishes;
    CardGrid wishGrid;
    CardPreview preview;

    int lastCount, version = -1;
    bool mouseDown;
    // The first press after the cards have arrived must not turn one over by accident.
    float clicksFrom;

    public static SummonPage Create(RectTransform page, CardView championPrefab, Func<CardData, Transform, GameObject> makeFace, Action exchange) {
        // The picture of the gate lies behind everything and also hears the pointer.
        var picture = new GameObject("Gate", typeof(RectTransform)).AddComponent<RawImage>();
        CardChoice.Fill((RectTransform)picture.transform, page);
        picture.transform.SetAsFirstSibling();
        picture.color = Color.black;
        var summon = picture.gameObject.AddComponent<SummonPage>();
        summon.page = page;
        summon.picture = picture;
        summon.look = ScreenLook.Get;
        summon.championPrefab = championPrefab;
        summon.makeFace = makeFace;
        summon.exchange = exchange;
        summon.Build();
        return summon;
    }

    // ---------- Building ----------

    CanvasGroup Layer(string name) {
        var layer = new GameObject(name, typeof(RectTransform)).AddComponent<CanvasGroup>();
        CardChoice.Fill((RectTransform)layer.transform, page);
        return layer;
    }

    static void Anchor(RectTransform rect, Vector2 corner, Vector2 place) {
        rect.anchorMin = rect.anchorMax = corner;
        rect.anchoredPosition = place;
    }

    void Build() {
        choice = Layer("Choice");
        var left = new GameObject("Left", typeof(RectTransform)).GetComponent<RectTransform>();
        left.SetParent(choice.transform, false);
        float edge = Phone.EdgeOf(page), high = Phone.HeightOf(page);
        Anchor(left, new Vector2(0, .5f), new Vector2(280 + edge, high < 800 ? -12 : 0));
        // The words are easier to read on something dark.
        var shade = ScreenLook.Add(left, "Shade", look.fade, new Vector2(60 - edge / 2, -20), new Vector2(680 + edge, 1000));
        shade.color = new Color(.01f, .012f, .03f, .82f);

        title = look.Write(left, "The Summoning Gate", 40, new Vector2(0, Mathf.Min(268, high / 2 - 91)), new Vector2(460, 50), TextAnchor.MiddleLeft, ScreenLook.Cream);
        about = look.Write(left, "Champions, signature items, troops, fields and all other cards.", 17, new Vector2(0, 232), new Vector2(460, 26), TextAnchor.MiddleLeft, Quiet);
        Phone.Fit(about, 14);

        // It would run into the title on a phone.
        about.enabled = high >= 800;

        var panel = ScreenLook.Add(left, "Wish", null, new Vector2(0, 82), new Vector2(460, 252));
        panel.color = new Color(.03f, .035f, .07f, .72f);
        look.AddFrame(panel.rectTransform, 3);
        wishSpot = new GameObject("Cards", typeof(RectTransform)).GetComponent<RectTransform>();
        wishSpot.SetParent(panel.transform, false);
        wishSpot.anchoredPosition = new Vector2(-107, 22);
        look.Write(panel.transform, "Your wish", 17, new Vector2(118, 100), new Vector2(200, 26), TextAnchor.MiddleLeft, ScreenLook.Gold);
        wishName = look.Write(panel.transform, "", 28, new Vector2(118, 70), new Vector2(200, 40), TextAnchor.MiddleLeft, ScreenLook.Cream);
        wishName.resizeTextForBestFit = true;
        wishName.resizeTextMinSize = 16;
        wishName.resizeTextMaxSize = 28;
        wishWords = look.Write(panel.transform, "", 15, new Vector2(118, 13), new Vector2(200, 78), TextAnchor.UpperLeft, Quiet);
        change = MenuButton.Create(panel.transform, "Change", new Vector2(150, 40), 18, () => Open(wishes));
        change.Rect.anchoredPosition = new Vector2(93, -51);
        dueWords = look.Write(panel.transform, "", 16, new Vector2(0, -88), new Vector2(430, 24), TextAnchor.MiddleLeft, Quiet);
        var due = ScreenLook.Add(panel.rectTransform, "Due", null, new Vector2(0, -107), new Vector2(430, 7));
        due.color = new Color(1, 1, 1, .13f);
        var filled = ScreenLook.Add(due.rectTransform, "Bar", null, Vector2.zero, Vector2.zero);
        filled.color = ScreenLook.Gold;
        filled.rectTransform.anchorMin = Vector2.zero;
        filled.rectTransform.offsetMin = filled.rectTransform.offsetMax = Vector2.zero;
        dueBar = filled.rectTransform;

        RectTransform Bar(string name, float y, Color color, out Text words) {
            words = look.Write(left, "", 17, new Vector2(0, y), new Vector2(460, 26), TextAnchor.MiddleLeft, Quiet);
            var trough = ScreenLook.Add(left, name, null, new Vector2(0, y - 19), new Vector2(460, 6));
            trough.color = new Color(1, 1, 1, .13f);
            var bar = ScreenLook.Add(trough.rectTransform, "Bar", null, Vector2.zero, Vector2.zero);
            bar.color = color;
            bar.rectTransform.anchorMin = Vector2.zero;
            bar.rectTransform.offsetMin = bar.rectTransform.offsetMax = Vector2.zero;
            return bar.rectTransform;
        }
        ultraBar = Bar("Ultra rare", -72, Rarity.UltraRare.Color(), out ultraWords);
        superBar = Bar("Super rare", -118, Rarity.SuperRare.Color(), out superWords);

        MenuButton Offer(string words, int count, float x) {
            var button = MenuButton.Create(left, words, new Vector2(218, 74), 25, () => Summon(count), (count * Summoning.Price).ToString("N0"));
            button.Rect.anchoredPosition = new Vector2(x, -196);
            button.Note.fontSize = 20;
            button.Note.font = look.heading;
            button.Note.color = new Color(.62f, .9f, 1);
            button.Note.rectTransform.anchoredPosition = new Vector2(12, -17);
            ScreenLook.Add(button.Rect, "Crystal", look.crystal, new Vector2(count == 1 ? -18 : -28, -17), Vector2.one * 30);
            return button;
        }
        one = Offer("Summon 1", 1, -113);
        many = Offer("Summon " + Summoning.Many, Summoning.Many, 113);
        poor = look.Write(left, "", 16, new Vector2(0, -248), new Vector2(460, 24), TextAnchor.MiddleCenter, new Color(1, .72f, .5f));
        MenuButton.Create(left, "All chances", new Vector2(218, 44), 18, () => Open(chances)).Rect.anchoredPosition = new Vector2(-113, -290);
        exchangeButton = MenuButton.Create(left, "Exchange echoes", new Vector2(218, 44), 18, () => exchange());
        exchangeButton.Rect.anchoredPosition = new Vector2(113, -290);

        BuildShowing();
        BuildChances();
        BuildWishes();
        preview = CardPreview.Create(page, championPrefab, makeFace);
    }

    // What is on the screen during a summon.
    void BuildShowing() {
        showing = Layer("Showing");
        hint = look.Write(showing.transform, "", 25, Vector2.zero, new Vector2(900, 40), TextAnchor.MiddleCenter, ScreenLook.Cream);
        Anchor(hint.rectTransform, new Vector2(.5f, 0), new Vector2(0, 88));
        Phone.Fit(hint, 16);
        holdHint = look.Write(showing.transform, Phone.On ? "Tap a card to read it" : "Hold a card to read it", 16, Vector2.zero, new Vector2(500, 26), TextAnchor.MiddleCenter, Quiet);
        Anchor(holdHint.rectTransform, new Vector2(1, 0), new Vector2(-130 - Phone.EdgeOf(page), 42));
        hint.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(1.5f, -2);
        MenuButton Add(string words, Vector2 size, int font, Vector2 corner, Vector2 place, Action click) {
            var button = MenuButton.Create(showing.transform, words, size, font, click);
            Anchor(button.Rect, corner, place);
            return button;
        }
        skip = Add("Skip", new Vector2(120, 42), 18, Phone.On ? new Vector2(1, 0) : Vector2.one, new Vector2(-92 - Phone.EdgeOf(page), Phone.On ? 40 : -110), () => { show.Skip(); clicksFrom = Time.unscaledTime + .2f; });
        all = Add("Reveal all", new Vector2(220, 52), 22, new Vector2(.5f, 0), new Vector2(0, 40), () => show.RevealAll());
        again = Add("Summon again", new Vector2(250, 56), 22, new Vector2(.5f, 0), new Vector2(-138, 42), () => Summon(lastCount));
        done = Add("Done", new Vector2(250, 56), 22, new Vector2(.5f, 0), new Vector2(138, 42), Finish);
    }

    RectTransform Panel(string name, string words, Vector2 size) {
        var layer = Layer(name);
        var cover = layer.gameObject.AddComponent<Image>();
        cover.color = new Color(0, 0, 0, .6f);
        cover.gameObject.AddComponent<Button>().transition = Selectable.Transition.None;
        cover.GetComponent<Button>().onClick.AddListener(() => Open(null));
        var panel = ScreenLook.Add(cover.rectTransform, "Panel", null, new Vector2(0, -36), size);
        panel.color = new Color(.03f, .035f, .07f);
        panel.raycastTarget = true;
        look.AddFrame(panel.rectTransform, 3);
        look.AddCrest(panel.rectTransform);
        look.Write(panel.transform, words, 32, new Vector2(0, size.y / 2 - 42), new Vector2(size.x - 160, 44), TextAnchor.MiddleCenter, ScreenLook.Cream);
        var close = MenuButton.Create(panel.transform, "Close", new Vector2(110, 38), 17, () => Open(null));
        close.Rect.anchoredPosition = new Vector2(size.x / 2 - 72, size.y / 2 - 36);
        cover.gameObject.SetActive(false);
        return cover.rectTransform;
    }

    static string Percent(double chance) => (chance * 100).ToString("0.#") + "%";

    void BuildChances() {
        // On a phone it is lower and wider.
        float less = 800 - Phone.HeightOf(page), shift = less > 0 ? 110 : 0;
        chances = Panel("Chances", "All chances", new Vector2(980 + shift * 2, 610 - less));
        var panel = (RectTransform)chances.GetChild(0);
        float[] columns = { -330, -150, 90, 372 }, widths = { 220, 120, 330, 190 };
        void Row(float y, Color color, int size, params string[] words) {
            for (int i = 0; i < words.Length; i++)
                look.Write(panel, words[i], size, new Vector2(columns[i] - shift, y - less / 2), new Vector2(widths[i], 40), TextAnchor.MiddleLeft, i == 0 || size < 17 ? color : Quiet);
        }
        Row(206, new Color(.62f, .62f, .7f), 15, "Rank", "Chance", "Cards", "If you have it already");
        float at = 168;
        foreach (var (rarity, chance, cards) in new[] {
            (Rarity.UltraRare, Summoning.UltraChance, "Champions and signature items"), (Rarity.SuperRare, Summoning.SuperChance, "Field cards"),
            (Rarity.Rare, Summoning.RareChance, "Troops"), (Rarity.Common, 1 - Summoning.UltraChance - Summoning.SuperChance - Summoning.RareChance, "Items and support cards")
        }) {
            var gem = ScreenLook.Add(panel, "Gem", look.gem, new Vector2(-456 - shift, at - less / 2), Vector2.one * 20);
            gem.color = rarity.Color();
            Row(at, rarity.Color(), 20, rarity.Name(), Percent(chance), cards, "+" + rarity.Echoes() + " echoes");
            at -= 38;
        }
        var rules = "After " + Summoning.GrowsAfter + " summons without an ultra rare card, the chance grows with every summon. Summon " + Summoning.Certain + " is certain to be ultra rare. " +
            "Within " + Summoning.SuperWithin + " summons there is always one that is super rare or better.\n\n" +
            "You wish for a champion together with its signature item. Every ultra rare card has a chance of " + Percent(Summoning.WishChance) + " to be one of the two. " +
            "Within " + Summoning.WishWithin + " summons you are certain to have both.\n\n" +
            "All other cards of a rank have the same chance. Changing your wish doesn't lose any summons you have counted up. Crystals only come from playing.";
        float upper = 14 - less / 2, lower = less / 2 - 297;
        var text = look.Write(panel, rules, 19, new Vector2(0, Phone.On ? (upper + lower) / 2 : -140), new Vector2(910 + shift * 2, Phone.On ? upper - lower : 280), TextAnchor.UpperLeft, Quiet);
        text.font = look.body;
        text.lineSpacing = Phone.On ? 1 : 1.08f;
        Phone.Fit(text, 16);
    }

    void BuildWishes() {
        var size = new Vector2(1160, 690 - (800 - Phone.HeightOf(page)));
        if (Phone.On) size.x = Mathf.Max(1160, page.rect.width - 2 * Phone.EdgeOf(page) - 60);
        wishes = Panel("Wishes", "Who do you wish for?", size);
        var area = new GameObject("Cards", typeof(RectTransform)).GetComponent<RectTransform>();
        area.SetParent(wishes.GetChild(0), false);
        area.sizeDelta = size - new Vector2(60, 100);
        area.anchoredPosition = new Vector2(0, -36);
        var small = CardPreview.Create(wishes, championPrefab, makeFace);
        wishGrid = CardGrid.Create(area, 7, 2, new int[0], small, makeFace, true);
        wishGrid.Belongs = card => card is ChampionData { isTroop: false };
        wishGrid.Owned = card => Collection.Mine.MissingOf((ChampionData)card).Count == 0;
        wishGrid.StartOver(false, true);
        wishGrid.CountWords = (complete, all) => "Complete: " + complete + " of " + all;
        wishGrid.MarkOf = card => {
            var missing = Collection.Mine.MissingOf((ChampionData)card);
            return card == Collection.Mine.Wish ? new CardGrid.Mark { Words = "Your wish", Color = ScreenLook.Gold }
                : missing.Count == 0 ? new CardGrid.Mark { Words = "You have both", Color = Quiet, Dim = true }
                : missing.Count == 1 ? new CardGrid.Mark { Words = missing[0] == card ? "You have the item" : "Only the item missing", Color = new Color(.62f, .9f, .6f) } : default;
        };
        wishGrid.Clicked = card => {
            var champion = (ChampionData)card;
            if (Collection.Mine.MissingOf(champion).Count == 0) { SoundPlayer.Play(Sound.Denied); return; }
            Collection.Mine.ChooseWish(champion);
            SoundPlayer.Play(Sound.Support);
            Open(null);
        };
    }

    // What the screen says on the first visit.
    public Coach.Step[] Hints() => new[] {
        new Coach.Step { Title = "The Summoning Gate", Words = "Here you turn crystals into new cards. You earn crystals with every match, and you have enough for " + Collection.Mine.Crystals / Summoning.Price + " summons right now." },
        new Coach.Step { Title = "Your wish", Words = "Choose a champion you want. Within " + Summoning.WishWithin + " summons you are certain to have them, together with their signature item.", Spots = new[] { (RectTransform)wishName.transform.parent } },
        new Coach.Step { Title = "Echoes", Words = "A card you have already becomes echoes. Exchange them for exactly the cards you are missing.", Spots = new[] { exchangeButton.Rect } },
        new Coach.Step { Title = "Try it", Words = "Hold the mouse button to break the seal, then click the cards to turn them over. Have fun!", Spots = new[] { many.Rect } }
    };

    // ---------- Choosing ----------

    void Open(RectTransform panel) {
        chances.gameObject.SetActive(panel == chances);
        wishes.gameObject.SetActive(panel == wishes);
        if (panel) panel.SetAsLastSibling();
        if (panel == wishes) wishGrid.Refresh();
    }

    // Closes what is open, or leaves the cards. True when there was something to do.
    public bool StepBack() {
        if (chances.gameObject.activeSelf || wishes.gameObject.activeSelf) { Open(null); return true; }
        if (!show || show.Now == SummonShow.Step.Idle) return false;
        if (show.Now == SummonShow.Step.Finished) Finish(); else show.Skip();
        return true;
    }

    public bool IsSummoning => show && show.Now != SummonShow.Step.Idle;

    void Summon(int count) {
        if (!Collection.Mine.CanSummon(count) || show.Now == SummonShow.Step.Opening || show.Now == SummonShow.Step.Cards) return;
        var results = Collection.Mine.Summon(count, new System.Random());
        if (results == null) return;
        if (IsSummoning) show.Close();
        lastCount = count;
        wallet.HeldEchoes = results.Sum(r => r.Echoes);
        show.Begin(results);
    }

    void Finish() {
        show.Close();
        wallet.HeldEchoes = 0;
    }

    // ---------- The pointer ----------

    Vector2? PlaceOf(PointerEventData e) {
        var rect = picture.rectTransform;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, e.position, e.enterEventCamera ? e.enterEventCamera : e.pressEventCamera, out var point)) return null;
        return (point - rect.rect.min) / rect.rect.size;
    }

    public void OnPointerMove(PointerEventData e) => show.Pointer = PlaceOf(e);
    public void OnPointerExit(PointerEventData e) { show.Pointer = null; mouseDown = false; preview.Release(); }
    public void OnPointerUp(PointerEventData e) {
        // On a phone a tap is enough to read a card in the end.
        if (Phone.On && mouseDown && show.Now == SummonShow.Step.Finished && preview.IsHolding) preview.Show(preview.Held);
        mouseDown = false;
        preview.Release();
    }

    public void OnPointerDown(PointerEventData e) {
        if (e.button != PointerEventData.InputButton.Left) return;
        mouseDown = true;
        show.Pointer = PlaceOf(e);
        // A finger points at a card and presses it at the same time.
        show.Point();
        if (Time.unscaledTime <= clicksFrom) return;
        // Turned cards can be held to see more of them.
        if (show.Pointed && show.Pointed.Revealed && !show.ShowsPainting) preview.Press(show.Pointed.Result.Card);
        else show.Click();
    }

    // ---------- Every frame ----------

    void OnEnable() {
        if (!page) return;
        // The gate is made when it is seen for the first time.
        if (!stage) {
            stage = SummonStage.Create();
            show = SummonShow.Create(transform, stage, championPrefab, makeFace);
            show.EchoPlace = () => {
                var rect = picture.rectTransform;
                return ((Vector2)rect.InverseTransformPoint(wallet.EchoIcon.position) - rect.rect.min) / rect.rect.size;
            };
            show.EchoesArrived = echoes => {
                wallet.HeldEchoes = Mathf.Max(0, wallet.HeldEchoes - echoes);
                wallet.PulseEchoes();
            };
        }
        stage.gameObject.SetActive(true);
        stage.Rest(SummonLook.Get.gate);
        stage.EyePlace += new Vector3(0, 0, -9);
        stage.Jump();
        stage.Rest(SummonLook.Get.gate);
        version = -1;
        mouseDown = false;
        Open(null);
    }

    void OnDisable() {
        if (wallet) wallet.HeldEchoes = 0;
        if (stage) stage.gameObject.SetActive(false);
    }

    void OnDestroy() { if (stage) Destroy(stage.gameObject); }

    // The wallet and the way back are in the header of the page. During a summon there is another way out.
    public void Use(Wallet wallet, MenuButton back) {
        this.wallet = wallet;
        this.back = back;
    }

    void Refresh() {
        version = Collection.Mine.Version;
        var luck = Collection.Mine.Luck;
        var wish = Collection.Mine.Wish;
        var missing = Collection.Mine.MissingOf(wish);
        var item = wish ? DeckList.Get.SignatureOf(wish) : null;
        wishName.text = wish ? wish.CardName : "Nobody left";
        wishWords.text = !wish ? "You have every champion with its signature item."
            : missing.Count == 2 ? "Together with " + item.CardName + ", the signature item."
            : missing[0] == wish ? "You have " + item.CardName + " already." : "You have " + wish.CardName + " already. " + item.CardName + " is missing.";
        if (wish != wishShown || !wish) {
            foreach (var old in wishFaces) if (old) Destroy(old);
            wishShown = wish;
            const float Scale = .56f;
            for (int i = 0; i < 2 && wish; i++) {
                GameObject face;
                if (i == 0) {
                    var view = Instantiate(championPrefab, wishSpot);
                    view.ShowForm(wish, 2);
                    face = view.gameObject;
                } else face = makeFace(item, wishSpot);
                wishFaces[i] = face;
                face.GetComponent<CardMotion>().BecomePicture();
                face.transform.localScale = Vector3.one * Scale;
                ((RectTransform)face.transform).anchoredPosition = new Vector2(i * 110 - 55, 0);
                foreach (var part in face.GetComponentsInChildren<Graphic>()) part.raycastTarget = false;
                face.AddComponent<CanvasGroup>();
                // Both can be held like all other cards.
                var catcher = ScreenLook.Add((RectTransform)face.transform, "Catcher", null, Vector2.zero, new Vector2(190, 310));
                catcher.color = Color.clear;
                catcher.raycastTarget = true;
                HoldSpot.Create(catcher.gameObject, i == 0 ? wish : (CardData)item, preview, new Vector2(190, 310)).Clicked = () => Open(wishes);
            }
        }
        for (int i = 0; i < 2 && wish; i++) wishFaces[i].GetComponent<CanvasGroup>().alpha = missing.Contains(i == 0 ? wish : (CardData)item) ? 1 : .35f;
        change.Button.interactable = wish;
        int dueIn = Mathf.Max(1, Summoning.WishWithin - luck.sinceWish);
        dueWords.text = !wish ? "" : dueIn == 1 ? "<color=#FFBD4D>Your next summon completes your wish</color>"
            : "<color=#FFBD4D>" + (missing.Count == 2 ? "Both cards certain" : "Certain") + "</color> within " + dueIn + " summons";
        dueBar.anchorMax = new Vector2(wish ? Mathf.Clamp01(luck.sinceWish / (float)Summoning.WishWithin) : 1, 1);
        int ultraIn = Summoning.Certain - luck.sinceUltra, superIn = Mathf.Max(1, Summoning.SuperWithin - luck.sinceSuper);
        ultraWords.text = ultraIn == 1 ? "Your next summon is certain to be <color=#FFBD4D>ultra rare</color>" : "<color=#FFBD4D>Ultra rare</color> within " + ultraIn + " summons";
        superWords.text = superIn == 1 ? "Your next summon is <color=#C983FF>super rare</color> or better" : "<color=#C983FF>Super rare</color> or better within " + superIn + " summons";
        ultraBar.anchorMax = new Vector2(Mathf.Clamp01(1 - (ultraIn - 1f) / Summoning.Certain), 1);
        superBar.anchorMax = new Vector2(Mathf.Clamp01(1 - (superIn - 1f) / Summoning.SuperWithin), 1);
        one.Button.interactable = Collection.Mine.CanSummon(1);
        many.Button.interactable = Collection.Mine.CanSummon(Summoning.Many);
        poor.text = Collection.Mine.CanSummon(Summoning.Many) ? "" : "You earn crystals with every match you finish.";
    }

    void Update() {
        if (!stage) return;
        float dt = Mathf.Min(Time.unscaledDeltaTime, .05f);
        if (version != Collection.Mine.Version) Refresh();
        picture.texture = stage.Picture;
        picture.color = Color.white;

        bool busy = IsSummoning;
        choice.alpha = Mathf.MoveTowards(choice.alpha, busy ? 0 : 1, dt * 4);
        choice.blocksRaycasts = choice.interactable = !busy;
        showing.alpha = Mathf.MoveTowards(showing.alpha, busy ? 1 : 0, dt * 4);
        showing.blocksRaycasts = showing.interactable = busy;
        back.gameObject.SetActive(!busy);

        var space = Keyboard.current?.spaceKey;
        // Moving away from a card lets go of it.
        if (busy && preview.IsHolding && (!show.Pointed || show.Pointed.Result.Card != preview.Held)) preview.Release();
        show.Pressing = mouseDown || space != null && space.isPressed;
        if (space != null && space.wasPressedThisFrame && Time.unscaledTime > clicksFrom) show.Next();
        stage.Leaning = show.Pointer is { } spot ? (spot - Vector2.one / 2) * 2 : Vector2.zero;
        show.Frozen = preview.IsOpen;
        if (busy) UpdateShowing(dt);
    }

    void UpdateShowing(float dt) {
        bool finished = show.Now == SummonShow.Step.Finished, cards = show.Now == SummonShow.Step.Cards;
        // Nothing covers the painting of an ultra rare card.
        bool clear = show.ShowsPainting;
        if (show.Hint != "") hint.text = Phone.Words(show.Hint);
        var color = hint.color;
        color.a = Mathf.MoveTowards(color.a, show.Hint != "" && !clear ? 1 : 0, dt * 4);
        hint.color = color;
        if (Phone.On) {
            // Under the cards there is only room for the buttons in the end, so it goes beside them.
            float side = page.rect.width / 2 - 270 - Phone.EdgeOf(page);
            hint.rectTransform.anchoredPosition = finished ? new Vector2(-270 - side / 2, 42) : new Vector2(0, 88);
            hint.rectTransform.sizeDelta = new Vector2(finished ? side - 30 : 900, 40);
        }
        hint.rectTransform.localScale = Vector3.one * (show.Now == SummonShow.Step.Opening ? 1 + .03f * Mathf.Sin(Time.unscaledTime * 4) : 1);
        skip.gameObject.SetActive(!finished);
        all.gameObject.SetActive(cards && show.Cards.Count > 1 && show.CanRevealAll && !clear);
        again.gameObject.SetActive(finished);
        done.gameObject.SetActive(finished);
        holdHint.enabled = finished;
        again.Label.text = lastCount == 1 ? "Summon again" : "Summon " + lastCount + " again";
        again.Button.interactable = Collection.Mine.CanSummon(lastCount);
    }
}
