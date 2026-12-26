using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// The first match of a new player: a real match with cards in a fixed order. In the first two turns a guide says what to
// do, and only that is possible. After that the player finishes the match alone.
public partial class PrototypeGame {
    const int LessonLife = 15;

    Coach coach;
    bool lesson;
    // What the player may do right now. Null allows everything.
    Func<MoveKind, Card, ChampionInPlay, bool> allowed;
    // The opponent only does this much in its first turn.
    bool opponentWaits;

    void StartTutorial() {
        online = null;
        lesson = true;
        playerDeck = DeckList.Get.decks[0];
        opponentDeck = DeckList.Get.decks[1];
        menu.Close();
        NewGame();
    }

    // The first cards of a deck in the order in which they are drawn, and then the rest in any order.
    static List<CardData> Arrange(DeckData deck, params string[] first) {
        var top = first.Select(n => deck.cards.Find(c => c.name == n)).Where(c => c).ToList();
        var random = new System.Random();
        return top.Concat(deck.cards.Except(top).OrderBy(c => random.Next())).ToList();
    }

    MatchState NewLesson() {
        var mine = Arrange(playerDeck, "Arthur", "Excallibur", "Royal Archer", "Battle Cry", "Longsword", "Camelot");
        var match = MatchState.Arranged(mine, Arrange(opponentDeck, "Junk Picker"));
        match.Human.Life = match.Opponent.Life = LessonLife;
        opponentWaits = true;
        return match;
    }

    // Stops the guide, for leaving the match and for its end.
    void EndLessons() {
        allowed = null;
        opponentWaits = false;
        if (coach) coach.Stop();
    }

    // True when the player may do this. Otherwise they are reminded of what to do.
    bool MayDo(MoveKind kind, Card card, ChampionInPlay target = null) {
        if (allowed == null || allowed(kind, card, target)) return true;
        Refuse("Follow the golden frames first.");
        return false;
    }

