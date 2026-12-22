// Decides what the computer opponent attacks. Like MatchState, it knows nothing about the screen.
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

    static float Score(ChampionInPlay attacker, ChampionInPlay target) {
        // A defeat is worth the whole champion. Damage that does not defeat is worth half of the share it removes.
        float Harm(ChampionInPlay victim, int damage) =>
            Worth(victim) * (damage >= victim.Health ? 1 : .5f * damage / victim.Health);
        return Harm(target, attacker.Attack) - .9f * Harm(attacker, target.Attack);
    }

    static float Worth(ChampionInPlay champion) => champion.Attack + champion.Health;
}
