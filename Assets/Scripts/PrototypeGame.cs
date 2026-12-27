using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Connects the rules in MatchState to the cards and buttons in the scene.
public partial class PrototypeGame : MonoBehaviour {
    // Where one side's cards go. Move these objects in the scene to change the layout.
    [System.Serializable]
    public class Side {
        public RectTransform hand, deck, discard;
        public RectTransform[] slots;
        [Tooltip("Places for support cards, and one for a field card.")]
        public RectTransform[] supportSlots;
        public RectTransform fieldSlot;
        public Text deckCount, discardCount;
        public LifeView life;
    }

    [Header("Cards")]
    public CardView championPrefab;
    public EquipmentCardView equipmentPrefab;
    public SupportCardView supportPrefab;

    [Header("Scene")]
    public Side player;
    public Side opponent;
    public RectTransform cardLayer;
    public BoardBackground background;
    public BattleEffects effects;
    public TargetArrow arrow;
    public Button battle, endTurn, restart, boardZone, discardZone;
    public Image discardGlow;
    public Image[] actionPips;
    public Text turnTitle, message;
    public CardDetailView details;
    public HoldRing holdRing;
    public GameObject endScreen;
    public Text endTitle, endMessage;
    public Button playAgain;

    [Header("Feel")]
    public float handScale = .72f;
    public float boardScale = .62f, supportScale = .36f, pileScale = .5f, hoverScale = 1f, targetHoverScale = .7f;
    public float opponentDelay = .9f, dealDelay = .12f;
    [Tooltip("Seconds to hold the left button on a card before its details open.")]
    public float holdTime = .55f;
    [Tooltip("Seconds a player has to think in a turn. The time stands still while cards take effect.")]
    public float turnSeconds = 45;

    static readonly Color Playable = new Color(1, .78f, .35f, .3f), Selected = new Color(1, .85f, .4f, 1), Target = new Color(.35f, .9f, 1, 1), FreeSlot = new Color(.35f, .9f, 1, .42f),
        CanAttack = new Color(1, .7f, .2f, .75f), AttackTarget = new Color(1, .25f, .15f, 1), PossibleTarget = new Color(1, .3f, .2f, .5f);

    // Null while the main menu is open.
    public MatchState Match { get; private set; }
    DeckData playerDeck, opponentDeck;
    MainMenu menu;
    TurnClock clock;
    float timeLeft;
    // The room for a match with a friend, and that match. It is null when playing against the computer.
    readonly FriendRoom room = new FriendRoom();
    OnlineMatch online;
    Button leave;
    // Until when a second click on that button really leaves an online match.
    float leaveUntil;

    readonly Dictionary<Card, CardMotion> views = new Dictionary<Card, CardMotion>();
    // Guarding: a champion that has stepped in front of another one to take a hit.
    CardMotion selected, hovered, striking, guarding;
    // A support card lying on the table while the player chooses its champion. It is only played once that is done.
    CardMotion placed;
    // A support or field card that is taking effect right now, shown large so both players see it.
    CardMotion shown;
    int placedSlot, pointedSlot = -1;
    bool Placing => placed && placed == selected;
    Card inspected;
    CardMotion holding;
    float held;
    // Resolving: a card or field effect is happening. HoldPlaces: champions stay where they are until the defeated have left.
    bool dealing, opponentAims, resolving, holdPlaces;
    FieldView playerArena, opponentArena;
    CardChoice choice;
    DiscardPrompt discardPrompt;
    PileView pile;
    // What the arrow points at: an enemy champion, the opponent's life, or nothing.
    object aimedAt;
    Color[] slotColors, supportColors;
    Color fieldColor;

    // Nothing is happening on the table, and it is the player's turn.
    bool PlayerIsAsked => Match != null && !dealing && !striking && !resolving && Match.Winner == null && Match.Active == Match.Human;
    bool PlayerCanAct => PlayerIsAsked && Match.TooMany == 0;
    // Before anything else can be done, the player has to discard down to the hand limit.
    bool MustDrop => PlayerIsAsked && Match.TooMany > 0;
    bool InBattle => Match.Phase == Phase.Battle;

    IEnumerator Start() {
        yield return Phone.WaitForScreen(cardLayer);
        DressScreen();
        if (!holdRing) holdRing = HoldRing.Create(cardLayer.parent);
        playerArena = FieldView.Create(background.tableRing, true);
        opponentArena = FieldView.Create(background.tableRing, false);
        choice = CardChoice.Create(cardLayer.parent, turnTitle.font);
        pile = PileView.Create(cardLayer.parent, turnTitle.font);
        discardPrompt = DiscardPrompt.Create(cardLayer.parent, () => { if (MustDrop && selected) Drop(selected.Card); });
        // Below the panels that cover the table.
        discardPrompt.transform.SetSiblingIndex(cardLayer.GetSiblingIndex() + 1);
        endTurn.onClick.AddListener(EndPlayerTurn);
        battle.onClick.AddListener(BeginPlayerBattle);
        restart.onClick.AddListener(NewGame);
        playAgain.onClick.AddListener(PlayAgain);
        boardZone.onClick.AddListener(() => PlaySelected(card => TryDeploy(card, PointerOnScreen)));
        discardZone.onClick.AddListener(() => ClickDiscard(Match.Human));
        opponent.life.button.onClick.AddListener(AttackOpponentWithSelected);
        details.close.onClick.AddListener(() => Inspect(null));
        background.Clicked += () => Select(null);
        slotColors = player.slots.Select(s => s.GetComponent<Image>().color).ToArray();
        supportColors = player.supportSlots.Select(s => s.GetComponent<Image>().color).ToArray();
        menu = MainMenu.Create(cardLayer.parent, championPrefab, CreatePicture, StartMatch, StartTutorial, room);
        clock = TurnClock.Create((RectTransform)battle.transform, (RectTransform)endTurn.transform);
        if (Phone.On) ArrangeForPhone();
        room.Started += StartOnlineMatch;
        room.FriendGone += OnFriendGone;
        OpenMenu();
    }

    void OnDestroy() => room.Close();

    void OpenMenu() {
        ClearTable();
        online = null;
        lesson = false;
        Screen.sleepTimeout = SleepTimeout.SystemSetting;
        menu.Open();
        SoundPlayer.PlayMenuMusic();
    }

    // Plays the chosen deck against another one.
    void StartMatch() {
        playerDeck = DeckList.Get.Chosen;
        opponentDeck = DeckList.Get.OpponentOf(playerDeck);
        menu.Close();
        online = null;
        NewGame();
    }

    void StartOnlineMatch(OnlineMatch match) {
        online = match;
        playerDeck = match.Mine;
        opponentDeck = match.Theirs;
        menu.Close();
        NewGame();
    }

    void PlayAgain() {
        if (lesson) OpenMenu();
        else if (online == null) NewGame();
        else room.AskAgain();
    }

    // Leaving a friend in the middle of a match takes two clicks.
    void Leave() {
        if (online != null && Match != null && Match.Winner == null && room.State == RoomState.Playing && Time.unscaledTime > leaveUntil) {
            leaveUntil = Time.unscaledTime + 3;
            return;
        }
        OpenMenu();
    }

    // The other player has left, or the connection broke. A match that isn't over ends here.
    void OnFriendGone(bool left) {
        if (Match == null || Match.Winner != null) return;
        StopMatch(left ? "Victory" : "Connection lost", left ? "Your friend has left the match." : "The connection to your friend broke.", left);
    }

    void StopMatch(string title, string reason, bool won) {
        StopAllCoroutines();
        Select(null);
        choice.Close();
        arrow.Hide();
        resolving = true;
        turnTitle.text = title;
        Say(reason);
        ShowEnd(title, reason, won);
        Run(OpenEndScreen());
    }

    // Gives the panels, buttons and card piles of the scene the look of the cards.
    void DressScreen() {
        var look = ScreenLook.Get;
        look.Letter(cardLayer.parent);
        foreach (var button in new[] { battle, endTurn, restart, playAgain }) {
            look.Dress(button);
            button.gameObject.AddComponent<ButtonSound>();
        }
        look.AddCrest((RectTransform)turnTitle.transform.parent);
        foreach (var side in new[] { player, opponent }) {
            look.AddRunes(side.deck);
            look.AddFrame((RectTransform)side.life.bar.transform.parent, 3);
        }
        details.Dress(look);
        // The ways back to the main menu are copies of the buttons beside them.
        leave = AddMenuButton(restart, "Menu", new Vector2(-((RectTransform)restart.transform).rect.width - 14, 0));
        AddMenuButton(playAgain, "Main menu", new Vector2(0, -((RectTransform)playAgain.transform).rect.height - 14));
    }

    Button AddMenuButton(Button beside, string words, Vector2 offset) {
        var button = Instantiate(beside, beside.transform.parent);
        button.name = words;
        // Behind everything that covers the button beside it.
        button.transform.SetSiblingIndex(beside.transform.GetSiblingIndex() + 1);
        ((RectTransform)button.transform).anchoredPosition += offset;
        button.GetComponentInChildren<Text>().text = words;
        button.onClick.AddListener(Leave);
        return button;
    }

    // Ends whatever is happening and takes every card off the table.
    void ClearTable() {
        StopAllCoroutines();
        foreach (Transform card in cardLayer) Destroy(card.gameObject);
        views.Clear();
        effects.Clear();
        endScreen.SetActive(false);
        selected = hovered = striking = guarding = null;
        inspected = null;
        holding = null;
        opponentAims = resolving = holdPlaces = false;
        placed = shown = null;
        playerArena.Clear();
        opponentArena.Clear();
        choice.Close();
        discardPrompt.Hide();
        pile.Close();
        details.Hide();
        arrow.Hide();
        holdRing.Progress = 0;
        clock.Hide();
        leaveUntil = 0;
        EndLessons();
        Match = null;
    }

    void NewGame() {
        ClearTable();
        // With the same seed and the same order of the players, both computers of an online match play the same match.
        Match = lesson ? NewLesson() : new MatchState(playerDeck.cards, opponentDeck.cards, online != null ? new System.Random(online.Seed) : new System.Random(), online != null && !online.Hosting);
        SoundPlayer.PlayMatchMusic();
        // The other player can take a while.
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
        paid = false;
        restart.gameObject.SetActive(online == null && !lesson);
        player.life.ResetTo(Match.Human.Life);
        opponent.life.ResetTo(Match.Opponent.Life);
        Run(Deal(), () => {
            dealing = false;
            if (Match.First == Match.Human) BeginPlayerTurn(); else BeginOpponentTurn();
        });
        if (lesson) StartCoroutine(Teach());
    }

    // ---------- Turns ----------

