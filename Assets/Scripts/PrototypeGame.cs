using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Connects the rules in MatchState to the cards and buttons in the scene.
public class PrototypeGame : MonoBehaviour {
    // Where one side's cards go. Move these objects in the scene to change the layout.
    [System.Serializable]
    public class Side {
        public RectTransform hand, deck, discard;
        public RectTransform[] slots;
        public Text deckCount, discardCount;
    }

    [Header("Cards")]
    public DeckData playerDeck;
    public DeckData opponentDeck;
    public CardView championPrefab;
    public EquipmentCardView equipmentPrefab;

    [Header("Scene")]
    public Side player;
    public Side opponent;
    public RectTransform cardLayer;
    public BoardBackground background;
    public Button endTurn, restart, boardZone, discardZone;
    public Image discardGlow;
    public Image[] actionPips;
    public Text turnTitle, message;

    [Header("Feel")]
    public float handScale = .72f;
    public float boardScale = .62f, pileScale = .5f, hoverScale = 1f;
    public float opponentDelay = .9f, dealDelay = .12f;

    static readonly Color Playable = new Color(1, .78f, .35f, .3f), Selected = new Color(1, .85f, .4f, 1), Target = new Color(.35f, .9f, 1, 1);

    public MatchState Match { get; private set; }

    readonly Dictionary<Card, CardMotion> views = new Dictionary<Card, CardMotion>();
    CardMotion selected, hovered;
    bool dealing;
    Color[] slotColors;

    bool PlayerCanAct => !dealing && Match.Active == Match.Human;

    void Start() {
        endTurn.onClick.AddListener(() => { if (PlayerCanAct) StartCoroutine(OpponentTurn()); });
        restart.onClick.AddListener(NewGame);
        boardZone.onClick.AddListener(() => PlaySelected(TryDeploy));
        discardZone.onClick.AddListener(() => PlaySelected(TryDiscard));
        background.Clicked += () => Select(null);
        slotColors = player.slots.Select(s => s.GetComponent<Image>().color).ToArray();
        NewGame();
    }

    void NewGame() {
        StopAllCoroutines();
        foreach (Transform card in cardLayer) Destroy(card.gameObject);
        views.Clear();
        selected = hovered = null;
        Match = new MatchState(playerDeck.cards, opponentDeck.cards, new System.Random());
        StartCoroutine(Deal());
    }

    // ---------- Turns ----------

    IEnumerator Deal() {
        dealing = true;
        turnTitle.text = "Dealing";
        message.text = "";
        Refresh();
        for (int i = 0; i < MatchState.StartingHand; i++) {
            foreach (var side in new[] { Match.Human, Match.Opponent }) {
                if (i < side.Hand.Count) CreateView(side.Hand[i]);
                Refresh();
                yield return new WaitForSeconds(dealDelay);
            }
        }
        yield return new WaitForSeconds(.3f);
        dealing = false;
        BeginPlayerTurn();
    }

    void BeginPlayerTurn() {
        var drawn = Match.BeginNextTurn();
        if (drawn != null) CreateView(drawn);
        turnTitle.text = "Your turn";
        Say(drawn != null ? "You drew " + drawn.Data.CardName + "." : "Your deck is empty.");
    }

    IEnumerator OpponentTurn() {
        Select(null);
        var drawn = Match.BeginNextTurn();
        if (drawn != null) CreateView(drawn);
        turnTitle.text = "Opponent's turn";
        Say(drawn != null ? "The opponent draws a card." : "The opponent's deck is empty.");
        yield return new WaitForSeconds(opponentDelay);
        while (PlayOpponentCard()) yield return new WaitForSeconds(opponentDelay);
        BeginPlayerTurn();
    }

    // Plays signature items first, then champions, then universal items. Returns false when nothing can be played.
    bool PlayOpponentCard() {
        var side = Match.Opponent;
        foreach (var card in side.Hand.OrderBy(PlayOrder)) {
            if (Deploy(card)) return true;
            // Prefer a champion that already has its signature item, because that reaches the final form.
            var target = side.Field.Where(c => Match.CanEquip(card, c)).OrderByDescending(c => c.Signature ? 1 : 0).FirstOrDefault();
            if (target != null && Equip(card, target)) return true;
        }
        return false;
    }

    static int PlayOrder(Card card) => card.Data is EquipmentData item ? (item.signature ? 0 : 2) : 1;

