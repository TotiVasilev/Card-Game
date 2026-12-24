using UnityEngine;

// Its owner draws a card when a champion of one faction wins a fight, once each turn.
[CreateAssetMenu(fileName = "New Trophy", menuName = "Cards/Field/Trophy")]
public class TrophyField : FieldData {
    [Header("Effect")]
    [Min(1)] public int cards = 1;

    public override void OnDefeated(MatchState match, FieldInPlay field, ChampionInPlay fallen, ChampionInPlay killer, AbilityUse use) {
        if (killer == null || killer.Card.Owner != field.Owner || !Includes(killer) || field.UsesThisTurn > 0) return;
        for (int i = 0; i < cards; i++) {
            var card = field.Owner.Draw();
            if (card != null) use.Drawn.Add(card);
        }
        if (use.Drawn.Count > 0) field.UsesThisTurn++;
    }

    public override string Status(FieldInPlay field) => field.UsesThisTurn > 0 ? "Already used this turn" : "Ready";
}
