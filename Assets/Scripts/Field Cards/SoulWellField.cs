using System.Linq;
using UnityEngine;

// When a champion of one faction falls, its owner draws and the others are healed.
[CreateAssetMenu(fileName = "New Soul Well", menuName = "Cards/Field/Soul Well")]
public class SoulWellField : FieldData {
    [Header("Effect")]
    [Min(0)] public int cards = 1;
    public int healing = 2;

    public override void OnDefeated(MatchState match, FieldInPlay field, ChampionInPlay fallen, ChampionInPlay killer, AbilityUse use) {
        if (fallen.Card.Owner != field.Owner || !Includes(fallen)) return;
        match.DrawFor(field, cards, use);
        foreach (var champion in field.Owner.Field.Where(Includes)) match.Heal(champion, healing);
    }
}
