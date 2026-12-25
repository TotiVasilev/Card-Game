using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

// What belongs to the player: cards, crystals for summons, echoes for the exchange, and the decks they have built.
// It is saved on this computer after every change.
public class Collection {
    public const int WelcomeCrystals = 100000, FirstWinCrystals = 600, LessonCrystals = 1000, MostDecks = 20;

    [Serializable]
    class SavedDeck {
        public string id, title, cover;
        public List<string> cards = new List<string>();
    }

    [Serializable]
    class Saved {
        public string starter = "", lastWin = "";
        public List<string> cards = new List<string>();
        public int crystals, echoes, summons, decksMade;
        // Files from when there were two gates have no version.
        public int version;
        public Luck luck = new Luck();
        // The tutorial has been played or skipped, and the hints the player has seen.
        public bool learned;
        public List<string> hints = new List<string>();
        public List<SavedDeck> decks = new List<SavedDeck>();
    }

    static Collection mine;
    public static Collection Mine => mine ??= Load();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Forget() => mine = null;

    public static string FilePath => Path.Combine(Application.persistentDataPath, "Collection.json");

    // Goes up with every change, so that the screens know when to look again.
    public int Version { get; private set; }

    Saved saved;
    readonly HashSet<CardData> owned = new HashSet<CardData>();
    readonly List<DeckData> decks = new List<DeckData>();

    // ---------- Saving ----------

    static Collection Load() {
        var collection = new Collection();
        // When the file is damaged, for example because the power went out, the copy from before the last change is used.
        collection.saved = Read(FilePath) ?? Read(FilePath + ".old") ?? new Saved();
        collection.Unpack();
        return collection;
    }

    // Deletes everything that belongs to the player.
    public static void StartOver() {
        foreach (var path in new[] { FilePath, FilePath + ".old", FilePath + ".new" }) File.Delete(path);
        mine = null;
    }

    static Saved Read(string path) {
        try { return File.Exists(path) ? JsonUtility.FromJson<Saved>(File.ReadAllText(path)) : null; }
        catch (Exception error) {
            Debug.LogWarning("The collection can't be read: " + error.Message);
            return null;
        }
    }

    void Unpack() {
        foreach (var card in saved.cards.Select(CardCatalog.Find).Where(c => c)) owned.Add(card);
        // Whoever started when there were fewer crystals gets more of them, once for every version.
        if (HasStarted && saved.version < 2) saved.crystals += 7000;
        if (HasStarted && saved.version < 3) saved.crystals += 100000;
        saved.version = 3;
        RenewWish();
        foreach (var entry in saved.decks) {
            var deck = NewDeck(entry.id);
            deck.displayName = entry.title;
            deck.cover = CardCatalog.Find(entry.cover) as ChampionData;
            deck.cards = entry.cards.Select(CardCatalog.Find).Where(c => c).ToList();
            decks.Add(deck);
        }
    }

    void Save() {
        Version++;
        saved.cards = owned.Select(CardCatalog.IdOf).ToList();
        saved.decks = decks.Select(d => new SavedDeck {
            id = d.name, title = d.displayName, cover = d.cover ? CardCatalog.IdOf(d.cover) : "", cards = d.cards.Select(CardCatalog.IdOf).ToList()
        }).ToList();
        try {
            string path = FilePath, fresh = path + ".new";
            File.WriteAllText(fresh, JsonUtility.ToJson(saved));
            if (File.Exists(path)) File.Replace(fresh, path, path + ".old");
            else File.Move(fresh, path);
        } catch (Exception error) when (error is IOException || error is UnauthorizedAccessException) {
            Debug.LogWarning("The collection can't be saved: " + error.Message);
        }
    }

    // ---------- Cards and currencies ----------

    public int Crystals => saved.crystals;
    public int Echoes => saved.echoes;
    public int Summons => saved.summons;

    public bool Has(CardData card) => card && owned.Contains(card);
    public int CountOf(DeckData deck) => deck.cards.Count(Has);

    // Everybody starts with one ready-made deck of their choice.
    public bool HasStarted => !string.IsNullOrEmpty(saved.starter);

    public void Start(DeckData starter) {
        if (HasStarted) return;
        saved.starter = starter.name;
        saved.crystals += WelcomeCrystals;
        owned.UnionWith(starter.cards);
        RenewWish();
        Save();
    }

    public void Earn(int crystals, int echoes = 0) {
        saved.crystals += crystals;
        saved.echoes += echoes;
        Save();
    }

    // Gives cards for nothing.
    public void Give(IEnumerable<CardData> cards) {
        owned.UnionWith(cards);
        RenewWish();
        Save();
    }

    // The crystals for a match that has ended, and whether the first victory of the day is part of them.
    public int Reward(bool online, bool won, int rounds, out bool firstToday) {
        firstToday = false;
        // A match that was given up at once is worth nothing, for both players.
        if (rounds < 3) return 0;
        string today = DateTime.Now.ToString("yyyy-MM-dd");
        firstToday = won && saved.lastWin != today;
        int crystals = online ? won ? 500 : 300 : won ? 400 : 200;
        if (firstToday) {
            crystals += FirstWinCrystals;
            saved.lastWin = today;
        }
        Earn(crystals);
        return crystals;
    }

    // ---------- First steps ----------

    public bool HasLearned => saved.learned;

