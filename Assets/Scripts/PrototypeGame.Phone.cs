using UnityEngine;
using UnityEngine.UI;

// The table on a phone. Its screen is small but wide, so everything at the sides is larger there and closer to the edges.
public partial class PrototypeGame {
    // How much larger the panels at the sides are.
    float sideSize = 1;
    // The card whose details were closed by the finger that is on the screen now.
    Card closed;
    int inspectedAt;

    void ArrangeForPhone() {
        Phone.Enlarge((RectTransform)choice.transform, 1.3f);
        Phone.Enlarge((RectTransform)endScreen.transform, 1.35f);
        // The reward below the buttons stays above the hand.
        foreach (RectTransform part in endTitle.transform.parent)
            if (part.anchorMin == part.anchorMax) part.anchoredPosition += Vector2.up * 52;
        discardPrompt.transform.localScale = Vector3.one * 1.25f;
        holdRing.FitFinger();
        holdTime = .42f;

        // Tablets have the shape of a computer's screen, and are large enough.
        float edge = cardLayer.rect.width / 2 - Phone.EdgeOf(cardLayer) - 14, size = Mathf.Min(1.35f, (edge - 345) / 270);
        if (size < 1.1f) return;
        sideSize = size;
        hoverScale = 1.15f;
        pileScale *= size;
        void Put(Component part, float x, float y, float scale) {
            var rect = (RectTransform)part.transform;
            rect.anchoredPosition = new Vector2(x, y);
            rect.localScale = Vector3.one * scale;
        }

        // The left side. The details cover it while they are open, as large as they fit.
        float left = -edge + 135 * size;
        opponent.life.Place(new Vector2(left, 392 - 42 * size), size);
        player.life.Place(new Vector2(left, -392 + 42 * size), size);
        // What happens is said in large letters, so its panel is higher.
        const float Higher = 56;
        var turn = (RectTransform)turnTitle.transform.parent;
        turn.sizeDelta += new Vector2(0, Higher);
        foreach (RectTransform part in turn) if (Mathf.Abs(part.anchoredPosition.y) > 20) part.anchoredPosition += new Vector2(0, Mathf.Sign(part.anchoredPosition.y) * Higher / 2);
        Put(turn, left, 380 - 84 * size - (85 + Higher / 2) * size, size);
        message.rectTransform.sizeDelta = new Vector2(250, 124);
        message.fontSize = 22;
        Phone.Fit(message, 16);
        // The details of a card cover all of that. They end above the hand, and before the champions.
        var room = new Vector2(Mathf.Min(620, edge - 228), 654);
        details.BecomeLarge(room);
        Put(details, -edge + room.x / 2, 388 - room.y / 2, 1);
        details.transform.SetSiblingIndex(holdRing.transform.GetSiblingIndex());

        // The right side, from the top to the bottom.
        float deck = edge - 4 - 50 * size, discard = deck - 114 * size, button = Mathf.Min(size, 1.25f);
        Put(restart, edge - 65 * button, 392 - 21 * button, button);
        Put(leave, edge - 209 * button, 392 - 21 * button, button);
        void Piles(Side side, float y) {
            Put(side.deck, deck, y, size);
            Put(side.discard, discard, y, size);
            Put(side.deckCount, deck, y + 92 * size, size);
            Put(side.discardCount, discard, y + 92 * size, size);
        }
        Piles(opponent, 209);
        Put(endTurn, edge - 63 * size, 33, size);
        Put(battle, edge - 197 * size, 33, size);
        Put(clock, edge - 130 * size, 33 - 42 * size, size);
        Piles(player, 33 - 163 * size);

        // Their names stay above the edge of the screen.
        player.hand.anchoredPosition += new Vector2(0, 20);
        // Cards in the hand are easier to hit when they lie further apart.
        player.hand.sizeDelta = new Vector2(Mathf.Max(player.hand.sizeDelta.x, 2 * (edge - 270 * size - 60)), player.hand.sizeDelta.y);
    }

    // A tap on a card that can't do anything right now shows its details, without having to hold it.
    bool LookAt(CardMotion view) {
        if (!Phone.On || selected || MustDrop || IsHiddenCard(view.Card)) return false;
        if (PlayerCanAct && !InBattle && Match.Human.Hand.Contains(view.Card)) return false;
        if (PlayerCanAct && InBattle && AttackerOf(view) is { } mine && Match.CanAttackWith(mine)) return false;
        if (view.Card != closed) Inspect(view.Card);
        return true;
    }

    // A card that is chosen is still small, so its words appear beside the table.
    void ReadChosen() {
        if (Phone.On && !lesson) Inspect(selected ? selected.Card : null);
    }

    // Android's way back: closes what is open, and leaves the match when it is used twice.
    void StepBack() {
        if (pile.IsOpen) pile.Close();
        else if (choice.IsOpen) choice.Cancel();
        else if (selected) { Select(null); Inspect(null); }
        else if (inspected != null) Inspect(null);
        else if (Match.Winner != null || Time.unscaledTime < leaveUntil) OpenMenu();
        else {
            leaveUntil = Time.unscaledTime + 3;
            Say("Go back once more to leave the match.");
        }
    }
}
