using UnityEngine;

// Winning a fight heals the winner and costs the other player life.
[CreateAssetMenu(fileName = "New Tournament", menuName = "Cards/Field/Tournament")]
public class TournamentField : FieldData {
    [Header("Effect")]
    [Min(0)] public int healing = 4;
    [Min(0)] public int lifeLost = 2;

    public override void OnDefeated(MatchState match, FieldInPlay field, ChampionInPlay fallen, ChampionInPlay killer, AbilityUse use) {
        if (killer == null || killer.Card.Owner != field.Owner || fallen.Card.Owner == field.Owner || !Includes(killer)) return;
        if (MatchState.IsInPlay(killer)) match.Heal(killer, healing);
        match.DamagePlayer(field.Owner.Enemy, lifeLost, use);
    }
}