    IEnumerator Deal() {
        dealing = true;
        bool humanFirst = Match.First == Match.Human;
        turnTitle.text = "Coin flip";
        Say("The coin decides who goes first.");
        yield return new WaitForSeconds(.3f);
        yield return effects.CoinFlip(humanFirst);
        turnTitle.text = humanFirst ? "You go first" : "Opponent goes first";
        Say((humanFirst ? "The opponent gets " : "You get ") + "an extra card.");

        SoundPlayer.Play(Sound.CardShuffle);
        for (int i = 0; i < Mathf.Max(Match.Human.Hand.Count, Match.Opponent.Hand.Count); i++) {
            foreach (var side in new[] { Match.Human, Match.Opponent }) {
                if (i < side.Hand.Count) ShowDrawn(side.Hand[i]);
                Refresh();
                yield return new WaitForSeconds(dealDelay);
            }
        }
        yield return new WaitForSeconds(.8f);
        dealing = false;
        if (humanFirst) BeginPlayerTurn();
        else BeginOpponentTurn();
    }

    void BeginPlayerTurn() {
        timeLeft = turnSeconds;
        Run(PlayerTurn());
    }

    void EndPlayerTurn() {
        if (!PlayerCanAct || !MayDo(MoveKind.EndTurn, null)) return;
        Tell(new Move(MoveKind.EndTurn));
        BeginOpponentTurn();
    }

    // Runs while a player can think. The computer and a friend end their turns themselves.
    void UpdateClock() {
        bool stopped = online != null && room.State != RoomState.Playing;
        if (lesson || stopped || Match.Winner != null || Match.Active == null || dealing) { clock.Hide(); return; }
        bool mine = Match.Active == Match.Human, paused = resolving || striking || opponentAims;
        int second = Mathf.CeilToInt(timeLeft);
        if (!paused) timeLeft = Mathf.Max(0, timeLeft - Time.deltaTime);
        // The last seconds can be heard.
        if (mine && second <= TurnClock.Hurry && Mathf.CeilToInt(timeLeft) < second) SoundPlayer.Play(timeLeft > 0 ? Sound.Tick : Sound.TimeUp);
        clock.Show(timeLeft, turnSeconds, mine, paused);
        if (timeLeft > 0 || !mine || !PlayerIsAsked) return;
        choice.Close();
        // Whoever didn't choose in time loses the cards that matter least.
        while (Match.TooMany > 0 && Drop(OpponentBrain.ChooseDrop(Match))) { }
        effects.Banner("Time's up", new Color(1, .45f, .3f));
        EndPlayerTurn();
    }

    // If something goes wrong in the opponent's turn it ends there, so the match goes on.
    void BeginOpponentTurn() {
        timeLeft = turnSeconds;
        Run(OpponentTurn(), () => {
            if (Match.Winner != null || Match.Active != Match.Opponent) return;
            if (online != null) ContinueFriendTurn(); else BeginPlayerTurn();
        });
    }

    // After an error in showing a friend's move, the rest of their turn still counts.
    void ContinueFriendTurn() => Run(FriendMoves(), () => { if (Match.Winner == null && Match.Active == Match.Opponent) ContinueFriendTurn(); });

    // Like StartCoroutine, but an error doesn't leave the game waiting forever: it is logged, everything on the table
    // is put in order again, and then onError continues.
    Coroutine Run(IEnumerator routine, System.Action onError = null) => StartCoroutine(Guarded(routine, onError));

    IEnumerator Guarded(IEnumerator routine, System.Action onError) {
        var running = new Stack<IEnumerator>();
        running.Push(routine);
        while (running.Count > 0) {
            object wait = null;
            bool failed = false;
            try {
                if (!running.Peek().MoveNext()) { running.Pop(); continue; }
                wait = running.Peek().Current;
            } catch (System.Exception error) {
                Debug.LogException(error, this);
                failed = true;
            }
            if (failed) {
                Recover();
                onError?.Invoke();
                yield break;
            }
            if (wait is IEnumerator inner) running.Push(inner);
            else yield return wait;
        }
    }

    void Recover() {
        resolving = holdPlaces = opponentAims = false;
        selected = hovered = striking = guarding = placed = shown = null;
        arrow.Hide();
        try {
            foreach (var view in views.Values) {
                view.Held = view.Fallen = false;
                view.gameObject.SetActive(true);
            }
            foreach (var side in new[] { Match.Human, Match.Opponent })
                foreach (var card in side.Hand.Concat(side.Discard).Concat(side.Support).Concat(side.Field.Select(c => c.Card)))
                    if (!views.ContainsKey(card)) CreateView(card);
            ShowChampions();
            Refresh();
            CheckForEnd();
        } catch (System.Exception error) { Debug.LogException(error, this); }
    }

    IEnumerator PlayerTurn() {
        resolving = true;
        bool alone = Match.Human.HasNoChampion;
        var drawn = Match.BeginNextTurn();
        SoundPlayer.Play(Sound.YourTurn);
        if (drawn != null) ShowDrawn(drawn);
        turnTitle.text = "Your turn";
        Say(drawn != null ? (alone && drawn.Data is ChampionData { isTroop: false } ? "You had no champion, so you drew " : "You drew ") + drawn.Data.CardName + "."
            : "Your deck is empty. You lose " + Match.EmptyDeckDamage + " life.");
        ShowEmptyDeckDamage(player);
        ShowChampions();
        if (!CheckForEnd()) {
            yield return TriggerFields();
            CheckForEnd();
        }
        resolving = false;
        Refresh();
    }

    IEnumerator OpponentTurn() {
        Select(null);
        var drawn = Match.BeginNextTurn();
        if (drawn != null) ShowDrawn(drawn);
        turnTitle.text = "Opponent's turn";
        Say(drawn != null ? "The opponent draws a card."
            : "The opponent's deck is empty. They lose " + Match.EmptyDeckDamage + " life.");
        ShowEmptyDeckDamage(opponent);
        ShowChampions();
        if (CheckForEnd()) yield break;
        // The other player's computer is a little ahead already.
        yield return new WaitForSeconds(online != null ? .3f : opponentDelay * GameOptions.OpponentPace);
        yield return TriggerFields();
        if (CheckForEnd()) yield break;
        if (online != null) {
            yield return FriendMoves();
            yield break;
        }
        while (PlayOpponentCard()) {
            while (resolving) yield return null;
            if (Match.Winner != null) yield break;
            yield return new WaitForSeconds(opponentDelay * GameOptions.OpponentPace);
        }

        Match.BeginBattle();
        for (bool first = true; OpponentBrain.ChooseAttack(Match, out var attacker, out var target); first = false) {
            if (first) {
                AnnounceBattle("Opponent's battle");
                yield return new WaitForSeconds(1);
            }
            yield return ShowOpponentAim(attacker, target);
            yield return Strike(attacker, target);
            if (Match.Winner != null) yield break;
            // Fights can bring cards.
            while (Match.TooMany > 0 && Drop(OpponentBrain.ChooseDrop(Match))) yield return new WaitForSeconds(.4f);
            yield return new WaitForSeconds(opponentDelay * GameOptions.OpponentPace * .6f);
        }
        BeginPlayerTurn();
    }

    // ---------- Playing with a friend ----------

    Text awayText;

    // A match waits for a friend who has to answer a call, or whose connection broke.
    void ShowWhoIsAway() {
        bool show = online != null && Match != null && Match.Winner == null && room.Away;
        if (!awayText) {
            if (!show) return;
            var look = ScreenLook.Get;
            var strip = ScreenLook.Add((RectTransform)cardLayer.parent, "Away", null, Vector2.zero, new Vector2(620, 62));
            strip.color = new Color(.03f, .035f, .07f, .95f);
            look.AddFrame(strip.rectTransform, 3);
            awayText = look.Write(strip.transform, "", 24, Vector2.zero, new Vector2(600, 40), TextAnchor.MiddleCenter, ScreenLook.Cream);
            strip.transform.SetSiblingIndex(details.transform.GetSiblingIndex());
        }
        var panel = awayText.transform.parent.gameObject;
        if (panel.activeSelf != show) panel.SetActive(show);
        if (show) awayText.text = room.Returning ? "Connecting again..." : "Your friend is away. The match waits " + room.SecondsLeft + " more seconds.";
    }

    // Tells the other player's computer what this player is about to do. Call it before the rules are applied.
    void Tell(Move move) {
        if (online == null) return;
        move.Checksum = Match.Checksum();
        room.Tell(move);
    }

    static int PlaceInHand(Card card) => card.Owner.Hand.IndexOf(card);

    // Does what the other player does until their turn is over.
    IEnumerator FriendMoves() {
        while (Match.Winner == null) {
            Move move;
            while (resolving || !room.TryGetMove(out move)) yield return null;
            if (move.Checksum != Match.Checksum()) { LoseTrack(); yield break; }
            if (move.Kind == MoveKind.EndTurn) { BeginPlayerTurn(); yield break; }
            if (move.Kind == MoveKind.Battle) {
                if (!Match.BeginBattle()) { LoseTrack(); yield break; }
                AnnounceBattle("Opponent's battle");
                yield return new WaitForSeconds(.6f);
                continue;
            }
            var enemies = move.TargetIsEnemy ? Match.Human.Field : Match.Opponent.Field;
            var target = enemies.Find(c => c.Card.Slot == move.Target);
            if (move.Kind == MoveKind.Attack) {
                var attacker = Match.Opponent.Field.Find(c => c.Card.Slot == move.Slot);
                if (attacker == null || !(target != null ? Match.CanAttack(attacker, target) : Match.CanAttackPlayer(attacker))) { LoseTrack(); yield break; }
                yield return ShowOpponentAim(attacker, target);
                yield return Strike(attacker, target);
                continue;
            }
            var card = Match.Opponent.Hand.ElementAtOrDefault(move.Hand);
            if (card == null || !PlayFriendCard(move, card, target)) { LoseTrack(); yield break; }
            // Lets the card arrive before the next one moves.
            yield return new WaitForSeconds(.45f);
        }
    }

    bool PlayFriendCard(Move move, Card card, ChampionInPlay target) {
        if (move.Kind == MoveKind.Deploy) return Deploy(card, move.Slot);
        if (move.Kind == MoveKind.Equip) return target != null && Equip(card, target);
        if (move.Kind == MoveKind.Discard) return Discard(card);
        if (move.Kind == MoveKind.Drop) return Drop(card);
        if (!(card.Data is SupportData) || !Match.CanPlaySupport(card, target)) return false;
        var choices = Match.ChoicesFor(card, target);
        if (choices.Count > 0 && (move.Choice < 0 || move.Choice >= choices.Count)) return false;
        Run(UseSupport(card, target, choices.Count > 0 ? choices[move.Choice] : null, move.Slot));
        return true;
    }

    // The two computers don't agree about the match any more, so it can't go on.
    void LoseTrack() {
        Debug.LogError("Online play: the two games are no longer the same.");
        room.Close();
        StopMatch("Match stopped", "The two games no longer agree with each other.", false);
    }

    FieldView ArenaOf(PlayerState owner) => owner == Match.Human ? playerArena : opponentArena;

