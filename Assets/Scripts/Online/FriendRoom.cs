using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Relay;
using UnityEngine;

public enum RoomState { Closed, Opening, Waiting, Joining, Playing }

// What both computers need to start the same match.
public class OnlineMatch {
    public DeckData Mine, Theirs;
    public int Seed;
    public bool Hosting;
}

// A room for two players. One opens it and gets a code, the other one joins with it, and the match starts at once.
public class FriendRoom {
    // Change this whenever different versions of the game can't play with each other any more.
    const int Protocol = 7;
    enum Message : byte { Hello, Start, Move, Again, Refused }

    public RoomState State { get; private set; }
    public string Code { get; private set; }
    // Why the last attempt didn't work, for the player to read. Empty when nothing is wrong.
    public string Problem { get; private set; } = "";
    // Who wants another match after this one.
    public bool IWantMore { get; private set; }
    public bool FriendWantsMore { get; private set; }

    public event Action<OnlineMatch> Started;
    // The other player is gone in the middle of a match or after it. True when they left on purpose.
    public event Action<bool> FriendGone;

    readonly Queue<Move> moves = new Queue<Move>();
    RelayLink link;
    OnlineMatch match;
    bool hosting, ranInBackground;

    // ---------- Opening and closing ----------

    public async void Open() {
        var mine = Begin(RoomState.Opening);
        hosting = true;
        try {
            string code = await mine.Host();
            if (link != mine) return;
            Code = code;
            // A quick friend can't be here yet, because nobody has seen the code.
            State = RoomState.Waiting;
        } catch (Exception error) { if (link == mine) Fail(error); }
    }

    public async void Join(string code) {
        var mine = Begin(RoomState.Joining);
        hosting = false;
        try { await mine.Join(code); }
        catch (Exception error) { if (link == mine) Fail(error); }
    }

    RelayLink Begin(RoomState state) {
        Close();
        State = state;
        // The match has to go on while the window is in the background.
        ranInBackground = Application.runInBackground;
        Application.runInBackground = true;
        link = new RelayLink();
        link.Connected += () => { if (!hosting) Send(Message.Hello, w => { w.Write(Fingerprint()); WriteDeck(w, DeckList.Get.Chosen); }); };
        link.Received += Receive;
        link.Lost += OnLost;
        return link;
    }

    public void Close(string problem = "") {
        Problem = problem;
        State = RoomState.Closed;
        Code = null;
        match = null;
        moves.Clear();
        IWantMore = FriendWantsMore = false;
        if (link == null) return;
        link.Dispose();
        link = null;
        Application.runInBackground = ranInBackground;
    }

    void Fail(Exception error) {
        Debug.LogWarning("Online play: " + error);
        Close(Explain(error));
    }

    static string Explain(Exception error) {
        if (Application.internetReachability == NetworkReachability.NotReachable) return "There is no internet connection.";
        if (error is RelayServiceException relay) {
            if (relay.Reason == RelayExceptionReason.JoinCodeNotFound || relay.Reason == RelayExceptionReason.InvalidRequest
                || relay.Reason == RelayExceptionReason.EntityNotFound || relay.Reason == RelayExceptionReason.InvalidArgument)
                return "There is no room with this code. Check it with your friend.";
            if (relay.Reason == RelayExceptionReason.Forbidden || relay.Reason == RelayExceptionReason.InactiveProject || relay.Reason == RelayExceptionReason.PaymentRequired)
                return "Online play isn't switched on for this game yet.";
        }
        if (error is ServicesInitializationException) return "Online play isn't set up for this game yet.";
        return "The online service can't be reached. Try again in a moment.";
    }

    void OnLost(bool left) {
        if (State == RoomState.Playing) {
            Close();
            FriendGone?.Invoke(left);
        } else if (State == RoomState.Joining) Close("Your friend's room didn't answer. Ask for a new code.");
        // Otherwise a guest left before the match began, and the room stays open for the next one.
    }

    // ---------- Messages ----------

    // Call this every frame.
    public void Tick() => link?.Tick();

    void Send(Message kind, Action<BinaryWriter> write = null) {
        if (link == null) return;
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write((byte)kind);
        write?.Invoke(writer);
        writer.Flush();
        link.Send(stream.ToArray());
    }

