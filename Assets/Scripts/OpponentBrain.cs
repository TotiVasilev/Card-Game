using System.Linq;

// Decides what the computer opponent attacks and who gets its items. Like MatchState, it knows nothing about the screen.
public static class OpponentBrain {
    // Finds the best attack left this turn. Returns false when every remaining attack would be a bad trade.
    // A null target means attacking the player directly.
    public static bool ChooseAttack(MatchState match, out ChampionInPlay attacker, out ChampionInPlay target) {
        attacker = target = null;
        float best = 0;
        foreach (var candidate in match.Active.Field) {
            if (match.CanAttackPlayer(candidate)) {
                attacker = candidate;
                return true;
            }
            foreach (var enemy in match.Inactive.Field) {
                if (!match.CanAttack(candidate, enemy)) continue;
                float score = Score(candidate, enemy);
                if (score <= best) continue;
                best = score;
                attacker = candidate;
                target = enemy;
            }
        }
        return attacker != null;
    }

    // Null when no champion should get the item right now.
    public static ChampionInPlay ChooseItemTarget(MatchState match, Card card) {
        var owner = match.Active;
        // A second universal item would block the signature item, so it waits while that can still be drawn.
        bool SignatureStillComing(ChampionInPlay champion) => !champion.Signature && owner.Hand.Concat(owner.Deck).Any(c =>
            c.Data is EquipmentData item && item.signature && item.requiredChampionId == champion.Data.championId);
        return owner.Field
            .Where(c => match.CanEquip(card, c) && (((EquipmentData)card.Data).signature || c.Universals.Count == 0 || !SignatureStillComing(c)))
            .OrderByDescending(c => c.Signature ? 1 : 0)
            .FirstOrDefault();
    }

    static float Score(ChampionInPlay attacker, ChampionInPlay target) {
        // A defeat is worth the whole champion. Damage that does not defeat is worth half of the share it removes.
        float Harm(ChampionInPlay victim, int damage) =>
            Worth(victim) * (damage >= victim.Health ? 1 : .5f * damage / victim.Health);
        return Harm(target, attacker.Attack) - .9f * Harm(attacker, target.Attack);
    }

    static float Worth(ChampionInPlay champion) => champion.Attack + champion.Health;
}