    IEnumerator Teach() {
        if (!coach) {
            coach = Coach.Create(cardLayer.parent, false, "Skip tutorial", () => { Collection.Mine.Learn(false); OpenMenu(); });
            Phone.Enlarge((RectTransform)coach.transform, 1.25f);
            // Below the panels that cover the table.
            coach.transform.SetSiblingIndex(details.transform.GetSiblingIndex());
        }
        bool Nothing(MoveKind kind, Card card, ChampionInPlay target) => false;
        Card Mine(string name) => Match.Human.Hand.Concat(Match.Human.Field.Select(c => c.Card)).FirstOrDefault(c => c.Data.name == name);
        RectTransform View(Card card) => card != null && views.TryGetValue(card, out var view) ? view.Rect : null;
        ChampionInPlay Standing(string name) => Match.Human.Field.Find(c => c.Card.Data.name == name);
        RectTransform InPlay(string name) => Standing(name) is { } champion ? SlotOf(champion) : null;
        RectTransform Of(Component part) => (RectTransform)part.transform;

        IEnumerator Tell(string title, string words, params RectTransform[] spots) {
            allowed = Nothing;
            yield return coach.Show(new Coach.Step { Title = title, Words = words, Spots = spots }, spots.Length > 0 ? "Next" : "Let's go");
        }
        // Waits until the player has done something, and until the table is quiet again.
        IEnumerator Ask(string title, string words, Func<MoveKind, Card, ChampionInPlay, bool> may, Func<bool> done, params RectTransform[] spots) {
            while (!PlayerIsAsked) yield return null;
            allowed = may;
            yield return coach.Show(new Coach.Step { Title = title, Words = words, Spots = spots, Done = done });
            allowed = Nothing;
            yield return new WaitForSeconds(.6f);
            while (Match.Active == Match.Human && !PlayerIsAsked && Match.Winner == null) yield return null;
        }

        allowed = Nothing;
        while (!PlayerIsAsked) yield return null;
        yield return new WaitForSeconds(.4f);

        // The first turn.
        yield return Tell("Welcome", "This is a short match to learn the game. You win when your opponent's life is at 0. A normal match starts with 30, today it's " + LessonLife + ".", opponent.life.Rect, player.life.Rect);
        yield return Tell("Your turn", "You draw a card every turn, and then you have 3 actions. Every card you play costs one of them.", actionPips.Select(p => p.rectTransform).ToArray());
        var arthur = Mine("Arthur");
        yield return Ask("Read a card", "Hold the left mouse button on Arthur until the circle is full. That works with every card, everywhere in the game.", Nothing, () => inspected == arthur, View(arthur));
        yield return Tell("Attack and defense", "The red number is how hard Arthur hits. The blue one is how much he can take. Arthur also has an ability, and it grows when he evolves.", Of(details));
        Inspect(null);
        yield return Ask("Play a champion", "Drag Arthur onto your side of the table. You can also click him, and then click the table.", (kind, card, target) => kind == MoveKind.Deploy && card == arthur,
            () => Standing("Arthur") != null, View(arthur), player.slots[0], player.slots[1], player.slots[2], player.slots[3]);
        var sword = Mine("Excallibur");
        yield return Ask("Evolve him", "Excalibur is Arthur's signature item. Every champion has one, and with it they evolve. Drag it onto Arthur.",
            (kind, card, target) => kind == MoveKind.Equip && card == sword && target == Standing("Arthur"), () => Standing("Arthur")?.Signature != null, View(sword), InPlay("Arthur"));
        yield return Tell("Prince Arthur", "He is stronger now, and so is his ability. With any second item he reaches his final form.", InPlay("Arthur"));
        var archer = Mine("Royal Archer");
        yield return Ask("Troops", "Troops never evolve, but they fight like champions. Play the Royal Archer with your last action.", (kind, card, target) => kind == MoveKind.Deploy && card == archer,
            () => Standing("Royal Archer") != null, View(archer), player.slots[0], player.slots[1], player.slots[2], player.slots[3]);
        yield return Ask("End your turn", "Whoever was just played can only attack from your next turn on. You have no actions left, so end your turn.", (kind, card, target) => kind == MoveKind.EndTurn,
            () => Match.Active == Match.Opponent, Of(endTurn));

        // The second turn.
        while (Match.Active != Match.Human || !PlayerIsAsked) yield return null;
        opponentWaits = false;
        yield return new WaitForSeconds(.4f);
        var enemy = Match.Opponent.Field.FirstOrDefault();
        yield return Tell("The opponent", "They have played a troop of their own. It protects them: as long as somebody stands there, you can't attack the player.", enemy != null ? SlotOf(enemy) : null);
        var cry = Mine("Battle Cry");
        yield return Ask("Support cards", "Support cards have one strong effect. Hold it to read what it does. Then drag Battle Cry onto the Royal Archer.",
            (kind, card, target) => kind == MoveKind.Support && card == cry && target == Standing("Royal Archer"), () => !Match.Human.Hand.Contains(cry), View(cry), InPlay("Royal Archer"));
        yield return Ask("Into battle", "Time to fight. After this you can't play cards until your next turn, so play what you need first.", (kind, card, target) => kind == MoveKind.Battle, () => InBattle, Of(battle));
        enemy = Match.Opponent.Field.FirstOrDefault();
        if (enemy != null)
            yield return Ask("Attack", "Drag from Arthur to the enemy troop. The arrow shows what will happen. Both sides hit each other, so watch Arthur's blue number.",
                (kind, card, target) => kind == MoveKind.Attack && card == arthur && target != null, () => !Match.Opponent.Field.Contains(enemy) || Standing("Arthur")?.AttacksLeft == 0, InPlay("Arthur"), SlotOf(enemy));
        if (Match.Opponent.Field.Count == 0 && Standing("Royal Archer") is { AttacksLeft: > 0 }) {
            int life = Match.Opponent.Life;
            yield return Ask("The way is free", "Nobody protects your opponent now. Drag from the Royal Archer to their life.", (kind, card, target) => kind == MoveKind.Attack && target == null,
                () => Match.Opponent.Life < life, InPlay("Royal Archer"), opponent.life.Rect);
        }
        yield return Ask("Well done", "That's a whole turn: draw, play cards, fight. End your turn.", (kind, card, target) => kind == MoveKind.EndTurn, () => Match.Active == Match.Opponent, Of(endTurn));

        // The rest is up to the player.
        allowed = null;
        while (Match.Active != Match.Human || !PlayerIsAsked) yield return null;
        yield return new WaitForSeconds(.3f);
        yield return Tell("Two more things", "Field cards like Camelot stay on your side and help in every turn. And when you don't need a card, drag it to your discard pile to trade it for a new one. That costs an action.",
            player.fieldSlot, player.discard);
        yield return Tell("Now it's yours", "Give Arthur a second item for his final form, or play a new champion. Finish the match!");
        allowed = null;
    }
}
