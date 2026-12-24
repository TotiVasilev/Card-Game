using UnityEngine;

// Counts the turns of both players. When the time is up, champions of one faction are much stronger until that turn ends.
[CreateAssetMenu(fileName = "New Timed Attack", menuName = "Cards/Field/Timed Attack")]
public class TimedAttackField : FieldData {
    [Header("Effect")]
    [Min(2)] public int everyTurns = 3;
    public int attack = 5;

    int TurnsLeft(FieldInPlay field) => everyTurns - field.Turns % everyTurns;
    bool IsTime(FieldInPlay field) => field.Turns > 0 && field.Turns % everyTurns == 0;

    public override int AttackBonus(FieldInPlay field, ChampionInPlay champion) => IsTime(field) && Includes(champion) ? attack : 0;

    public override void OnTurnStart(MatchState match, FieldInPlay field) {
        field.Turns++;
        if (!IsTime(field)) return;
        foreach (var champion in field.Owner.Field)
            if (Includes(champion)) match.Report(champion, EffectKind.Attack, attack);
    }

    public override string Counter(FieldInPlay field) => IsTime(field) ? null : TurnsLeft(field).ToString();
    public override float Heat(FieldInPlay field) => IsTime(field) ? 1 : (float)(field.Turns % everyTurns) / everyTurns * .7f;
    public override string Status(FieldInPlay field) => IsTime(field) ? "It is up: +" + attack + " attack this turn"
        : TurnsLeft(field) == 1 ? "Rises next turn" : "Rises in " + TurnsLeft(field) + " turns";
}