    // ---------- Playing cards ----------

    bool Deploy(Card card) {
        var champion = Match.Deploy(card);
        if (champion == null) return false;
        var view = views[card];
        view.SetFaceUp(true);
        Say((card.Owner == Match.Human ? "You play " : "The opponent plays ") + card.Data.CardName + ".");
        background.PulseAt(SideOf(card.Owner).slots[card.Owner.Field.IndexOf(champion)], new Color(1, .75f, .35f, .5f));
        return true;
    }

    bool Equip(Card card, ChampionInPlay target) {
        if (!Match.Equip(card, target)) return false;
        var item = views[card];
        var champion = views[target.Card];
        views.Remove(card);
        item.SetFaceUp(true);
        item.SetGlow(Selected);
        item.CanDrag = false;
        item.GetComponent<Image>().raycastTarget = false;
        StartCoroutine(FinishEquip(item, champion, target));
        Say(card.Data.CardName + " equipped to " + target.Data.CardName + ".");
        return true;
    }

    IEnumerator FinishEquip(CardMotion item, CardMotion champion, ChampionInPlay target) {
        item.transform.SetAsLastSibling();
        item.MoveTo(champion.Rect.anchoredPosition, .3f);
        yield return new WaitForSeconds(.35f);
        Destroy(item.gameObject);
        champion.GetComponent<CardView>().Show(target);
        background.PulseAt(champion.transform, new Color(.35f, .9f, 1, .5f));
    }

    void TryDeploy(Card card) {
        if (Deploy(card)) return;
        Say(Match.Actions == 0 ? "No actions left. End your turn."
            : card.Data is EquipmentData ? "Equipment goes on a champion." : "Your board is full.");
    }

    void TryDiscard(Card card) {
        if (!Match.Discard(card)) { Say("No actions left. End your turn."); return; }
        views[card].SetFaceUp(true);
        Say("You discard " + card.Data.CardName + ".");
    }

    void TryEquip(Card card, ChampionInPlay target) {
        if (Equip(card, target)) return;
        if (Match.Actions == 0) Say("No actions left. End your turn.");
        else if (card.Data is EquipmentData item && item.signature && item.requiredChampionId != target.Data.championId)
            Say(item.displayName + " belongs to another champion.");
        else if (card.Data is EquipmentData) Say("That slot is already filled.");
        else TryDeploy(card);
    }

    // ---------- Input ----------

    void Select(CardMotion view) {
        selected = view;
        Refresh();
    }

    void PlaySelected(System.Action<Card> play) {
        if (!selected || !PlayerCanAct) return;
        var card = selected.Card;
        selected = null;
        play(card);
        Refresh();
    }

    void OnCardClicked(CardMotion view) {
        if (!PlayerCanAct) return;
        var card = view.Card;
        if (Match.Human.Hand.Contains(card)) {
            bool deselect = selected == view;
            Select(deselect ? null : view);
            if (!deselect) Say(card.Data is ChampionData ? "Click your board to play it, or the discard pile." : "Click a glowing champion, or the discard pile.");
            return;
        }
        var champion = Match.Human.Field.Find(c => c.Card == card);
        if (champion != null) PlaySelected(c => TryEquip(c, champion));
        else if (Match.Human.Discard.Contains(card)) PlaySelected(TryDiscard);
    }

    void OnDropped(CardMotion view, PointerEventData e) {
        selected = null;
        if (!PlayerCanAct || !Match.Human.Hand.Contains(view.Card)) { Refresh(); return; }
        bool Over(RectTransform rect) => RectTransformUtility.RectangleContainsScreenPoint(rect, e.position, e.pressEventCamera);
        var champion = Match.Human.Field.Find(c => Over(views[c.Card].Rect));
        if (Over(player.discard)) TryDiscard(view.Card);
        else if (champion != null) TryEquip(view.Card, champion);
        else if (Over((RectTransform)boardZone.transform)) TryDeploy(view.Card);
        Refresh();
    }

    // ---------- Display ----------

    Side SideOf(PlayerState owner) => owner == Match.Human ? player : opponent;

    Vector2 PositionOf(RectTransform target) => cardLayer.InverseTransformPoint(target.position);

    void Say(string text) {
        message.text = text;
        Refresh();
    }