    // After the tutorial, also when it was skipped. Returns the crystals for playing it, which there are only once.
    public int Learn(bool played) {
        int crystals = played && !saved.hints.Contains("lesson") ? LessonCrystals : 0;
        if (played) MarkHint("lesson");
        saved.learned = true;
        Earn(crystals);
        return crystals;
    }

    // True the first time it is asked for a hint.
    public bool NeedsHint(string hint) => !saved.hints.Contains(hint);
    public void MarkHint(string hint) {
        if (NeedsHint(hint)) saved.hints.Add(hint);
        Save();
    }

    // ---------- Buying ----------

    // The crystals for all cards of a ready-made deck that the player doesn't have.
    public int PriceOf(DeckData deck) => deck.cards.Where(c => !Has(c)).Sum(c => Rarities.Of(c).Crystals());

    public bool Purchase(DeckData deck) {
        int price = PriceOf(deck);
        if (price == 0 || saved.crystals < price) return false;
        saved.crystals -= price;
        owned.UnionWith(deck.cards);
        RenewWish();
        Save();
        return true;
    }

    // Buys a card the player doesn't have for echoes.
    public bool Exchange(CardData card) {
        int price = Rarities.Of(card).Price();
        if (Has(card) || saved.echoes < price) return false;
        saved.echoes -= price;
        owned.Add(card);
        RenewWish();
        Save();
        return true;
    }

    // ---------- Summoning ----------

    // Counts toward the certain cards.
    public Luck Luck => saved.luck;
    public ChampionData Wish => CardCatalog.Find(saved.luck.wish) as ChampionData;
    public bool CanSummon(int count) => saved.crystals >= count * Summoning.Price;

    // What is still missing of a champion: the champion, its signature item, or both.
    public List<CardData> MissingOf(ChampionData champion) =>
        champion ? new CardData[] { champion, DeckList.Get.SignatureOf(champion) }.Where(c => c && !Has(c)).ToList() : new List<CardData>();

    // Everyone the player can wish for.
    public static IEnumerable<ChampionData> Wishes => CardCatalog.All.OfType<ChampionData>().Where(c => !c.isTroop);

    // Null when there are not enough crystals. Everything is saved before the player gets to see it.
    public List<Summoned> Summon(int count, System.Random random) {
        if (!CanSummon(count)) return null;
        saved.crystals -= count * Summoning.Price;
        saved.summons += count;
        var results = new List<Summoned>();
        for (int i = 0; i < count; i++) {
            var card = Summoning.Draw(saved.luck, MissingOf(Wish), random);
            var rarity = Rarities.Of(card);
            bool isNew = owned.Add(card);
            int echoes = isNew ? 0 : rarity.Echoes();
            saved.echoes += echoes;
            results.Add(new Summoned { Card = card, Rarity = rarity, IsNew = isNew, Echoes = echoes });
            if (Wish && MissingOf(Wish).Count == 0) saved.luck.sinceWish = 0;
            RenewWish();
        }
        Save();
        return results;
    }

    // Chooses the wish by hand. The summons that were counted stay.
    public void ChooseWish(ChampionData champion) {
        if (MissingOf(champion).Count == 0) return;
        saved.luck.wish = CardCatalog.IdOf(champion);
        Save();
    }

    // Nobody wishes for something they have. The next one is somebody who is almost complete, or of the same faction.
    void RenewWish() {
        if (MissingOf(Wish).Count > 0) return;
        string faction = Wish ? Wish.faction : "";
        var next = Wishes.Where(c => MissingOf(c).Count > 0).OrderBy(c => MissingOf(c).Count == 1 ? 0 : c.faction == faction ? 1 : 2).FirstOrDefault();
        saved.luck.wish = next ? CardCatalog.IdOf(next) : "";
        Version++;
    }

    // ---------- Decks ----------

    public IReadOnlyList<DeckData> Decks => decks;

    static DeckData NewDeck(string id) {
        var deck = ScriptableObject.CreateInstance<DeckData>();
        deck.name = id;
        deck.IsOwn = true;
        return deck;
    }

    // A new deck, empty or with the cards of another one that the player has. Null when there are too many already.
    public DeckData AddDeck(DeckData like = null) {
        if (decks.Count >= MostDecks) return null;
        var deck = NewDeck("Own " + ++saved.decksMade);
        deck.displayName = like ? "My " + like.Title : "Deck " + saved.decksMade;
        if (deck.displayName.Length > DeckData.LongestTitle) deck.displayName = like.Title;
        if (like) {
            deck.cards = like.cards.Where(Has).ToList();
            deck.cover = like.cover;
        }
        decks.Insert(0, deck);
        Save();
        return deck;
    }

    public void RemoveDeck(DeckData deck) {
        if (decks.Remove(deck)) Save();
    }

    // Call this after changing one of the player's decks.
    public void KeepDeck(DeckData deck) {
        if (!deck.cards.Contains(deck.cover)) deck.cover = deck.cards.OfType<ChampionData>().OrderBy(c => c.isTroop ? 1 : 0).FirstOrDefault();
        Save();
    }

    // Ready-made decks can be used as soon as the player has all their cards, and own decks when they follow the rules.
    public bool CanUse(DeckData deck) => deck.IsOwn ? deck.Problems().Count == 0 : CountOf(deck) == deck.cards.Count;

    public List<DeckData> UsableDecks => decks.Concat(DeckList.Get.decks).Where(CanUse).ToList();
}
