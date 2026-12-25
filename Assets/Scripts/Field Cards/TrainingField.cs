using System.Linq;
using UnityEngine;

// Champions of one faction that don't fight become stronger for good.
[CreateAssetMenu(fileName = "New Training", menuName = "Cards/Field/Training")]
public class TrainingField : FieldData {
    [Header("Effect")]
    [Tooltip("Attack and defense for everyone who made no attack in the last turn of its owner.")]
    public int bonus = 2;

    public override void OnTurnStart(MatchState match, FieldInPlay field) {
        if (match.Active != field.Owner) return;
        foreach (var champion in field.Owner.Field.ToList())
            if (Includes(champion) && champion.Rested) match.Raise(champion, bonus, displayName);
    }

    public override EffectLook Look => EffectLook.FromAbove;
}
