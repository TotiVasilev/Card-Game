using System.Linq;

// Decides what the computer opponent attacks and who gets its items. Like MatchState, it knows nothing about the screen.
public static class OpponentBrain {
    // Finds the best attack left this turn. Returns false when every remaining attack would be a bad trade.
    // A null target means attacking the player directly.
    public static bool ChooseAttack(MatchState match, out ChampionInPlay attacker, out ChampionInPlay target) {
        attacker = target = null;
        float best = 0;
        foreach (var candidate in match.Active.Field) {
            if (match.CanAttackPlayer(candidate) && WorthTheRecoil(match, candidate)) {
                attacker = candidate;
                return true;
            }
            foreach (var enemy in match.Inactive.Field) {
                if (!match.CanAttack(candidate, enemy)) continue;
                float score = Score(match, candidate, enemy);
                if (score <= best) continue;
                best = score;
                attacker = candidate;
                target = enemy;
            }
        }
        return attacker != null;
    }

    // Attacks that hurt the attacker itself shouldn't defeat it, unless they win the match.
    static bool WorthTheRecoil(MatchState match, ChampionInPlay attacker) =>
        MatchState.RecoilOf(attacker) < attacker.Health || MatchState.DamageOf(attacker) >= match.Inactive.Life;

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

    // Cards are played in this order: signature items, champions, cards that draw or change the field, other items, other support.
    public static int Order(Card card) => card.Data is EquipmentData item ? (item.signature ? 0 : 3)
        : card.Data is SupportData support ? (support.Target == SupportTarget.None ? 2 : 4) : 1;

    // Finds the best use of a support or field card. Returns false when there is none.
    public static bool ChooseSupport(MatchState match, Card card, out ChampionInPlay target, out Card choice) {
        target = null;
        choice = null;
        if (!match.CanPlaceSupport(card)) return false;
        var support = (SupportData)card.Data;
        var targets = support.Target == SupportTarget.None ? new ChampionInPlay[] { null }
            : match.Active.Field.Concat(match.Inactive.Field).Where(c => match.CanPlaySupport(card, c)).ToArray();
        float best = 0;
        foreach (var candidate in targets)
            foreach (var pick in match.ChoicesFor(card, candidate).DefaultIfEmpty()) {
                float value = support.Value(match, match.Active, candidate, pick);
                if (value <= best) continue;
                best = value;
                target = candidate;
                choice = pick;
            }
        return best > 0;
    }

    static float Score(MatchState match, ChampionInPlay attacker, ChampionInPlay target) {
        // A defeat is worth the whole champion. Damage that does not defeat is worth half of the share it removes.
        float Harm(ChampionInPlay victim, int damage) =>
            victim.Warded ? 0 : Worth(victim) * (damage >= victim.Health ? 1 : .5f * damage / victim.Health);
        // Somebody else may step in front of the target.
        target = match.DefenderOf(attacker, target, out int dealt);
        return Harm(target, dealt) - .9f * Harm(attacker, match.DamageBack(attacker, target));
    }

    // Abilities grow with every form, so evolved champions are worth more than their numbers.
    static float Worth(ChampionInPlay champion) => champion.Attack + champion.Health + (champion.Ability ? 3 * (champion.Level + 1) : 0);
}
