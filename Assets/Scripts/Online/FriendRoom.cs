using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Unity.Services.Core;
using Unity.Services.Lobbies;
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
// When the connection breaks, or a phone was busy with another app, the two find each other again and go on.
public class FriendRoom {
    // Change this whenever different versions of the game can't play with each other any more.
    const int Protocol = 10;
    enum Message : byte { Hello, Start, Move, Again, Refused, Back }
    // After this many seconds without a picture the game was asleep, and the connection is lost.
    const int Nap = 8;
    // How long a match waits for a player who is away, and a guest for a host.
    const int Patience = 90, GuestPatience = 240;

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

    // The match goes on, but the other player can't be reached right now.
    public bool Away { get; private set; }
    // It was this player who was gone.
    public bool Returning { get; private set; }
    public int SecondsLeft => Mathf.Max(0, Patience - (int)(DateTime.UtcNow - since).TotalSeconds);
    // A guest has found the room, but the host is busy with another app.
    public bool HostIsOut { get; private set; }

    readonly Queue<Move> moves = new Queue<Move>();
    MeetingPlace place;
    RelayLink link;
    OnlineMatch match;
    bool hosting, ranInBackground;
    DateTime lastTick = DateTime.UtcNow, since;

    // Everything that was said since the players met, and how much of the friend's words has arrived. With a new
    // connection both sides only repeat what the other one has missed.
    readonly List<byte[]> said = new List<byte[]>();
    int heard, meeting;
    bool talking;

    // ---------- Opening and closing ----------

    public async void Open() {
        var mine = Begin(RoomState.Opening, true);
        try {
            string door = await NewLink().Host();
            if (place != mine) return;
            await mine.Open(door);
            if (place != mine) return;
            Code = mine.Code;
            // A quick friend can't be here yet, because nobody has seen the code.
            State = RoomState.Waiting;
        } catch (Exception error) { if (place == mine) Fail(error); }
    }

    public async void Join(string code) {
        var mine = Begin(RoomState.Joining, false);
        try {
            await mine.Find(code);
            if (place == mine) GoToHost(mine);
        } catch (Exception error) { if (place == mine) Fail(error); }
    }

    MeetingPlace Begin(RoomState state, bool host) {
        Close();
        State = state;
        hosting = host;
        since = DateTime.UtcNow;
        // The match has to go on while the window is in the background.
        ranInBackground = Application.runInBackground;
        Application.runInBackground = true;
        return place = new MeetingPlace();
    }

    RelayLink NewLink() {
        link?.Close(false);
        talking = false;
        var mine = link = new RelayLink { FriendComesBack = State == RoomState.Playing };
        mine.Connected += () => { if (!hosting) Send(Message.Hello, w => { w.Write(Fingerprint()); w.Write(meeting); w.Write(heard); WriteDeck(w, DeckList.Get.Chosen); }); };
        mine.Received += Receive;
        mine.Lost += OnLost;
        return mine;
    }

    // The guest looks up the door and goes there, until the host is found.
    async void GoToHost(MeetingPlace mine) {
        if (mine.Busy) return;
        mine.Busy = true;
        while (place == mine) {
            try {
                string door = await mine.FindDoor();
                if (place != mine) break;
                var way = NewLink();
                await way.Join(door);
                while (place == mine && link == way && !way.IsConnected && !way.Failed) await Task.Delay(100);
                if (way.IsConnected) break;
            } catch (Exception error) {
                if (place != mine) break;
                if (MeetingPlace.IsGone(error)) { RoomWasClosed(); break; }
            }
            HostIsOut = true;
            await Task.Delay(2000);
        }
        mine.Busy = false;
    }

    // The host opens a new room, and changes the door at the meeting place.
    async void OpenAgain(MeetingPlace mine) {
        if (mine.Busy) return;
        mine.Busy = true;
        while (place == mine) {
            try {
                string door = await NewLink().Host();
                if (place != mine) break;
                await mine.ChangeDoor(door);
                break;
            } catch (Exception error) {
                if (place != mine) break;
                if (MeetingPlace.IsGone(error)) { RoomWasClosed(); break; }
            }
            await Task.Delay(2000);
        }
        mine.Busy = false;
    }

    void RoomWasClosed() {
        if (State == RoomState.Playing) EndWith(true);
        else Close(hosting ? "The room was closed. Create a new one." : "Your friend has closed the room.");
    }

    void EndWith(bool left) {
        Close();
        FriendGone?.Invoke(left);
    }

    public void Close(string problem = "") {
        Problem = problem;
        State = RoomState.Closed;
        Code = null;
        match = null;
        moves.Clear();
        IWantMore = FriendWantsMore = Away = Returning = HostIsOut = talking = false;
        said.Clear();
        heard = meeting = 0;
        if (place == null) return;
        link?.Dispose();
        link = null;
        place.Close();
        place = null;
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
        if (error is LobbyServiceException lobby) {
            if (lobby.Reason == LobbyExceptionReason.LobbyFull) return "Somebody else is in this room already.";
            if (lobby.Reason == LobbyExceptionReason.PaymentRequired) return "Online play isn't switched on for this game yet.";
            if (MeetingPlace.IsGone(lobby) || lobby.Reason == LobbyExceptionReason.InvalidJoinCode || lobby.Reason == LobbyExceptionReason.ValidationError
                || lobby.Reason == LobbyExceptionReason.InvalidArgument || lobby.Reason == LobbyExceptionReason.LobbyConflict)
                return "There is no room with this code. Check it with your friend.";
        }
        if (error is ServicesInitializationException) return "Online play isn't set up for this game yet.";
        return "The online service can't be reached. Try again in a moment.";
    }