    // Lets every field card do its work at the start of a turn, one after the other.
    IEnumerator TriggerFields() {
        foreach (var field in Match.FieldsInPlay) {
            if (Match.Winner != null) yield break;
            Match.TriggerField(field);
            if (Match.Effects.Count == 0 && Match.AbilityUses.Count == 0) continue;
            var results = Match.Effects.ToList();
            var abilities = Match.AbilityUses.ToList();
            HoldFallen(results, abilities);
            // Cards that were drawn are shown together with the field card that drew them.
            if (results.Count == 0) {
                yield return ShowAbilities(abilities);
                holdPlaces = false;
                Refresh();
                continue;
            }

            var view = views[field.Card];
            var light = field.Data.LightOf(field);
            shown = view;
            Refresh();
            effects.Banner(field.Data.displayName, light);
            ArenaOf(field.Owner).Pulse();
            Say(field.Data.displayName + (field.Owner == Match.Human ? " (yours)" : " (opponent's)") + " takes effect.");
            yield return new WaitForSeconds(.75f);
            yield return ShowEffects(results, view.Rect.anchoredPosition, light, field.Data.Look);
            shown = null;
            yield return ShowAbilities(abilities);
            holdPlaces = false;
            Refresh();
            yield return new WaitForSeconds(.6f);
        }
        if (Match.Winner != null) yield break;
        yield return TriggerPoison();
        Match.TriggerTurnAbilities();
        var uses = Match.AbilityUses.ToList();
        HoldFallen(uses);
        yield return ShowAbilities(uses);
        holdPlaces = false;
        Refresh();
    }

    // Poisoned champions of both players lose health, all at the same time.
    IEnumerator TriggerPoison() {
        Match.TriggerPoison();
        if (Match.Effects.Count == 0) yield break;
        var results = Match.Effects.ToList();
        var abilities = Match.AbilityUses.ToList();
        HoldFallen(results, abilities);
        effects.Banner("Poison", Venom);
        Say("Poison takes its toll.");
        yield return ShowEffects(results, null, Venom);
        yield return ShowAbilities(abilities);
        holdPlaces = false;
        Refresh();
        yield return new WaitForSeconds(.4f);
    }

    static readonly Color Venom = new Color(.66f, .42f, .86f);

    // Everyone keeps their place until all effects have been shown. Set holdPlaces back to false after that.
    void HoldFallen(List<EffectResult> results, List<AbilityUse> abilities) {
        HoldFallen(abilities);
        foreach (var result in results) if (result.Defeated) HoldDefeated(result.Champion);
    }

    void HoldFallen(List<AbilityUse> abilities) {
        holdPlaces = true;
        foreach (var result in abilities.SelectMany(a => a.Results)) if (result.Defeated) HoldDefeated(result.Champion);
    }

    // Where a champion is, or was until it crumbled.
    Vector2 PlaceOf(ChampionInPlay champion) =>
        MatchState.IsInPlay(champion) || views[champion.Card].Fallen ? views[champion.Card].Rect.anchoredPosition : PositionOf(SlotOf(champion));

    // Names each ability in the middle of the table and shows what it did.
    IEnumerator ShowAbilities(List<AbilityUse> abilities) {
        foreach (var use in abilities) {
            // A field card can answer as well.
            bool field = use.Field != null;
            var position = field ? views[use.Field.Card].Rect.anchoredPosition : PlaceOf(use.Source);
            var color = field ? use.Field.Data.LightOf(use.Field) : use.Source.Data.auraColor;
            string ability = field ? use.Field.Data.displayName : use.Source.Ability.displayName;
            string whose = (field ? use.Field.Owner : use.Source.Card.Owner) == Match.Human ? " (yours)" : " (opponent's)";
            effects.Banner(ability, color);
            effects.Glimmer(position, color);
            if (field) ArenaOf(use.Field.Owner).Pulse();
            Say(field ? ability + whose + " takes effect." : use.Source.Form.displayName + whose + ": " + ability + ".");
            yield return new WaitForSeconds(.45f);
            if (use.Drawn.Count > 0) {
                foreach (var card in use.Drawn) CreateView(card);
                effects.Signs(position, Good, new Sign("+" + use.Drawn.Count, Icon.Draw));
                Refresh();
            }
            if (use.Results.Count > 0) yield return ShowEffects(use.Results, position, color, field ? use.Field.Data.Look : use.Source.Ability.Look);
            foreach (var card in use.Returned) {
                // It is put together again beside the champion that saved it, and goes to the hand from there.
                var back = views[card];
                back.gameObject.SetActive(true);
                back.Fallen = false;
                back.Place(position, .3f, true, FacingOf(card.Owner));
                back.SetFaceUp(card.Owner == Match.Human);
                effects.Signs(position, Good, new Sign("", Icon.ReturnItem));
                Refresh();
            }
            if (use.LifeLost > 0) {
                var side = SideOf(use.LifeLostBy);
                effects.Beam(position, PositionOf(side.life.Rect), color);
                yield return new WaitForSeconds(BattleEffects.BeamTime);
                ShowLifeLost(side, use.LifeLost);
            }
            yield return new WaitForSeconds(.5f);
        }
        ShowChampions();
        Refresh();
    }

    // After a champion was played or has evolved.
    IEnumerator AnswerWithAbilities(List<AbilityUse> abilities, float delay) {
        resolving = true;
        yield return new WaitForSeconds(delay);
        yield return ShowAbilities(abilities);
        holdPlaces = resolving = false;
        Refresh();
        CheckForEnd();
    }

    // Beams from the source, if there is one, to every champion that changed, then the numbers, then the defeated leave.
    IEnumerator ShowEffects(List<EffectResult> results, Vector2? origin, Color color, EffectLook look = EffectLook.Beam) {
        // An answer to something else may already have shown the end of a champion.
        results = results.FindAll(r => MatchState.IsInPlay(r.Champion) || views[r.Champion.Card].Fallen);
        var source = origin ?? Vector2.zero;
        if (look == EffectLook.Blast) {
            effects.Blast(source, color);
            background.Shake(1);
        }
        foreach (var result in results) {
            var end = views[result.Champion.Card].Rect.anchoredPosition;
            if (look == EffectLook.FromAbove) {
                effects.Beam(end + Vector2.up * 1000, end, color);
                background.Shake(.8f);
                continue;
            }
            if (origin == null || look == EffectLook.Blast || (end - source).sqrMagnitude <= 100) continue;
            if (look == EffectLook.Lightning) effects.Bolt(source, end, color);
            else effects.Beam(source, end, color);
        }
        yield return new WaitForSeconds(BattleEffects.BeamTime);
        var shown = new Dictionary<ChampionInPlay, int>();
        foreach (var result in results) {
            var view = views[result.Champion.Card];
            // Whoever is hit several times gets the numbers next to each other.
            shown.TryGetValue(result.Champion, out int before);
            shown[result.Champion] = before + 1;
            var position = view.Rect.anchoredPosition + new Vector2(38, -52) * before;
            view.GetComponent<CardView>().Show(result.Champion);
            if (result.Kind is EffectKind.Damage or EffectKind.Poison && !result.Blocked) effects.Burst(position, color, 14, 220);
            else effects.Glimmer(position, color);
            if (result.Kind == EffectKind.Damage && result.Amount > 0) SoundPlayer.Play(Sound.Hit, .8f);
            if (result.Blocked) effects.Signs(position, Color.white, new Sign("", Icon.Ward));
            else if (result.Kind == EffectKind.Damage && result.Amount == 0) effects.Signs(position, Color.white, new Sign("0", Icon.Defense));
            else if (result.Kind == EffectKind.Damage) {
                effects.Number(position, result.Amount);
                view.Shake();
            } else if (result.Kind == EffectKind.Save) effects.Signs(position, Good, new Sign("", Icon.Health));
            else if (result.Kind == EffectKind.Reboot) effects.Signs(position, Good, new Sign("+" + result.Amount, Icon.Reboot));
            else if (result.Kind == EffectKind.ExtraAttack) effects.Signs(position, Good, new Sign("", Icon.ExtraAttack));
            else if (result.Kind == EffectKind.Freeze) effects.Signs(position, Cold, new Sign("", Icon.Frozen));
            else if (result.Kind == EffectKind.Chill) effects.Signs(position, Cold, new Sign("-" + result.Amount, Icon.Chill));
            else if (result.Kind == EffectKind.Dread) effects.Signs(position, color, new Sign("-" + result.Amount, Icon.Dread));
            else if (result.Kind == EffectKind.Illusion) effects.Signs(position, color, new Sign(result.Amount.ToString(), Icon.Illusion));
            else if (result.Kind == EffectKind.Poison) effects.Signs(position, Venom, new Sign("-" + result.Amount, Icon.Poison));
            else effects.Signs(position, Good, new Sign("+" + result.Amount,
                result.Kind switch {
                    EffectKind.Heal => Icon.Health,
                    EffectKind.Defense => Icon.Defense,
                    EffectKind.Both => Icon.Both,
                    EffectKind.Shield => Icon.Barrier,
                    EffectKind.Charge => Icon.Charge,
                    EffectKind.Edge => Icon.Edge,
                    _ => Icon.Attack
                }));
        }
        if (results.Exists(r => r.Kind == EffectKind.Damage && !r.Blocked)) background.Shake(.4f);
        if (results.Exists(r => r.Defeated)) {
            yield return new WaitForSeconds(.45f);
            yield return Defeat(results.Where(r => r.Defeated).Select(r => r.Champion));
        }
    }

    static readonly Color Cold = new Color(.68f, .85f, .95f);
    static readonly Color Good = new Color(.72f, .9f, .6f);
    // From this much damage on, an attack sounds heavy.
    const int HeavyHit = 10;

    // Brings the numbers and status on every champion in play up to date.
    void ShowChampions() {
        foreach (var champion in Match.Human.Field.Concat(Match.Opponent.Field)) {
            var view = views[champion.Card];
            view.GetComponent<CardView>().Show(champion);
            view.Aura = champion.IsFinalForm ? champion.Data.auraColor : Color.clear;
        }
    }

    void ShowEmptyDeckDamage(Side side) {
        if (Match.EmptyDeckDamage > 0) ShowLifeLost(side, Match.EmptyDeckDamage);
    }

    // Opens the end screen when somebody has run out of life.
    bool CheckForEnd() {
        if (Match.Winner == null) return false;
        bool won = Match.Winner == Match.Human;
        turnTitle.text = won ? "Victory" : "Defeat";
        ShowEnd(won ? "Victory" : "Defeat", won ? "Your legends stand triumphant." : "Your legends have fallen.", won);
        Run(OpenEndScreen());
        Refresh();
        return true;
    }

    string endReason;
    RectTransform reward;
    Text rewardAmount, rewardReason;
    bool paid;

