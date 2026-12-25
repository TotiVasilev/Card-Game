using UnityEngine;

// Brings a signature item, and champions of one faction become stronger for good with every new form.
[CreateAssetMenu(fileName = "New Time Chamber", menuName = "Cards/Field/Time Chamber")]
public class TimeChamberField : FieldData {
    [Header("Effect")]
    [Min(1)] public int bonus = 2;

    public override void OnPlayed(MatchState match, FieldInPlay field) => match.DrawFor(field, card => card.Data is EquipmentData { signature: true });

    public override void OnEvolved(MatchState match, FieldInPlay field, ChampionInPlay champion, AbilityUse use) {
        if (Includes(champion)) match.Raise(champion, bonus, displayName);
    }

    public override EffectLook Look => EffectLook.FromAbove;
}
