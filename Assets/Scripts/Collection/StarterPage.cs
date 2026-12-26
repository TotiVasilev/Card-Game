using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

// The first thing a new player sees: the choice of the ready-made deck they start with.
public class StarterPage : MonoBehaviour {
    class Banner {
        public DeckData deck;
        public RectTransform root;
        public Image shade, frame;
        public CanvasGroup words;
        public float lit;
        public bool hovered;
    }

    static readonly Color Quiet = new Color(.8f, .8f, .86f);
    readonly System.Collections.Generic.List<Banner> banners = new System.Collections.Generic.List<Banner>();
    Banner chosen;
    MenuButton begin;
    Text title, words;

    public static StarterPage Create(RectTransform page, Action done) {
        var starter = page.gameObject.AddComponent<StarterPage>();
        starter.Build(page, done);
        return starter;
    }

    void Build(RectTransform page, Action done) {
        var look = ScreenLook.Get;
        // Closer together on a phone.
        float high = Phone.HeightOf(page), less = 800 - high;
        look.Write(page, "Choose your first deck", 50, new Vector2(0, 336 - less * .33f), new Vector2(900, 70), TextAnchor.MiddleCenter, ScreenLook.Cream);
        look.Write(page, "All of its cards are yours at once. You summon the rest with the crystals you earn by playing, and mix them as you like.", 18,
            new Vector2(0, 288 - less * .29f), new Vector2(1100, 30), TextAnchor.MiddleCenter, Quiet);

        var decks = DeckList.Get.decks;
        const float Gap = 12;
        float height = 400 - less * .32f, reach = Phone.On ? Mathf.Max(1200, page.rect.width - 2 * Phone.EdgeOf(page) - 60) : 1200;
        float width = Mathf.Min(170, (reach - Gap * (decks.Count - 1)) / decks.Count);
        for (int i = 0; i < decks.Count; i++) banners.Add(MakeBanner(page, decks[i], new Vector2((i - (decks.Count - 1) / 2f) * (width + Gap), 50 - less * .1f), new Vector2(width, height)));

        title = look.Write(page, "", 36, new Vector2(0, -196 + less * .14f), new Vector2(900, 50), TextAnchor.MiddleCenter, ScreenLook.Cream);
        words = look.Write(page, "", 18, new Vector2(0, -238 + less * .12f), new Vector2(980, 60), TextAnchor.MiddleCenter, Quiet);
        begin = MenuButton.Create(page, "Begin", new Vector2(300, 62), 28, () => {
            if (chosen == null) return;
            Collection.Mine.Start(chosen.deck);
            DeckList.Get.Chosen = chosen.deck;
            SoundPlayer.Play(Sound.FinalForm);
            done();
        });
        begin.Rect.anchoredPosition = new Vector2(0, -316 + less * .19f);
        Choose(null);
    }

    Banner MakeBanner(RectTransform page, DeckData deck, Vector2 place, Vector2 size) {
        var look = ScreenLook.Get;
        var banner = new Banner { deck = deck };
        // A tall slice of the best known champion.
        var window = ScreenLook.Add(page, deck.Title, null, place, size);
        window.color = new Color(.03f, .035f, .07f);
        window.raycastTarget = true;
        banner.root = window.rectTransform;
        var picture = new GameObject("Picture", typeof(RectTransform)).AddComponent<RawImage>();
        picture.transform.SetParent(window.transform, false);
        picture.rectTransform.sizeDelta = size;
        picture.raycastTarget = false;
        if (deck.cover) {
            var art = deck.cover.finalForm.artwork;
            picture.texture = art.texture;
            LivingPicture.Show(picture, null, deck.cover.finalFormMaterial);
            float share = size.x / size.y * art.rect.height / art.rect.width;
            picture.uvRect = share <= 1 ? new Rect(.5f - share / 2, 0, share, 1) : new Rect(0, .5f - .5f / share, 1, 1 / share);
        }
        banner.shade = ScreenLook.Add(window.rectTransform, "Shade", null, Vector2.zero, size);
        banner.frame = ScreenLook.Add(window.rectTransform, "Frame", look.thinFrame, Vector2.zero, size + Vector2.one * 6);
        banner.frame.type = Image.Type.Sliced;
        var plate = ScreenLook.Add(window.rectTransform, "Plate", null, new Vector2(0, -size.y / 2 + 32), new Vector2(size.x, 64));
        plate.color = new Color(.02f, .025f, .05f, .86f);
        look.Write(plate.transform, deck.Title, 19, Vector2.zero, new Vector2(size.x - 10, 60), TextAnchor.MiddleCenter, ScreenLook.Cream);
        var gem = ScreenLook.Add(window.rectTransform, "Gem", look.gem, new Vector2(0, -size.y / 2 + 66), Vector2.one * 24);
        gem.color = deck.cover ? deck.cover.auraColor : ScreenLook.Gold;
        ScreenLook.Add(gem.rectTransform, "Rim", look.gemRim, Vector2.zero, Vector2.one * 27);
        var hover = window.gameObject.AddComponent<HoverSpot>();
        hover.Entered += () => { banner.hovered = true; SoundPlayer.Play(Sound.CardHover); };
        hover.Left += () => banner.hovered = false;
        var button = window.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.onClick.AddListener(() => { SoundPlayer.Play(Sound.CardPick); Choose(banner); });
        return banner;
    }

    void Choose(Banner banner) {
        chosen = banner;
        title.text = banner == null ? "" : banner.deck.Title;
        words.text = banner == null ? Phone.Words("Click a deck to look closer.") : banner.deck.description + "\n" + string.Join("  •  ", banner.deck.cards.OfType<ChampionData>().Where(c => !c.isTroop).Select(c => c.CardName));
        begin.Button.interactable = banner != null;
        begin.gameObject.SetActive(banner != null);
    }

    void Update() {
        float dt = Mathf.Min(Time.unscaledDeltaTime, .05f);
        foreach (var banner in banners) {
            bool on = banner == chosen;
            banner.lit = Mathf.MoveTowards(banner.lit, on ? 1 : banner.hovered ? .6f : 0, dt * 5);
            float ease = banner.lit * banner.lit * (3 - 2 * banner.lit);
            banner.shade.color = new Color(.02f, .025f, .05f, Mathf.Lerp(chosen == null ? .3f : .55f, 0, ease));
            banner.frame.color = Color.Lerp(new Color(.55f, .55f, .6f), Color.white, ease);
            banner.root.localScale = Vector3.one * (1 + .05f * ease);
            if (on) banner.root.SetAsLastSibling();
        }
    }
}