    // Every match that was really played is worth crystals.
    void Pay(bool won) {
        if (paid) return;
        paid = true;
        if (!reward) {
            var look = ScreenLook.Get;
            reward = new GameObject("Reward", typeof(RectTransform)).GetComponent<RectTransform>();
            reward.SetParent(endMessage.transform.parent, false);
            reward.anchoredPosition = new Vector2(0, Phone.On ? -190 : -236);
            // Cards in the hand reach up to here on a phone.
            if (Phone.On) for (int i = 0; i < 3; i++) ScreenLook.Add(reward, "Shade", look.glow, new Vector2(0, -26), new Vector2(720, 190)).color = new Color(.01f, .01f, .03f, .9f);
            rewardAmount = look.Write(reward, "", 38, new Vector2(24, 0), new Vector2(400, 50), TextAnchor.MiddleCenter, new Color(.62f, .9f, 1));
            ScreenLook.Add(reward, "Crystal", look.crystal, new Vector2(-58, 0), Vector2.one * 58);
            rewardReason = look.Write(reward, "", 17, new Vector2(0, -38), new Vector2(700, 30), TextAnchor.MiddleCenter, new Color(.8f, .8f, .86f));
        }
        bool firstToday = false;
        int crystals = lesson ? Collection.Mine.Learn(true) : Collection.Mine.Reward(online != null, won, Match.Round, out firstToday);
        reward.gameObject.SetActive(crystals > 0);
        rewardAmount.text = "+" + crystals.ToString("N0");
        rewardReason.text = lesson ? "For playing the tutorial" : firstToday ? Collection.FirstWinCrystals + " of them are for your first victory today." : "Crystals for the summoning gate";
    }

    void ShowEnd(string title, string reason, bool won) {
        Pay(won);
        if (lesson) reason = won ? "That was your first victory. You are ready for a real match." : "It happens to everybody. You know how to play now.";
        EndLessons();
        // As long as the music of the end lasts.
        SoundPlayer.Hush(won ? 9 : 7.5f);
        SoundPlayer.Play(won ? Sound.Victory : Sound.Defeat, 1, .5f);
        endTitle.text = title;
        endTitle.color = won ? new Color(1, .82f, .4f) : new Color(.95f, .35f, .3f);
        endMessage.text = endReason = reason;
    }

    // Another match with a friend needs both players.
    void UpdateEndScreen() {
        bool here = online == null || room.State == RoomState.Playing;
        playAgain.interactable = here && !room.IWantMore;
        playAgain.GetComponentInChildren<Text>().text = room.IWantMore ? "Waiting..." : lesson ? "Continue" : "Play again";
        endMessage.text = room.FriendWantsMore ? "Your friend wants to play again."
            : room.Away ? room.Returning ? "Connecting again..." : "Your friend is away for a moment."
            : !here && Match != null && Match.Winner != null ? "Your friend has left." : endReason;
    }

    IEnumerator OpenEndScreen() {
        yield return new WaitForSeconds(1.2f);
        pile.Close();
        endScreen.SetActive(true);
    }

    // ---------- Battle ----------

    void BeginPlayerBattle() {
        if (!PlayerCanAct || !Match.CanBeginBattle || !MayDo(MoveKind.Battle, null)) return;
        Tell(new Move(MoveKind.Battle));
        Match.BeginBattle();
        selected = null;
        AnnounceBattle("Your battle");
        Say(BattleHint);
    }

    void AnnounceBattle(string title) {
        turnTitle.text = title;
        SoundPlayer.Play(Sound.Battle);
        effects.Banner("Battle", new Color(1, .55f, .25f));
        background.Shake(.4f);
    }

    void ClickInBattle(CardMotion view) {
        var mine = Match.Human.Field.Find(c => c.Card == view.Card);
        var enemy = Match.Opponent.Field.Find(c => c.Card == view.Card);
        if (mine != null) {
            if (Match.CanAttackWith(mine)) Select(selected == view ? null : view);
            else Refuse(mine.Form.displayName + (mine.Frozen ? " is frozen and can't attack this turn." : " can't attack again until your next turn."));
        } else if (enemy != null) {
            if (selected) TryAttack(AttackerOf(selected), enemy);
            else Refuse("Choose one of your champions first.");
        } else if (Match.Human.Hand.Contains(view.Card)) Refuse("Cards can't be played during battle.");
    }

    static string BattleHint => Phone.On ? "Drag from a glowing champion to its target, or tap one after the other." : "Click or drag a glowing champion to aim its attack.";

    // Points the arrow from the chosen champion to the pointer, and previews the result on a valid target.
    void UpdateAim(Vector2 screenPoint) {
        if (opponentAims) return;
        if (Placing) { AimSupport(screenPoint); return; }
        var attacker = selected && InBattle && PlayerCanAct ? AttackerOf(selected) : null;
        var enemy = attacker != null && hovered ? Match.Opponent.Field.Find(c => c.Card == hovered.Card) : null;
        bool overLife = attacker != null && enemy == null && Phone.Points && IsOver(opponent.life.Rect, screenPoint);
        SetAimedAt(attacker, enemy != null ? enemy : overLife ? opponent.life : (object)null);
        if (attacker == null || !Phone.Points) { arrow.Hide(); return; }

        var end = enemy != null ? PositionOf(SlotOf(enemy))
            : overLife ? PositionOf(opponent.life.Rect) : PointerPosition(screenPoint);
        arrow.Show(selected.Rect.anchoredPosition, end, enemy != null || overLife && Match.CanAttackPlayer(attacker) ? TargetArrow.Aim.CanHit
            : overLife ? TargetArrow.Aim.Blocked : TargetArrow.Aim.Searching);
    }

    void AimSupport(Vector2 screenPoint) {
        if (!Phone.Points) {
            aimedAt = null;
            arrow.Hide();
            return;
        }
        var champion = ChampionAt(screenPoint);
        if (champion != null && !Match.CanPlaySupport(selected.Card, champion)) champion = null;
        bool enemy = champion != null && champion.Card.Owner == Match.Opponent;
        if (champion != aimedAt) {
            aimedAt = champion;
            arrow.LabelOffset = LabelOffset;
            arrow.SetSigns(champion != null ? ((SupportData)selected.Card.Data).Signs(champion) : Sign.None, Sign.None);
        }
        arrow.Show(selected.Rect.anchoredPosition, champion != null ? PositionOf(SlotOf(champion)) : PointerPosition(screenPoint),
            champion == null ? TargetArrow.Aim.Searching : enemy ? TargetArrow.Aim.CanHit : TargetArrow.Aim.CanHelp);
    }

    // On a phone the finger would cover it.
    static Vector2 LabelOffset => new Vector2(0, Phone.On ? 112 : 48);

    RectTransform SlotOf(ChampionInPlay champion) => SideOf(champion.Card.Owner).slots[champion.Card.Slot];

    // The champion of either player whose slot is under the pointer.
    ChampionInPlay ChampionAt(Vector2 screenPoint) =>
        Match.Human.Field.Concat(Match.Opponent.Field).FirstOrDefault(c => IsOver(SlotOf(c), screenPoint));

    void SetAimedAt(ChampionInPlay attacker, object target) {
        if (target == aimedAt) return;
        aimedAt = target;
        // The life panel is at the edge of the screen, so its label goes beside it.
        arrow.LabelOffset = target is LifeView ? new Vector2(205 * sideSize, 0) : LabelOffset;
        opponent.life.SetAimed(target is LifeView && Match.CanAttackPlayer(attacker));
        if (target is ChampionInPlay enemy) {
            var defender = Match.DefenderOf(attacker, enemy, out int damage);
            var hit = MatchState.IllusionFor(enemy) != null ? new[] { new Sign("", Icon.Illusion) } : defender != enemy ? new[] { new Sign("", Icon.Guard) } : Sign.ForDamage(enemy, damage);
            // Damage that goes on to the player.
            int burned = MatchState.BurnsThrough(attacker, defender, damage);
            if (burned > 0) hit = hit.Append(new Sign("-" + burned, Icon.Health)).ToArray();
            opponent.life.SetAimed(burned > 0);
            if (MatchState.Finishes(attacker, defender, damage)) hit = hit.Append(new Sign("", Icon.Defeated)).ToArray();
            arrow.SetSigns(hit, Sign.ForDamage(attacker, Match.DamageBack(attacker, defender) + MatchState.Reflected(defender)));
        }
        else if (target == null) arrow.SetSigns(Sign.None, Sign.None);
        else if (!Match.CanAttackPlayer(attacker)) arrow.SetSigns(new[] { new Sign("", Icon.Protected) }, Sign.None);
        else {
            int damage = MatchState.DamageOf(attacker);
            arrow.SetSigns(new[] { new Sign("-" + damage, damage >= Match.Opponent.Life ? Icon.Victory : Icon.None) }, Sign.ForDamage(attacker, MatchState.RecoilOf(attacker)));
        }
    }

    // Shows what the opponent is about to attack.
    IEnumerator ShowOpponentAim(ChampionInPlay attacker, ChampionInPlay target) {
        opponentAims = true;
        var start = views[attacker.Card].Rect.anchoredPosition;
        var end = target != null ? views[target.Card].Rect.anchoredPosition : PositionOf(player.life.Rect);
        arrow.Show(start, end, TargetArrow.Aim.CanHit);
        yield return new WaitForSeconds(.55f);
        arrow.Hide();
        opponentAims = false;
    }

    void AttackOpponentWithSelected() {
        if (PlayerCanAct && InBattle && selected) TryAttack(AttackerOf(selected), null);
    }

    ChampionInPlay AttackerOf(CardMotion view) => Match.Human.Field.Find(c => c.Card == view.Card);

    // A null target means the opponent.
    void TryAttack(ChampionInPlay attacker, ChampionInPlay target) {
        if (attacker == null || !MayDo(MoveKind.Attack, attacker.Card, target)) return;
        if (target != null ? Match.CanAttack(attacker, target) : Match.CanAttackPlayer(attacker)) {
            Tell(new Move(MoveKind.Attack) { Slot = attacker.Card.Slot, Target = target != null ? target.Card.Slot : -1, TargetIsEnemy = true });
            Run(Strike(attacker, target));
        }
        else Refuse(target == null && Match.CanAttackWith(attacker) ? "Defeat the opponent's champions first." : "That attack isn't possible.");
    }

    IEnumerator Strike(ChampionInPlay attacker, ChampionInPlay target) {
        var view = views[attacker.Card];
        selected = hovered = null;
        Refresh();
        striking = view;
        Refresh();
        var defender = SideOf(Match.Inactive);
        if (target != null) {
            var hit = Match.DefenderOf(attacker, target, out _);
            if (hit != target) yield return StepIn(hit, target);
        }
        if (attacker.CanStrike) {
            // Everyone should see this one coming.
            view.SetGlow(attacker.Data.auraColor);
            effects.Banner("Critical Hit", attacker.Data.auraColor);
            effects.Glimmer(view.Rect.anchoredPosition, attacker.Data.auraColor);
            yield return new WaitForSeconds(.5f);
        }
        SoundPlayer.Play(Sound.Swing, 1, .22f);
        var end = guarding ? guarding.Rect.anchoredPosition : target != null ? views[target.Card].Rect.anchoredPosition : PositionOf(defender.life.Rect);
        AttackResult result = null;
        List<AbilityUse> abilities = null;
        yield return view.Strike(end, () => {
            result = Impact(attacker, target, end);
            abilities = Match.AbilityUses.ToList();
        });

        // Let the hit sink in before defeated champions leave the board.
        var fallen = new List<ChampionInPlay>();
        if (result.TargetDefeated) fallen.Add(result.Target);
        if (result.AttackerDefeated) fallen.Add(attacker);
        if (fallen.Count > 0) {
            // An attacker first gets back to its slot.
            yield return new WaitForSeconds(result.AttackerDefeated ? .55f : .3f);
            yield return Defeat(fallen);
        } else if (guarding) yield return new WaitForSeconds(.5f); // The guard stays with its damage until that has been seen.
        yield return ShowAbilities(abilities);
        striking = guarding = null;
        holdPlaces = false;
        ShowChampions();
        Refresh();
        CheckForEnd();
    }