    void CreateView(Card card) {
        GameObject view;
        if (card.Data is ChampionData) {
            var champion = Instantiate(championPrefab, cardLayer);
            champion.Show(new ChampionInPlay(card));
            view = champion.gameObject;
        } else {
            var item = Instantiate(equipmentPrefab, cardLayer);
            item.Show((EquipmentData)card.Data);
            view = item.gameObject;
        }
        view.name = card.Data.CardName;
        var motion = view.GetComponent<CardMotion>();
        motion.Card = card;
        motion.Place(PositionOf(SideOf(card.Owner).deck), pileScale, false);
        motion.SetFaceUp(card.Owner == Match.Human);
        motion.Clicked += OnCardClicked;
        motion.HoverStarted += v => { hovered = v; Refresh(); };
        motion.HoverEnded += v => { if (hovered == v) { hovered = null; Refresh(); } };
        motion.DragStarted += v => { hovered = null; Select(v); };
        motion.Dropped += OnDropped;
        views[card] = motion;
    }

    void Refresh() {
        LayoutSide(Match.Opponent, opponent, -1);
        LayoutSide(Match.Human, player, 1);
        // Keep the card being looked at or moved on top.
        if (hovered && !selected && !IsHiddenCard(hovered.Card)) hovered.transform.SetAsLastSibling();
        if (selected) selected.transform.SetAsLastSibling();

        bool canPlace = selected && Match.CanDeploy(selected.Card);
        for (int i = 0; i < player.slots.Length; i++)
            player.slots[i].GetComponent<Image>().color = canPlace && i >= Match.Human.Field.Count ? Target : slotColors[i];
        discardGlow.enabled = selected && Match.CanDiscard(selected.Card);

        for (int i = 0; i < actionPips.Length; i++)
            actionPips[i].color = i < Match.Actions ? Color.white : new Color(.25f, .25f, .3f, .6f);
        endTurn.interactable = PlayerCanAct;
    }

    bool IsHiddenCard(Card card) => Match.Opponent.Hand.Contains(card);

    void LayoutSide(PlayerState state, Side side, int direction) {
        bool human = state == Match.Human;

        for (int i = 0; i < state.Discard.Count; i++) {
            var view = views[state.Discard[i]];
            view.transform.SetAsLastSibling();
            view.CanDrag = false;
            view.SetGlow(Color.clear);
            view.MoveTo(PositionOf(side.discard), pileScale, i % 2 == 0 ? 3 : -4);
        }

        for (int i = 0; i < state.Field.Count; i++) {
            var view = views[state.Field[i].Card];
            view.transform.SetAsLastSibling();
            view.CanDrag = false;
            view.SetGlow(selected && Match.CanEquip(selected.Card, state.Field[i]) ? Target : Color.clear);
            view.MoveTo(PositionOf(side.slots[i]), view == hovered && !selected ? hoverScale : boardScale);
        }

        // Fan the hand out. While dealing, only the cards that have left the deck are counted.
        var hand = state.Hand.Where(views.ContainsKey).Select(c => views[c]).ToList();
        var center = PositionOf(side.hand);
        float spacing = Mathf.Min(human ? 118 : 60, side.hand.rect.width / Mathf.Max(1, hand.Count));
        for (int i = 0; i < hand.Count; i++) {
            var view = hand[i];
            float offset = i - (hand.Count - 1) / 2f;
            var position = center + new Vector2(offset * spacing, -offset * offset * 4 * direction);
            view.transform.SetAsLastSibling();
            view.CanDrag = human && PlayerCanAct;
            view.SetGlow(view == selected ? Selected : human && PlayerCanAct && Match.Actions > 0 ? Playable : Color.clear);
            if (view.Dragging) continue;
            // Raised cards keep their bottom edge at the bottom of the screen, so the pointer never falls off them.
            bool raised = human && (view == selected || view == hovered && !selected);
            if (raised) view.MoveTo(new Vector2(position.x, cardLayer.rect.yMin + 150 * hoverScale), hoverScale);
            else view.MoveTo(position, human ? handScale : pileScale, -offset * 3 * direction);
        }

        int undealt = state.Hand.Count - hand.Count;
        side.deckCount.text = (state.Deck.Count + undealt).ToString();
        // An empty deck fades out to show there is nothing left to draw.
        side.deck.GetComponent<Image>().color = new Color(1, 1, 1, state.Deck.Count + undealt > 0 ? 1 : .15f);
        side.discardCount.text = state.Discard.Count.ToString();
    }
}
