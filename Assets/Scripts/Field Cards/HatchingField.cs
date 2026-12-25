using UnityEngine;

// Its owner draws when it is played and when a champion of one faction evolves.
[CreateAssetMenu(fileName = "New Hatching", menuName = "Cards/Field/Hatching")]
public class HatchingField : FieldData {
    [Header("Effect")]
    [Min(1)] public int cards = 1;

    public override void OnPlayed(MatchState match, FieldInPlay field) => match.DrawFor(field, cards);

    public override void OnEvolved(MatchState match, FieldInPlay field, ChampionInPlay champion, AbilityUse use) {
        if (Includes(champion)) match.DrawFor(field, cards, use);
    }
}