    // The guard moves in front of the champion that was chosen.
    IEnumerator StepIn(ChampionInPlay guard, ChampionInPlay target) {
        var color = guard.Data.auraColor;
        guarding = views[guard.Card];
        Refresh();
        guarding.SetGlow(color);
        var towardMiddle = new Vector2(0, guard.Card.Owner == Match.Human ? 26 : -26);
        guarding.MoveTo(views[target.Card].Rect.anchoredPosition + towardMiddle, boardScale * 1.08f, FacingOf(guard.Card.Owner));
        SoundPlayer.Play(Sound.Guard);
        effects.Banner(guard.Ability.displayName, color);
        Say(guard.Form.displayName + " protects " + target.Form.displayName + ".");
        yield return new WaitForSeconds(.6f);
        effects.Glimmer(guarding.Rect.anchoredPosition, color);
    }

    // The moment of contact: the rules are applied and both sides show their damage.
    AttackResult Impact(ChampionInPlay attacker, ChampionInPlay target, Vector2 point) {
        var view = views[attacker.Card];
        var direction = point - view.Rect.anchoredPosition;
        int fieldDamage = attacker.FieldDamage;
        var result = target != null ? Match.Attack(attacker, target) : Match.AttackPlayer(attacker);
        // The field has made this attack stronger.
        if (fieldDamage > 0) {
            var field = Match.Active.FieldCard;
            ArenaOf(Match.Active).Pulse();
            effects.Glimmer(views[field.Card].Rect.anchoredPosition, field.Data.LightOf(field));
        }
        // An ability that answered may have defeated others.
        HoldFallen(Match.AbilityUses);
        effects.Hit(point, direction, attacker.Data.auraColor);
        if (result.Perfect) effects.PerfectCut(point, direction, attacker.Data.auraColor);
        SoundPlayer.Play(Sound.Hit);
        SoundPlayer.Play(result.DamageDealt >= HeavyHit ? Sound.HeavyHit : Sound.Slash);
        background.Shake(Mathf.Lerp(.35f, 1, result.DamageDealt / 25f));

        view.GetComponent<CardView>().Show(attacker);
        if (target == null) {
            ShowLifeLost(SideOf(Match.Inactive), result.DamageDealt);
            // First, because an attacker that falls from its own attack takes its items along.
            ShowDamageBack(attacker, result, point - direction.normalized * 90);
            Say(attacker.Form.displayName + " attacks directly for " + result.DamageDealt + "."
                + (result.AttackerDefeated ? " " + attacker.Form.displayName + " falls." : attacker.CanStrike ? " The next one is a critical hit." : ""));
            return result;
        }
        target = result.Target;
        views[target.Card].Shake();
        views[target.Card].GetComponent<CardView>().Show(target);
        if (result.HitIllusion) {
            effects.Vanish(point, target.Data.auraColor);
            effects.Signs(point, Color.white, new Sign("", Icon.Illusion));
            // Whoever made it has one less.
            ShowChampions();
        }
        else if (result.TargetBlocked) effects.Signs(point, Color.white, new Sign("", Icon.Ward));
        else ShowHit(point, result.DamageDealt, result.TargetSpared);
        if (result.TargetDefeated) HoldDefeated(target);
        ShowDamageBack(attacker, result, view.Rect.anchoredPosition - direction.normalized * 70);
        if (result.HitIllusion) Say(attacker.Form.displayName + " only hits an illusion of " + target.Form.displayName + ".");
        else Say(attacker.Form.displayName + (result.TargetDefeated ? " defeats " : " attacks ") + target.Form.displayName + "."
            + (result.AttackerDefeated ? " " + attacker.Form.displayName + " falls." : attacker.CanStrike ? " The next one is a critical hit." : ""));
        return result;
    }

    // A shield next to the number means that thick skin has kept some of the damage away.
    void ShowHit(Vector2 position, int damage, int spared) {
        if (spared > 0) effects.Signs(position, damage > 0 ? Hurt : Color.white, new Sign(damage > 0 ? "-" + damage : "0", Icon.Defense));
        else if (damage > 0) effects.Number(position, damage);
    }

    static readonly Color Hurt = new Color(.95f, .46f, .36f);

    // What the attacker got from its own attack.
    void ShowDamageBack(ChampionInPlay attacker, AttackResult result, Vector2 position) {
        if (result.AttackerBlocked) effects.Signs(position, Color.white, new Sign("", Icon.Ward));
        else ShowHit(position, result.DamageTaken, result.AttackerSpared);
        if (result.AttackerDefeated) HoldDefeated(attacker);
    }

    // Keeps a defeated champion in its slot until it has crumbled, wherever it fell. Its equipment needs cards on screen again for the discard pile.
    void HoldDefeated(ChampionInPlay champion) {
        var view = views[champion.Card];
        view.Fallen = true;
        view.CanDrag = false;
        view.SetGlow(Color.clear);
        view.MoveTo(PositionOf(SlotOf(champion)), boardScale, FacingOf(champion.Card.Owner));
        view.Shake();
        foreach (var card in champion.Equipment) {
            CreateView(card);
            views[card].Place(view.Rect.anchoredPosition, pileScale, true, FacingOf(card.Owner));
            views[card].SetFaceUp(true);
            views[card].Held = true;
        }
        foreach (var card in champion.Supports) views[card].Held = true;
        // The new cards wait underneath.
        view.transform.SetAsLastSibling();
    }

    // The fallen crumble to ash at the same time. Finishes when they are gone.
    IEnumerator Defeat(IEnumerable<ChampionInPlay> fallen) {
        var running = fallen.Select(c => Run(Crumble(c))).ToList();
        foreach (var one in running) yield return one;
    }

    IEnumerator Crumble(ChampionInPlay champion) {
        const float Seconds = 1.1f;
        var view = views[champion.Card];
        var dissolve = CardDissolve.On(view, champion.Data.auraColor);
        view.Aura = Color.clear;
        // Its items and support cards slide away from under it.
        foreach (var card in champion.Equipment.Concat(champion.Supports)) views[card].Held = false;
        Refresh();
        SoundPlayer.Play(Sound.Crumble);
        effects.Ashes(view.Rect.anchoredPosition, view.Rect.rect.size * boardScale, champion.Data.auraColor, Seconds);
        yield return dissolve.Run(0, 1, Seconds);

        // It simply lies on the discard pile after that, in its base form.
        view.GetComponent<CardView>().Show(new ChampionInPlay(champion.Card));
        dissolve.Restore();
        if (champion.Card.Owner.Hand.Contains(champion.Card)) {
            // An ability brings this one back, so it stays out of sight until that is shown.
            view.gameObject.SetActive(false);
            yield break;
        }
        view.Fallen = false;
        Refresh();
        view.Arrive();
    }

    void ShowLifeLost(Side side, int amount) {
        var state = side == player ? Match.Human : Match.Opponent;
        SoundPlayer.Play(Sound.LifeLost);
        side.life.SetLife(state.Life);
        effects.Number(PositionOf(side.life.Rect), amount);
    }

    // Returns false when nothing can be played.
    bool PlayOpponentCard() {
        var side = Match.Opponent;
        if (Match.TooMany > 0) return Drop(OpponentBrain.ChooseDrop(Match));
        // In the first lesson it plays one card a turn.
        if (lesson && Match.Actions < MatchState.ActionsPerTurn) return false;
        if (opponentWaits) return side.Field.Count == 0 && side.Hand.Find(c => c.Data is ChampionData { isTroop: true }) is { } troop && Deploy(troop);
        foreach (var card in side.Hand.OrderBy(OpponentBrain.Order)) {
            if (Deploy(card)) return true;
            var target = OpponentBrain.ChooseItemTarget(Match, card);
            if (target != null && Equip(card, target)) return true;
            if (card.Data is SupportData && OpponentBrain.ChooseSupport(Match, card, out target, out var pick)) {
                Run(UseSupport(card, target, pick, target != null ? target.Card.Slot : -1));
                return true;
            }
        }
        var useless = OpponentBrain.ChooseDiscard(Match);
        return useless != null && Discard(useless);
    }

    // ---------- Playing cards ----------

    bool Deploy(Card card, int slot = -1) {
        if (!Match.CanDeploy(card)) return false;
        if (card.Owner == Match.Human && !MayDo(MoveKind.Deploy, card)) return true;
        if (card.Owner == Match.Human) Tell(new Move(MoveKind.Deploy) { Hand = PlaceInHand(card), Slot = slot });
        var champion = Match.Deploy(card, slot);
        var abilities = Match.AbilityUses.ToList();
        // Whoever falls to it stays until that has been shown.
        if (abilities.Count > 0) HoldFallen(abilities);
        var view = views[card];
        view.SetFaceUp(true);
        SoundPlayer.Play(Sound.CardPlace, 1, .12f);
        Say((card.Owner == Match.Human ? "You play " : "The opponent plays ") + card.Data.CardName + ".");
        background.PulseAt(SlotOf(champion), new Color(1, .75f, .35f, .5f));
        // With an ability to show, the numbers change when its light arrives. The others keep their places until then.
        if (abilities.Count > 0) {
            view.MoveTo(PositionOf(SlotOf(champion)), boardScale, FacingOf(card.Owner));
            Run(AnswerWithAbilities(abilities, .5f));
        }
        else ShowChampions();
        return true;
    }

    bool Equip(Card card, ChampionInPlay target) {
        if (!Match.CanEquip(card, target)) return false;
        if (card.Owner == Match.Human && !MayDo(MoveKind.Equip, card, target)) return true;
        if (card.Owner == Match.Human) Tell(new Move(MoveKind.Equip) { Hand = PlaceInHand(card), Target = target.Card.Slot });
        int level = target.Level;
        Match.Equip(card, target);
        var item = views[card];
        var champion = views[target.Card];
        views.Remove(card);
        if (inspected == card) inspected = target.Card;
        item.SetFaceUp(true);
        item.SetGlow(Selected);
        item.CanDrag = false;
        item.GetComponent<Image>().raycastTarget = false;
        var abilities = Match.AbilityUses.ToList();
        if (abilities.Count > 0) {
            resolving = true;
            HoldFallen(abilities);
        }
        bool evolves = target.Level > level;
        Run(FinishEquip(item, champion, target, (EquipmentData)card.Data, evolves, abilities));
        Say(card.Data.CardName + " equipped to " + target.Data.CardName + (evolves ? ", who evolves." : "."));
        return true;
    }