    void OnLost(bool left) {
        talking = false;
        if (State != RoomState.Playing) return;
        // Otherwise a guest left before the match began, and the room stays open for the next one.
        if (left) EndWith(true);
        else WaitForFriend(false);
    }

    void WaitForFriend(bool returning) {
        if (!Away || returning) since = DateTime.UtcNow;
        Returning = returning;
        Away = true;
        // A host only has to stay where they are, as long as the room is there.
        if (!hosting) GoToHost(place);
    }

    void FriendIsBack() {
        Away = Returning = HostIsOut = false;
        talking = true;
    }

    // ---------- Messages ----------

    // Call this every frame.
    public void Tick() {
        var now = DateTime.UtcNow;
        double pause = (now - lastTick).TotalSeconds;
        lastTick = now;
        if (place == null) return;
        if (pause > Nap) {
            if (State == RoomState.Playing) {
                link?.Close(false);
                WaitForFriend(true);
            }
            if (hosting && State != RoomState.Opening) OpenAgain(place);
        } else if (link != null && link.RoomIsGone && State != RoomState.Opening) {
            if (State == RoomState.Playing && !Away) WaitForFriend(true);
            OpenAgain(place);
        }
        link?.Tick();
        place?.Beat();
        double waited = (now - since).TotalSeconds;
        if (Away && waited > Patience) EndWith(false);
        else if (State == RoomState.Joining && waited > GuestPatience) Close("Your friend didn't come back to the game.");
    }

    void Send(Message kind, Action<BinaryWriter> write = null) => link?.Send(Pack(kind, write));

    // For everything that must not get lost, even when the connection does.
    void Say(Message kind, Action<BinaryWriter> write = null) {
        var words = Pack(kind, write);
        said.Add(words);
        if (talking) link.Send(words);
    }

    void Repeat(int known) {
        for (int i = Mathf.Max(0, known); i < said.Count; i++) link.Send(said[i]);
    }

    static byte[] Pack(Message kind, Action<BinaryWriter> write) {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write((byte)kind);
        write?.Invoke(writer);
        writer.Flush();
        return stream.ToArray();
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
        if (kind == Message.Start || kind == Message.Move || kind == Message.Again) heard++;
        if (kind == Message.Hello && hosting) {
            bool same = reader.ReadString() == Fingerprint();
            int theirMeeting = reader.ReadInt32(), known = reader.ReadInt32();
            if (State == RoomState.Playing) {
                // A friend whose game was closed in between has forgotten the match.
                if (!same || theirMeeting != meeting) { EndWith(true); return; }
                FriendIsBack();
                Send(Message.Back, w => w.Write(heard));
                Repeat(known);
                return;
            }
            var theirs = same ? ReadDeck(reader) : null;
            if (theirs == null || !IsAllowed(theirs)) {
                Send(Message.Refused);
                Problem = "Your friend has a different version of the game.";
                return;
            }
            match = new OnlineMatch { Mine = DeckList.Get.Chosen, Theirs = theirs, Hosting = true };
            said.Clear();
            heard = 0;
            do meeting = Guid.NewGuid().GetHashCode(); while (meeting == 0);
            FriendIsBack();
            link.FriendComesBack = true;
            StartMatch();
        } else if (kind == Message.Start && !hosting) {
            meeting = reader.ReadInt32();
            int seed = reader.ReadInt32();
            FriendIsBack();
            var theirs = ReadDeck(reader);
            var mine = ReadDeck(reader);
            if (theirs != null && mine != null) Begin(new OnlineMatch { Mine = mine, Theirs = theirs, Seed = seed });
        } else if (kind == Message.Back && !hosting) {
            FriendIsBack();
            Repeat(reader.ReadInt32());
        } else if (kind == Message.Move && State == RoomState.Playing) moves.Enqueue(Move.Read(reader));
        else if (kind == Message.Again && State == RoomState.Playing) {
            FriendWantsMore = true;
            StartAgainIfBothWant();
        } else if (kind == Message.Refused) Close("Your friend has a different version of the game.");
    }

    void StartMatch() {
        match.Seed = Guid.NewGuid().GetHashCode();
        Say(Message.Start, w => { w.Write(meeting); w.Write(match.Seed); WriteDeck(w, match.Mine); WriteDeck(w, match.Theirs); });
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

    public void Tell(Move move) => Say(Message.Move, move.Write);

    public bool TryGetMove(out Move move) => moves.TryDequeue(out move);

    // The next match starts as soon as both players have asked for it.
    public void AskAgain() {
        if (State != RoomState.Playing || IWantMore) return;
        IWantMore = true;
        Say(Message.Again);
        StartAgainIfBothWant();
    }

    void StartAgainIfBothWant() {
        if (hosting && IWantMore && FriendWantsMore) StartMatch();
    }
}
