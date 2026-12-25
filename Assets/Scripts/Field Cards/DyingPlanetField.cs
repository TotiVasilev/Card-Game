using System.Linq;
using UnityEngine;

// Hurts every champion, more with every turn of its owner.
[CreateAssetMenu(fileName = "New Dying Planet", menuName = "Cards/Field/Dying Planet")]
public class DyingPlanetField : FieldData {
    [Header("Effect")]
    [Tooltip("The damage grows by 1 each time until it reaches this.")]
    public int mostDamage = 3;
    [Tooltip("How much less damage its own faction takes on its owner's side.")]
    public int spared = 1;

    int Next(FieldInPlay field) => Mathf.Min(field.Turns + 1, mostDamage);

    public override void OnTurnStart(MatchState match, FieldInPlay field) {
        if (match.Active != field.Owner) return;
        int damage = Next(field);
        field.Turns++;
        foreach (var champion in match.Everyone.ToList()) {
            int hit = damage - (champion.Card.Owner == field.Owner && Includes(champion) ? spared : 0);
            if (hit > 0 && MatchState.IsInPlay(champion)) match.DealDamage(champion, hit);
        }
    }

    public override EffectLook Look => EffectLook.Blast;
    public override string Counter(FieldInPlay field) => Next(field).ToString();
    public override float Heat(FieldInPlay field) => (float)Mathf.Min(field.Turns, mostDamage) / mostDamage;
    public override string Status(FieldInPlay field) => "Deals " + Next(field) + " damage on its owner's next turn";
}