    IEnumerator FinishEquip(CardMotion item, CardMotion champion, ChampionInPlay target, EquipmentData data, bool evolves, List<AbilityUse> abilities) {
        item.transform.SetAsLastSibling();
        item.MoveTo(champion.Rect.anchoredPosition, .3f, FacingOf(target.Card.Owner));
        yield return new WaitForSeconds(.35f);
        Destroy(item.gameObject);
        champion.GetComponent<CardView>().Show(target);
        background.PulseAt(champion.transform, new Color(.35f, .9f, 1, .5f));
        SoundPlayer.Play(data.attackBonus > data.defenseBonus ? Sound.Weapon : Sound.Armor);
        if (evolves) ShowEvolution(champion, target);
        // The two announcements follow each other.
        if (abilities.Count > 0) yield return AnswerWithAbilities(abilities, evolves ? 1.1f : .2f);
    }

    // Only the signature item, or another item on top of it, makes a champion evolve.
    void ShowEvolution(CardMotion champion, ChampionInPlay target) {
        var color = target.Data.auraColor;
        bool final = target.IsFinalForm;
        SoundPlayer.Play(final ? Sound.FinalForm : Sound.Evolve);
        if (final) champion.Aura = color;
        effects.Rise(champion.Rect.anchoredPosition, champion.Rect.rect.size * boardScale, color, final);
        effects.Banner(final ? target.Form.displayName : target.Data.CardName + " evolves", color);
    }

    // Asks which card to pick first, if there is more than one.
    void StartSupport(Card card, ChampionInPlay target) {
        if (!MayDo(MoveKind.Support, card, target)) return;
        // The place that was chosen for it, or the one behind its champion.
        int slot = placed && placed.Card == card ? placedSlot : target != null ? target.Card.Slot : -1;
        var choices = Match.ChoicesFor(card, target);
        if (choices.Count < 2) { Run(UseSupport(card, target, choices.FirstOrDefault(), slot)); return; }
        choice.Open(((SupportData)card.Data).Question, choices, CreateFace, picked => {
            if (picked != null) Run(UseSupport(card, target, picked, slot));
            else Say("You keep " + card.Data.CardName + ".");
        });
    }

    // Shows the card to both players, then applies it and shows what it did.
    IEnumerator UseSupport(Card card, ChampionInPlay target, Card picked, int slot) {
        resolving = true;
        var support = (SupportData)card.Data;
        bool human = card.Owner == Match.Human;
        if (human) Tell(new Move(MoveKind.Support) {
            Hand = PlaceInHand(card), Slot = slot, Target = target != null ? target.Card.Slot : -1,
            TargetIsEnemy = target != null && target.Card.Owner == Match.Opponent, Choice = Match.ChoicesFor(card, target).IndexOf(picked)
        });
        var view = views[card];
        SoundPlayer.Play(support is FieldData ? Sound.CardPlace : Sound.Support);
        selected = hovered = null;
        shown = view;
        view.SetFaceUp(true);
        view.SetGlow(support.light);
        view.CanDrag = false;
        // Beside the champions, so it doesn't cover them.
        view.MoveTo(new Vector2(330, 40), hoverScale);
        Say((human ? "You use " : "The opponent uses ") + support.displayName + (target != null ? " on " + target.Form.displayName + "." : "."));
        yield return new WaitForSeconds(human ? .5f : 1.1f);

        Match.PlaySupport(card, target, picked, slot);
        var results = Match.Effects.ToList();
        var abilities = Match.AbilityUses.ToList();
        HoldFallen(results, abilities);
        var source = view.Rect.anchoredPosition;

        if (support is FieldData field) {
            shown = null;
            ArenaOf(card.Owner).Show(field, SideOf(card.Owner).fieldSlot);
            SoundPlayer.Play(Sound.Field);
            effects.Banner(field.displayName, field.light);
            background.Shake(.35f);
            ShowChampions();
            Refresh();
            yield return new WaitForSeconds(.9f);
            source = PositionOf(SideOf(card.Owner).fieldSlot);
        } else if (target != null && results.Count == 0) {
            var position = views[target.Card].Rect.anchoredPosition;
            effects.Beam(source, position, support.light);
            yield return new WaitForSeconds(BattleEffects.BeamTime);
            effects.Glimmer(position, support.light);
            effects.Signs(position, support.light, support.Signs(target));
        } else if (target == null) effects.Glimmer(source, support.light);

        // Cards that came back to a hand: items need a new card on screen, champions already have one.
        foreach (var owner in new[] { Match.Human, Match.Opponent })
            foreach (var held in owner.Hand) {
                if (abilities.Exists(a => a.Drawn.Contains(held))) continue; // These appear with the ability.
                if (!views.ContainsKey(held)) {
                    ShowDrawn(held);
                    if (held == picked) views[held].Place(views[target.Card].Rect.anchoredPosition, boardScale, true, FacingOf(owner));
                }
                if (!views[held].Fallen) views[held].SetFaceUp(owner == Match.Human);
            }
        ShowChampions();
        yield return ShowEffects(results, source, support.light);
        yield return new WaitForSeconds(.35f);
        shown = null;
        yield return ShowAbilities(abilities);
        holdPlaces = resolving = false;
        Refresh();
        CheckForEnd();
    }

    // Puts a support card on the table. The next click on a champion plays it, any other click takes it back.
    void PlaceSupport(Card card, Vector2 screenPoint) {
        if (!Match.CanPlaceSupport(card)) { Refuse(WhyNoSupport((SupportData)card.Data)); return; }
        if (allowed != null && !allowed(MoveKind.Support, card, Match.Human.Field.Find(c => allowed(MoveKind.Support, card, c)))) { MayDo(MoveKind.Support, card); return; }
        if (((SupportData)card.Data).Target == SupportTarget.None) { StartSupport(card, null); return; }
        selected = placed = views[card];
        placedSlot = FreeSlotNear(card, screenPoint);
        Say("Choose " + (((SupportData)card.Data).Target == SupportTarget.EnemyChampion ? "an enemy champion" : "a champion")
            + " for " + card.Data.CardName + ", or click the card to take it back.");
    }

    string WhyNoSupport(SupportData support) =>
        Match.Actions < Match.CostOf(support) ? "No actions left. End your turn."
        : !Match.HasFreePlace(support) ? "Your support row is full."
        : support.Requirement;

    // The free slot for this card that is closest to a point on the screen, or -1.
    int FreeSlotNear(Card card, Vector2 screenPoint) {
        bool champion = card.Data is ChampionData;
        if (!champion && !(card.Data is SupportData support && !support.IsField)) return -1;
        var slots = champion ? player.slots : player.supportSlots;
        var point = PointerPosition(screenPoint);
        int nearest = -1;
        float best = float.MaxValue;
        for (int i = 0; i < slots.Length; i++) {
            if (champion ? !Match.Human.IsFreeForChampion(i) : !Match.Human.IsFreeForSupport(i)) continue;
            float distance = (PositionOf(slots[i]) - point).sqrMagnitude;
            if (distance >= best) continue;
            best = distance;
            nearest = i;
        }
        return nearest;
    }

    // The slot the selected card would go to if the player clicked or let go now.
    int SlotPointedAt(Vector2 screenPoint) =>
        selected && !Placing && PlayerCanAct && !InBattle && IsOver((RectTransform)boardZone.transform, screenPoint) ? FreeSlotNear(selected.Card, screenPoint) : -1;

    void TryDeploy(Card card, Vector2 screenPoint) {
        if (card.Data is SupportData) { PlaceSupport(card, screenPoint); return; }
        if (Deploy(card, FreeSlotNear(card, screenPoint))) return;
        Refuse(Match.Actions == 0 ? "No actions left. End your turn."
            : card.Data is EquipmentData ? "Equipment goes on a champion or a troop." : "Your board is full.");
    }

    void TryDiscard(Card card) {
        if (!Discard(card)) Refuse("No actions left. End your turn.");
    }

    bool Discard(Card card) {
        if (!Match.CanDiscard(card)) return false;
        bool human = card.Owner == Match.Human;
        if (human && !MayDo(MoveKind.Discard, card)) return true;
        if (human) Tell(new Move(MoveKind.Discard) { Hand = PlaceInHand(card) });
        Match.Discard(card, out var drawn);
        views[card].SetFaceUp(true);
        SoundPlayer.Play(Sound.CardDiscard);
        if (drawn != null) ShowDrawn(drawn, .16f);
        ShowChampions();
        Say(drawn == null ? (human ? "You discard " : "The opponent discards ") + card.Data.CardName + ". The deck is empty."
            : human ? "You trade " + card.Data.CardName + " for " + drawn.Data.CardName + "."
            : "The opponent trades " + card.Data.CardName + " for a new card.");
        var abilities = Match.AbilityUses.ToList();
        if (abilities.Count > 0) Run(AnswerWithAbilities(abilities, .35f));
        return true;
    }

    // Discards a card because the hand is too large.
    bool Drop(Card card) {
        if (Match.TooMany == 0 || !card.Owner.Hand.Contains(card) || card.Owner != Match.Active) return false;
        bool human = card.Owner == Match.Human;
        if (human) Tell(new Move(MoveKind.Drop) { Hand = PlaceInHand(card) });
        Match.Drop(card);
        views[card].SetFaceUp(true);
        SoundPlayer.Play(Sound.CardDiscard);
        if (human) selected = null;
        Say((human ? "You discard " : "The opponent's hand is full. They discard ") + card.Data.CardName + ".");
        return true;
    }

    // Shows the question while the hand is too large.
    void UpdateDiscardPrompt() {
        if (!MustDrop) {
            if (discardPrompt.IsOpen) { discardPrompt.Hide(); Refresh(); }
            return;
        }
        bool opens = !discardPrompt.IsOpen;
        discardPrompt.Show(Match.TooMany, selected ? selected.Card.Data : null);
        if (!opens) return;
        SoundPlayer.Play(Sound.Page);
        Say("You can hold " + MatchState.HandLimit + " cards. Discarding is free.");
    }

    // Uses an item or support card on a champion.
    void TryEquip(Card card, ChampionInPlay target) {
        if (card.Data is SupportData support) {
            if (Match.CanPlaySupport(card, target)) StartSupport(card, target);
            else if (support.Target == SupportTarget.None) PlaceSupport(card, PointerOnScreen);
            else Refuse(Match.CanPlaceSupport(card) ? support.displayName + " can't be used on that champion." : WhyNoSupport(support));
            return;
        }
        if (Equip(card, target)) return;
        if (Match.Actions == 0) Refuse("No actions left. End your turn.");
        else if (card.Data is EquipmentData item && item.signature && item.requiredChampionId != target.Data.championId)
            Refuse(item.displayName + " belongs to " + (DeckList.Get.OwnerOf(item) is { } owner ? owner.CardName : "another champion") + ".");
        else if (card.Data is EquipmentData) Refuse(target.Data.isTroop ? "A troop can hold only one item." : target.Form.displayName + " can't hold more items.");
        else TryDeploy(card, PointerOnScreen);
    }