    void Receive(byte[] message) {
        try {
            using var reader = new BinaryReader(new MemoryStream(message));
            Read((Message)reader.ReadByte(), reader);
        } catch (Exception error) when (error is IOException || error is ArgumentException) {
            Debug.LogWarning("Online play: unreadable message. " + error.Message);
        }
    }

    void Read(Message kind, BinaryReader reader) {
        if (kind == Message.Hello && hosting && State != RoomState.Playing) {
            bool same = reader.ReadString() == Fingerprint();
            var theirs = same ? ReadDeck(reader) : null;
            if (theirs == null || !IsAllowed(theirs)) {
                Send(Message.Refused);
                Problem = "Your friend has a different version of the game.";
                return;
            }
            match = new OnlineMatch { Mine = DeckList.Get.Chosen, Theirs = theirs, Hosting = true };
            StartMatch();
        } else if (kind == Message.Start && !hosting) {
            int seed = reader.ReadInt32();
            var theirs = ReadDeck(reader);
            var mine = ReadDeck(reader);
            if (theirs != null && mine != null) Begin(new OnlineMatch { Mine = mine, Theirs = theirs, Seed = seed });
        } else if (kind == Message.Move && State == RoomState.Playing) moves.Enqueue(Move.Read(reader));
        else if (kind == Message.Again && State == RoomState.Playing) {
            FriendWantsMore = true;
            StartAgainIfBothWant();
        } else if (kind == Message.Refused) Close("Your friend has a different version of the game.");
    }

    void StartMatch() {
        match.Seed = Guid.NewGuid().GetHashCode();
        Send(Message.Start, w => { w.Write(match.Seed); WriteDeck(w, match.Mine); WriteDeck(w, match.Theirs); });
        Begin(match);
    }

    void Begin(OnlineMatch next) {
        match = next;
        moves.Clear();
        IWantMore = FriendWantsMore = false;
        Problem = "";
        State = RoomState.Playing;
        Started?.Invoke(match);
    }

    // Decks are sent as lists of cards, because the players build their own. Both computers know the cards by the same numbers.
    static void WriteDeck(BinaryWriter writer, DeckData deck) {
        var known = CardCatalog.All.ToList();
        writer.Write(deck.Title);
        writer.Write((byte)deck.cards.Count);
        foreach (var card in deck.cards) writer.Write((ushort)known.IndexOf(card));
    }

    static DeckData ReadDeck(BinaryReader reader) {
        var deck = ScriptableObject.CreateInstance<DeckData>();
        deck.displayName = reader.ReadString();
        for (int left = reader.ReadByte(); left > 0; left--) {
            int number = reader.ReadUInt16();
            if (number >= CardCatalog.All.Count) return null;
            deck.cards.Add(CardCatalog.All[number]);
        }
        return deck;
    }

    // Either one of the ready-made decks, or one that follows the rules.
    static bool IsAllowed(DeckData deck) => deck.Problems().Count == 0 || DeckList.Get.decks.Exists(d => d.cards.SequenceEqual(deck.cards));

    // Equal when both players have the same cards, which they need to play the same match.
    static string Fingerprint() {
        var words = DeckList.Get.decks.SelectMany(d => d.cards.Select(c => c.CardName
            + (c is ChampionData champion ? string.Concat(new[] { champion.baseForm, champion.signatureForm, champion.finalForm }.Select(f => " " + f.attack + "/" + f.defense))
                : c is EquipmentData item ? " " + item.attackBonus + "/" + item.defenseBonus : "")).Prepend(d.name));
        uint sum = 2166136261;
        foreach (char letter in string.Join("|", words)) unchecked { sum = (sum ^ letter) * 16777619; }
        return Protocol + "." + sum;
    }

    // ---------- During a match ----------

    public void Tell(Move move) => Send(Message.Move, move.Write);

    public bool TryGetMove(out Move move) => moves.TryDequeue(out move);

    // The next match starts as soon as both players have asked for it.
    public void AskAgain() {
        if (State != RoomState.Playing || IWantMore) return;
        IWantMore = true;
        Send(Message.Again);
        StartAgainIfBothWant();
    }

    void StartAgainIfBothWant() {
        if (hosting && IWantMore && FriendWantsMore) StartMatch();
    }
}
