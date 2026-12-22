using System.Linq;
using UnityEngine;

// At the start of every turn a random champion takes damage, no matter whose it is.
[CreateAssetMenu(fileName = "New Random Damage", menuName = "Cards/Field/Random Damage")]
public class RandomDamageField : FieldData {
    [Header("Effect")]
    public int damage = 2;

    public override void OnTurnStart(MatchState match, FieldInPlay field) {
        var everyone = match.Human.Field.Concat(match.Opponent.Field).ToList();
        if (everyone.Count > 0) match.DealDamage(everyone[match.Random.Next(everyone.Count)], damage);
    }
}