    // ---------- Input ----------

    void Update() {
        room.Tick();
        Phone.SteadyFingers();
        ShowWhoIsAway();
        if (Match == null) return;
        if (Phone.WantsBack) { StepBack(); if (Match == null) return; }
        UpdateClock();
        UpdateDiscardPrompt();
        UpdateEndScreen();
        leave.GetComponentInChildren<Text>().text = online == null ? "Menu" : Time.unscaledTime < leaveUntil ? "Sure?" : "Leave";
        if (Pointer.current == null) return;
        // Your own cards report hovering themselves. This only looks after the opponent's cards.
        var point = Pointer.current.position.ReadValue();
        var over = pile.IsOpen || !Phone.Points ? null : OpponentCardAt(point);
        int slot = Phone.Points ? SlotPointedAt(point) : -1;
        if (slot != pointedSlot) {
            pointedSlot = slot;
            Refresh();
        }
        if (over != hovered && (over || hovered && hovered.Card.Owner == Match.Opponent)) {
            hovered = over;
            Refresh();
        }
        UpdateAim(point);
        UpdateHold(point);
    }

    // Holding the left button on a card fills a circle and then opens its details. The next press closes them.
    void UpdateHold(Vector2 screenPoint) {
        const float Delay = .12f; // Ordinary clicks are over before the circle shows.
        if (Pointer.current.press.wasPressedThisFrame && Time.frameCount > inspectedAt) {
            closed = null;
            if (inspected != null && !IsOver((RectTransform)details.transform, screenPoint)) {
                closed = inspected;
                Inspect(null);
            }
        }
        if (!holding) { holdRing.Progress = 0; return; }
        held += Time.unscaledDeltaTime;
        // Near the edge the circle moves inward, so it is never cut off.
        var room = cardLayer.rect.size / 2 - Vector2.one * (holdRing.radius + holdRing.width * 2);
        var position = PointerPosition(screenPoint);
        holdRing.rectTransform.anchoredPosition = new Vector2(Mathf.Clamp(position.x, -room.x, room.x), Mathf.Clamp(position.y, -room.y, room.y));
        holdRing.Progress = (held - Delay) / (holdTime - Delay);
        if (held < holdTime) return;
        holding.SkipClick = true;
        Inspect(holding.Card);
        holding = null;
    }

    static Vector2 PointerOnScreen => Pointer.current != null ? Pointer.current.position.ReadValue() : Vector2.zero;

    Camera EventCamera => background.Canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : background.Canvas.worldCamera;

    bool IsOver(RectTransform rect, Vector2 screenPoint) => RectTransformUtility.RectangleContainsScreenPoint(rect, screenPoint, EventCamera);

    Vector2 PointerPosition(Vector2 screenPoint) {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(cardLayer, screenPoint, EventCamera, out var point);
        return point;
    }

    // Uses the slot instead of the card, because the slot stays still while the card turns under the pointer.
    CardMotion OpponentCardAt(Vector2 screenPoint) {
        if (striking || Match.Winner != null || selected && selected.Carried) return null;
        var field = Match.Opponent.Field;
        foreach (var champion in field)
            if (IsOver(SlotOf(champion), screenPoint)) return views[champion.Card];
        // Support cards are no targets, so they stay out of the way while something is selected.
        if (selected) return null;
        if (Match.Opponent.FieldCard != null && IsOver(opponent.fieldSlot, screenPoint)) return views[Match.Opponent.FieldCard.Card];
        foreach (var card in Match.Opponent.Support)
            if (IsOver(opponent.supportSlots[card.Slot], screenPoint)) return views[card];
        return null;
    }

    void Select(CardMotion view) {
        if (view) SoundPlayer.Play(Sound.CardPick);
        selected = view;
        placed = null;
        Refresh();
    }

    void PlaySelected(System.Action<Card> play) {
        if (!selected || !PlayerCanAct || InBattle) return;
        var card = selected.Card;
        selected = null;
        play(card);
        Refresh();
    }

    // Shows a card's description at the side of the screen. Null closes it.
    void Inspect(Card card) {
        var before = inspected;
        inspected = card != null && IsHiddenCard(card) ? null : card;
        if (inspected != null) inspectedAt = Time.frameCount;
        if (inspected != before) SoundPlayer.Play(inspected != null ? Sound.Page : Sound.Close);
        Refresh();
    }

    void RefreshDetails() {
        if (inspected == null || !views.ContainsKey(inspected)) { details.Hide(); return; }
        if (inspected.Data is EquipmentData item) {
            details.ShowEquipment(item, DeckList.Get.OwnerOf(item));
            return;
        }
        if (inspected.Data is SupportData support) {
            var helped = inspected.Owner.Field.Find(c => c.Supports.Contains(inspected));
            var field = inspected.Owner.FieldCard;
            details.ShowSupport(support, helped != null ? "Used on " + helped.Form.displayName
                : field != null && field.Card == inspected ? field.Data.Status(field) : "");
            return;
        }
        var champion = inspected.Owner.Field.Find(c => c.Card == inspected);
        details.ShowChampion(champion ?? new ChampionInPlay(inspected), champion != null, champion != null ? StatusOf(champion) : "");
    }

    string StatusOf(ChampionInPlay champion) {
        if (champion.Card.Owner != Match.Active) return "";
        return champion.Frozen ? "Frozen: can't attack this turn" : champion.AttacksLeft > 1 ? "Can attack " + champion.AttacksLeft + " times" : champion.Ready ? "Ready to attack" : "Can't attack until next turn";
    }

    // Trades the selected card for a new one, or shows everything in the pile.
    void ClickDiscard(PlayerState owner) {
        if (owner == Match.Human && selected && MustDrop) { Drop(selected.Card); return; }
        if (owner == Match.Human && selected && PlayerCanAct && !InBattle) { PlaySelected(TryDiscard); return; }
        Select(null);
        pile.Open(owner == Match.Human ? "Your discard pile" : "Opponent's discard pile", owner.Discard, CreateFace);
    }

    void OnCardClicked(CardMotion view) {
        if (view.Card.Owner.Discard.Contains(view.Card)) { ClickDiscard(view.Card.Owner); return; }
        if (LookAt(view)) return;
        if (MustDrop) {
            if (!Match.Human.Hand.Contains(view.Card)) return;
            Select(selected == view ? null : view);
            ReadChosen();
            return;
        }
        if (!PlayerCanAct) return;
        if (InBattle) { ClickInBattle(view); return; }
        var card = view.Card;
        if (Match.Human.Hand.Contains(card)) {
            bool deselect = selected == view;
            Select(deselect ? null : view);
            ReadChosen();
            string free = card.Data is SupportData s && Match.CostOf(s) == 0 ? " It's free this time." : "";
            string trade = Match.TradeCost == 0 ? " to trade it for a new card, free this time." : " to trade it for a new card.";
            if (!deselect) Say(card.Data is ChampionData ? "Click your board to play it, or your discard pile" + trade
                : card.Data is SupportData support ? (support.Target == SupportTarget.None ? "Click your board to use it." : "Click your board to place it, then choose a champion.") + free
                : Match.Human.Field.Exists(c => Match.CanEquip(card, c)) ? "Click a glowing champion, or your discard pile" + trade
                : (DeckList.Get.OwnerOf((EquipmentData)card.Data) is { } owner ? "This waits for " + owner.CardName : "No champion can take this now") + ". Click your discard pile" + trade);
            return;
        }
        // Some support cards can be used on enemy champions too.
        var champion = card.Owner.Field.Find(c => c.Card == card);
        if (champion != null && (champion.Card.Owner == Match.Human || selected && selected.Card.Data is SupportData)) PlaySelected(c => TryEquip(c, champion));
    }

    void OnDropped(CardMotion view, PointerEventData e) {
        selected = null;
        bool Over(RectTransform rect) => IsOver(rect, e.position);
        if (MustDrop) {
            if (!Over(player.discard) || !Drop(view.Card)) Refresh();
            return;
        }
        if (PlayerCanAct && InBattle) {
            // The same slots the arrow snaps to, so what is highlighted is what gets hit.
            var over = OpponentCardAt(e.position);
            var enemy = over ? Match.Opponent.Field.Find(c => c.Card == over.Card) : null;
            if (enemy != null || Over(opponent.life.Rect)) TryAttack(AttackerOf(view), enemy);
            else Say(BattleHint);
            Refresh();
            return;
        }
        if (!PlayerCanAct || !Match.Human.Hand.Contains(view.Card)) { Refresh(); return; }
        var champion = ChampionAt(e.position);
        if (champion != null && champion.Card.Owner == Match.Opponent && !(view.Card.Data is SupportData)) champion = null;
        if (Over(player.discard)) TryDiscard(view.Card);
        else if (champion != null) TryEquip(view.Card, champion);
        else if (Over((RectTransform)boardZone.transform)) TryDeploy(view.Card, e.position);
        Refresh();
    }

    // ---------- Display ----------

    Side SideOf(PlayerState owner) => owner == Match.Human ? player : opponent;

    // The opponent's cards are turned around to face the opponent, like on a real table. Hovering turns them to you.
    float FacingOf(PlayerState owner) => owner == Match.Human ? 0 : 180;

    Vector2 PositionOf(RectTransform target) => cardLayer.InverseTransformPoint(target.position);

    // Tells the player why something isn't possible.
    void Refuse(string reason) {
        SoundPlayer.Play(Sound.Denied);
        Say(reason);
    }

    void Say(string text) {
        message.text = Phone.Words(text);
        Refresh();
    }

    GameObject CreateFace(Card card, Transform parent) => CreatePicture(card.Data, parent);

    // The picture of a card as it is printed. Champions are in their base form.
    GameObject CreatePicture(CardData data, Transform parent) {
        if (data is ChampionData champion) {
            var face = Instantiate(championPrefab, parent);
            face.ShowForm(champion, 0);
            return face.gameObject;
        }
        if (data is SupportData support) {
            var face = Instantiate(support.IsField ? Resources.Load<SupportCardView>("FieldCard") : supportPrefab, parent);
            face.Show(support);
            return face.gameObject;
        }
        var item = Instantiate(equipmentPrefab, parent);
        item.Show((EquipmentData)data);
        return item.gameObject;
    }

    // A card that comes from the deck.
    void ShowDrawn(Card card, float delay = 0) {
        CreateView(card);
        SoundPlayer.Play(Sound.CardDraw, 1, delay);
    }

