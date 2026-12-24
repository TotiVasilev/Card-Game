using UnityEngine;

// Every fight between champions is harder for both of them.
[CreateAssetMenu(fileName = "New Fight Damage", menuName = "Cards/Field/Fight Damage")]
public class FightDamageField : FieldData {
    [Header("Effect")]
    public int damage = 2;

    public override int FightDamage => damage;
}
