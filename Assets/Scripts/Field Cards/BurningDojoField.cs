using UnityEngine;

// Every attack of both players does more damage.
[CreateAssetMenu(menuName = "Cards/Field/Burning Dojo")]
public class BurningDojoField : FieldData {
    [Tooltip("Damage on top.")]
    public int damage = 2;
    public override int EveryAttackDamage => damage;
}