    void CreateView(Card card) {
        var view = CreateFace(card, cardLayer);
        view.name = card.Data.CardName;
        var motion = view.GetComponent<CardMotion>();
        motion.Card = card;
        motion.Place(PositionOf(SideOf(card.Owner).deck), pileScale, false, FacingOf(card.Owner));
        if (motion.TryGetComponent<CardView>(out var champion)) champion.KeepNumbersUpright = card.Owner == Match.Opponent;
        motion.SetFaceUp(card.Owner == Match.Human);
        motion.Clicked += OnCardClicked;
        motion.Inspected += v => Inspect(v.Card);
        motion.Pressed += v => { if (!IsHiddenCard(v.Card)) { holding = v; held = 0; } };
        motion.Released += v => holding = null;
        motion.HoverStarted += v => {
            if (v.Card.Owner != Match.Human) return;
            hovered = v;
            if (Match.Human.Hand.Contains(v.Card) && !selected) SoundPlayer.Play(Sound.CardHover);
            Refresh();
        };
        motion.HoverEnded += v => { if (hovered == v) { hovered = null; Refresh(); } };
        motion.DragStarted += v => { hovered = null; Select(v); };
        motion.Dropped += OnDropped;
        views[card] = motion;
    }

    // The borders of cards on the table are always moving.
    void LightBorders() {
        foreach (var view in views.Values) {
            if (!view.TryGetComponent<CardLights>(out var lights)) continue;
            var owner = view.Card.Owner;
            lights.InPlay = view == shown || view == placed || owner.Support.Contains(view.Card) || owner.FieldCard?.Card == view.Card;
        }
    }

    void Refresh() {
        if (Match == null) return;
        LightBorders();
        LayoutSide(Match.Opponent, opponent, -1);
        LayoutSide(Match.Human, player, 1);
        // Keep the card being looked at or moved on top.
        if (hovered && !selected && !IsHiddenCard(hovered.Card)) hovered.transform.SetAsLastSibling();
        if (selected) selected.transform.SetAsLastSibling();
        if (guarding) guarding.transform.SetAsLastSibling();
        if (striking) striking.transform.SetAsLastSibling();
        if (shown) shown.transform.SetAsLastSibling();

        // Some champions get stronger and weaker with the hand or the number of enemies.
        if (!resolving && !striking)
            foreach (var champion in Match.Human.Field.Concat(Match.Opponent.Field))
                if (champion.Ability && champion.Ability.CountsHand && views.TryGetValue(champion.Card, out var view)) view.GetComponent<CardView>().Show(champion);

        RefreshDetails();

        bool canPlace = selected && Match.CanDeploy(selected.Card);
        for (int i = 0; i < player.slots.Length; i++)
            player.slots[i].GetComponent<Image>().color = canPlace && Match.Human.IsFreeForChampion(i) ? i == pointedSlot ? Target : FreeSlot : slotColors[i];
        canPlace = selected && !Placing && Match.CanPlaceSupport(selected.Card);
        for (int i = 0; i < player.supportSlots.Length; i++)
            player.supportSlots[i].GetComponent<Image>().color = canPlace && !((SupportData)selected.Card.Data).IsField && Match.Human.IsFreeForSupport(i) ? i == pointedSlot ? Target : FreeSlot : supportColors[i];
        var fieldImage = player.fieldSlot.GetComponent<Image>();
        if (fieldColor.a == 0) fieldColor = fieldImage.color;
        fieldImage.color = canPlace && ((SupportData)selected.Card.Data).IsField ? Target : fieldColor;
        discardGlow.enabled = selected && (MustDrop || Match.CanDiscard(selected.Card));

        for (int i = 0; i < actionPips.Length; i++)
            actionPips[i].color = i < Match.Actions ? Color.white : new Color(.25f, .25f, .3f, .6f);
        endTurn.interactable = PlayerCanAct;
        battle.interactable = PlayerCanAct && Match.CanBeginBattle;
        var attacker = InBattle && selected ? AttackerOf(selected) : null;
        opponent.life.SetGlow(attacker != null && Match.CanAttackPlayer(attacker) ? PossibleTarget : Color.clear);
    }

    bool IsHiddenCard(Card card) => Match.Opponent.Hand.Contains(card);

    // While choosing a target, an opponent's card turns but stays small so it doesn't cover the other targets.
    float HoverScaleOf(CardMotion view, bool human) =>
        view == selected ? boardScale * 1.12f : view != hovered ? boardScale : !selected ? hoverScale : human ? boardScale : targetHoverScale;

    Color FieldGlow(ChampionInPlay champion, CardMotion view) {
        if (view == selected) return Selected;
        if (selected && (Match.CanEquip(selected.Card, champion) || Match.CanPlaySupport(selected.Card, champion))) return Target;
        // A card that an ability has just drawn is still on its way.
        if (PlayerCanAct && !InBattle && !selected && Match.Human.Hand.Find(c => views.ContainsKey(c) && MakesEvolve(c, champion)) is { } item)
            return BondGlow(champion.Data, view, views[item]);
        if (!PlayerCanAct || !InBattle) return Color.clear;
        if (selected && Match.CanAttack(AttackerOf(selected), champion)) return view == hovered ? AttackTarget : PossibleTarget;
        return !selected && Match.CanAttackWith(champion) ? CanAttack : Color.clear;
    }

    // A signature item in the hand and its champion on the table shine in the color of that champion, and brighter when
    // the pointer is on one of them.
    bool MakesEvolve(Card card, ChampionInPlay champion) => card.Data is EquipmentData { signature: true } && Match.CanEquip(card, champion);

    Color BondGlow(ChampionData champion, CardMotion one, CardMotion other) {
        var color = champion.auraColor;
        color.a = hovered && (hovered == one || hovered == other) ? 1 : .6f;
        return color;
    }

    Color HandGlow(CardMotion view) {
        if (view == selected) return Selected;
        if (MustDrop) return AttackTarget;
        if (!PlayerCanAct || InBattle || !CanUse(view.Card)) return Color.clear;
        var champion = Match.Human.Field.Find(c => MakesEvolve(view.Card, c));
        return champion != null ? BondGlow(champion.Data, view, views[champion.Card]) : Playable;
    }

    // Support cards and items without a champion to use them on don't light up.
    bool CanUse(Card card) => card.Data is SupportData ? Match.CanPlaceSupport(card)
        : card.Data is EquipmentData ? Match.Human.Field.Exists(c => Match.CanEquip(card, c)) : Match.CanDeploy(card);

    void LayoutSide(PlayerState state, Side side, int direction) {
        bool human = state == Match.Human;
        float facing = FacingOf(state);

        for (int i = 0; i < state.Discard.Count; i++) {
            var view = views[state.Discard[i]];
            if (view.Fallen) continue;
            // Items that still lie under their fallen champion stay there.
            if (!view.Held) view.transform.SetAsLastSibling();
            view.CanDrag = false;
            view.SetGlow(Color.clear);
            if (state.Discard[i].Data is FieldData) view.GetComponent<SupportCardView>().Counter = null;
            view.MoveTo(PositionOf(side.discard), pileScale, facing + (i % 2 == 0 ? 3 : -4));
        }

        for (int i = 0; i < state.Field.Count; i++) {
            var view = views[state.Field[i].Card];
            view.transform.SetAsLastSibling();
            view.CanDrag = human && PlayerCanAct && Match.CanAttackWith(state.Field[i]);
            view.DragAims = true;
            view.SetGlow(FieldGlow(state.Field[i], view));
            view.GetComponent<CardView>().ExplainBuffs = view == hovered && !selected;
            // During an attack everyone keeps their place, even one that has stepped in front of another.
            if (striking || holdPlaces) continue;
            view.MoveTo(PositionOf(SlotOf(state.Field[i])), HoverScaleOf(view, human), view == hovered ? 0 : facing);
        }

        for (int i = 0; i < state.Support.Count; i++) {
            var view = views[state.Support[i]];
            view.transform.SetAsLastSibling();
            view.CanDrag = false;
            view.SetGlow(Color.clear);
            if (striking) continue;
            bool enlarged = view == hovered && !selected;
            var position = PositionOf(side.supportSlots[state.Support[i].Slot]);
            // The row is close to the edge of the screen, so an enlarged card moves inward.
            float edge = cardLayer.rect.height / 2 - 160 * hoverScale;
            if (enlarged) position.y = Mathf.Clamp(position.y, -edge, edge);
            view.MoveTo(position, enlarged ? hoverScale : supportScale, enlarged ? 0 : facing);
        }
        if (state.FieldCard != null) {
            var view = views[state.FieldCard.Card];
            view.transform.SetAsLastSibling();
            view.CanDrag = false;
            bool enlarged = view == shown || view == hovered && !selected;
            view.SetGlow(view == shown ? state.FieldCard.Data.light : Color.clear);
            view.GetComponent<SupportCardView>().Counter = state.FieldCard.Data.Counter(state.FieldCard);
            ArenaOf(state).Heat = state.FieldCard.Data.Heat(state.FieldCard);
            view.MoveTo(PositionOf(side.fieldSlot), enlarged ? hoverScale : boardScale, enlarged ? 0 : facing);
        }
        if (human && Placing) {
            placed.CanDrag = PlayerCanAct;
            placed.SetGlow(Selected);
            placed.MoveTo(PositionOf(side.supportSlots[placedSlot]), supportScale * 1.15f);
        }

        // Fan the hand out. While dealing, only the cards that have left the deck are counted.
        int undealt = state.Hand.Count(c => !views.ContainsKey(c));
        var hand = state.Hand.Where(views.ContainsKey).Select(c => views[c]).Where(v => v != shown && !v.Fallen && (!Placing || v != placed)).ToList();
        var center = PositionOf(side.hand);
        float spacing = Mathf.Min(human ? 118 : 60, side.hand.rect.width / Mathf.Max(1, hand.Count));
        for (int i = 0; i < hand.Count; i++) {
            var view = hand[i];
            float offset = i - (hand.Count - 1) / 2f;
            var position = center + new Vector2(offset * spacing, -offset * offset * 4 * direction);
            view.transform.SetAsLastSibling();
            view.CanDrag = human && (MustDrop || PlayerCanAct && !InBattle);
            view.DragAims = false;
            view.SetGlow(human ? HandGlow(view) : Color.clear);
            if (view.Carried) continue;
            // Raised cards keep their bottom edge at the bottom of the screen, so the pointer never falls off them.
            bool raised = human && (view == selected || view == hovered && !selected);
            // On a phone a card that is chosen gets out of the way of the table, because it stays raised.
            float raise = Phone.On && view == selected ? .82f : hoverScale;
            if (raised) view.MoveTo(new Vector2(position.x, cardLayer.rect.yMin + 150 * raise), raise);
            else view.MoveTo(position, human ? handScale : pileScale, facing - offset * 3 * direction);
        }

        side.deckCount.text = (state.Deck.Count + undealt).ToString();
        // An empty deck fades out to show there is nothing left to draw.
        side.deck.GetComponent<Image>().color = new Color(1, 1, 1, state.Deck.Count + undealt > 0 ? 1 : .15f);
        side.discardCount.text = state.Discard.Count.ToString();
    }
}
