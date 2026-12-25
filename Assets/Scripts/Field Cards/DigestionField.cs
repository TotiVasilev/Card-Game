using System.Linq;
using UnityEngine;

// Champions of one faction become stronger for good whenever an enemy champion is defeated.
[CreateAssetMenu(fileName = "New Digestion", menuName = "Cards/Field/Digestion")]
public class DigestionField : FieldData {
    [Header("Effect")]
    [Min(1)] public int bonus = 1;

    public override void OnDefeated(MatchState match, FieldInPlay field, ChampionInPlay fallen, ChampionInPlay killer, AbilityUse use) {
        if (fallen.Card.Owner == field.Owner) return;
        foreach (var champion in field.Owner.Field.ToList())
            if (Includes(champion)) match.Raise(champion, bonus, displayName);
    }
}
