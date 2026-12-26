using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

// The screen where echoes become cards the player doesn't have yet.
public class ExchangePage : MonoBehaviour {
    static readonly Color Quiet = new Color(.78f, .78f, .85f), Violet = new Color(.9f, .72f, 1), Short = new Color(1, .6f, .5f);

    ScreenLook look;
    CardGrid grid;
    CardPreview preview;
    Text words;
    MenuButton take;
    Image icon;
    CardData chosen;
    int version = -1;
    // A card that was just bought is celebrated for a moment.
    CanvasGroup gained;
    float gainedAt = -10;
    Func<CardData, Transform, GameObject> makeFace;
    CardView championPrefab;

    public static ExchangePage Create(RectTransform page, CardView championPrefab, Func<CardData, Transform, GameObject> makeFace) {
        var exchange = page.gameObject.AddComponent<ExchangePage>();
        exchange.look = ScreenLook.Get;
        exchange.makeFace = makeFace;
        exchange.championPrefab = championPrefab;
        exchange.Build(page);
        return exchange;
    }

    void Build(RectTransform page) {
        var area = new GameObject("Cards", typeof(RectTransform)).GetComponent<RectTransform>();
        area.SetParent(page, false);
        float less = 800 - Phone.HeightOf(page), width = Phone.On ? Mathf.Max(1220, page.rect.width - 2 * Phone.EdgeOf(page) - 40) : 1220;
        area.sizeDelta = new Vector2(width, 612 - less);
        area.anchoredPosition = new Vector2(0, -4);

        var bar = ScreenLook.Add(page, "Bar", null, new Vector2(0, -356 + less / 2), new Vector2(1220, 66));
        bar.color = new Color(.03f, .035f, .07f, .94f);
        look.AddFrame(bar.rectTransform, 3);
        words = look.Write(bar.transform, "", 20, new Vector2(-120, 0), new Vector2(900, 60), TextAnchor.MiddleLeft, Quiet);
        Phone.Fit(words, 16);
        take = MenuButton.Create(bar.transform, "Take it", new Vector2(220, 48), 21, Take);
        take.Rect.anchoredPosition = new Vector2(484, 0);
        icon = ScreenLook.Add(bar.rectTransform, "Echo", look.echo, new Vector2(346, 0), Vector2.one * 44);

        preview = CardPreview.Create(page, championPrefab, makeFace);
        grid = CardGrid.Create(area, 7, 2, Enumerable.Range(0, 6), preview, makeFace);
        grid.Belongs = card => !Collection.Mine.Has(card);
        grid.MarkOf = card => {
            int price = Rarities.Of(card).Price();
            return new CardGrid.Mark { Words = price + " echoes", Color = card == chosen ? ScreenLook.Gold : price <= Collection.Mine.Echoes ? Violet : Short, Dim = false };
        };
        grid.Clicked = card => {
            chosen = card;
            SoundPlayer.Play(Sound.CardPick);
            Show();
        };
        gained = new GameObject("Gained", typeof(RectTransform)).AddComponent<CanvasGroup>();
        gained.transform.SetParent(page, false);
        gained.blocksRaycasts = false;
        gained.alpha = 0;
    }

    void OnEnable() { version = -1; chosen = null; gainedAt = -10; }

    void Take() {
        if (!chosen) return;
        var card = chosen;
        if (!Collection.Mine.Exchange(card)) { SoundPlayer.Play(Sound.Denied); return; }
        chosen = null;
        Celebrate(card);
        Show();
        words.text = card.CardName + " is yours now.";
    }

    void Celebrate(CardData card) {
        foreach (Transform child in gained.transform) Destroy(child.gameObject);
        var rarity = Rarities.Of(card);
        var light = ScreenLook.Add((RectTransform)gained.transform, "Light", look.glow, Vector2.zero, new Vector2(900, 900));
        light.color = rarity.Color();
        GameObject face;
        if (card is ChampionData { isTroop: false } champion) {
            var view = Instantiate(championPrefab, gained.transform);
            view.ShowForm(champion, 2);
            face = view.gameObject;
        } else face = makeFace(card, gained.transform);
        face.GetComponent<CardMotion>().BecomePicture();
        ((RectTransform)face.transform).anchoredPosition = Vector2.zero;
        gained.transform.SetAsLastSibling();
        gainedAt = Time.unscaledTime;
        SoundPlayer.Play(Sound.EchoGain);
        SoundPlayer.Play(rarity >= Rarity.SuperRare ? Sound.RevealSuper : rarity == Rarity.Rare ? Sound.RevealRare : Sound.RevealCommon);
    }

    void Show() {
        version = Collection.Mine.Version;
        int missing = CardCatalog.All.Count(c => !Collection.Mine.Has(c));
        if (!chosen) {
            words.text = missing == 0 ? "You have every card there is." : "Cards you summon twice become echoes. Choose one of the " + missing + " cards you don't have, or hold one to read it.";
            words.color = Quiet;
        } else {
            int price = Rarities.Of(chosen).Price(), lacking = price - Collection.Mine.Echoes;
            words.text = lacking > 0 ? chosen.CardName + " costs " + price + " echoes. You need " + lacking + " more." : chosen.CardName + " for " + price + " echoes?";
            words.color = lacking > 0 ? Short : ScreenLook.Cream;
            take.Button.interactable = lacking <= 0;
        }
        take.gameObject.SetActive(chosen);
        icon.enabled = chosen;
        grid.Refresh();
    }

    void Update() {
        if (version != Collection.Mine.Version) Show();
        float age = Time.unscaledTime - gainedAt;
        gained.alpha = Mathf.Clamp01(age * 8) * Mathf.Clamp01((1.7f - age) * 3);
        float grown = 1 - Mathf.Pow(1 - Mathf.Clamp01(age * 3.2f), 3);
        gained.transform.localScale = Vector3.one * Mathf.Lerp(.7f, 1.35f, grown);
    }
}
