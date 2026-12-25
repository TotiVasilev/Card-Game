using UnityEngine;

// Stands up again the first time it would be defeated.
[CreateAssetMenu(fileName = "New Reboot", menuName = "Cards/Ability/Reboot")]
public class RebootAbility : ChampionAbility {
    public int[] health = { 1, 3, 6 };

    public override int Reboot(ChampionInPlay self) => health[self.Level];

    public override Buff Status(ChampionInPlay self) => self.Rebooted ? default
        : new Buff(displayName, new Sign("", Icon.Reboot), "Stands up again once, with " + health[self.Level] + " health");
}
