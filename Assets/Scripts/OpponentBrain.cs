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
                int damage = MatchState.DamageOf(candidate);
                bool certain = match.Inactive.Field.Count == 0 || damage >= match.Inactive.Life;
                // It could also fight one of the champions it gets past.
                float score = LifeWorth * damage / match.Inactive.Life;
                if (certain || score > best) {
                    best = score;
                    attacker = candidate;
                    target = null;
                }
                if (certain) return true;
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

    const float IllusionWorth = 8;

    // What the last bit of the other player's life is worth, compared to the champions in Score.
    const float LifeWorth = 45;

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
            .OrderByDescending(c => c.Signature ? 2 : c.Data.isTroop ? 0 : 1)
            .FirstOrDefault();
    }

    // Cards are played in this order: signature items, champions, troops, cards that draw or change the field, other items, other support.
    public static int Order(Card card) => card.Data is EquipmentData item ? (item.signature ? 0 : 4)
        : card.Data is SupportData support ? (support.Target == SupportTarget.None ? 3 : 5) : ((ChampionData)card.Data).isTroop ? 2 : 1;

    // The card to trade for a new one once nothing else can be played: one without any use in sight, or null.
    public static Card ChooseDiscard(MatchState match) {
        var me = match.Active;
        var useless = me.Hand.Where(match.CanDiscard).Where(c => Useless(me, c)).OrderBy(c => c.Data is FieldData ? 0 : 1).FirstOrDefault();
        if (useless != null || match.TradeCost > 0 || me.Hand.Count < 2) return useless;
        // Trading for free can also lift everyone who attacks this turn. A plain item is the smallest loss.
        bool lifts = me.Field.Exists(c => c.Ability && c.Level == 2 && c.Ability.FreeTrades(c) > 0) && me.Field.Exists(c => c.Ready);
        return lifts ? me.Hand.FirstOrDefault(c => match.CanDiscard(c) && c.Data is EquipmentData { signature: false }) : null;
    }

    // The card the active player can best do without when the hand is too large.
    public static Card ChooseDrop(MatchState match) {
        var me = match.Active;
        // What somebody needs to evolve is kept as long as possible, and champions too.
        int Worth(Card card) => Useless(me, card) ? 0
            : card.Data is EquipmentData item ? (item.signature ? 100 : 10 + item.attackBonus + item.defenseBonus)
            : card.Data is ChampionData fighter ? (fighter.isTroop ? 20 : 90) : 30;
        return me.Hand.OrderBy(Worth).First();
    }

    // Whether there is no use for the card in sight.
    static bool Useless(PlayerState me, Card card) {
        if (card.Data is FieldData) return me.FieldCard != null;
        if (!(card.Data is EquipmentData item)) return false;
        var waiting = me.Hand.Select(c => c.Data).OfType<ChampionData>().ToList();
        int room = me.Field.Sum(c => c.Data.ItemSlots - c.Equipment.Count) + waiting.Sum(c => c.ItemSlots);
        if (!item.signature) return room <= 0;
        return !waiting.Exists(c => c.championId == item.requiredChampionId)
            && !me.Field.Exists(c => c.Data.championId == item.requiredChampionId && !c.Signature && c.Equipment.Count < c.Data.ItemSlots);
    }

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
        // One that stands up again has only lost its spare life.
        float Harm(ChampionInPlay victim, int damage) {
            damage -= victim.Shield;
            return victim.Warded || damage <= 0 ? 0
                : Worth(victim) * (damage < victim.Health ? .5f * damage / victim.Health : victim.WillReboot ? .6f : 1);
        }
        // Somebody else may step in front of the target.
        target = match.DefenderOf(attacker, target, out int dealt);
        int taken = match.DamageBack(attacker, target) + MatchState.Reflected(target);
        float spread = MatchState.SplashTargets(attacker, target).Sum(c => Harm(c, attacker.Ability.Splash(attacker)));
        float burned = LifeWorth * MatchState.BurnsThrough(attacker, target, dealt) / match.Inactive.Life;
        if (MatchState.Finishes(attacker, target, dealt)) dealt = target.Health + target.Shield;
        // Only an illusion is hit, and somebody has to get rid of it. The weakest attack is the best for that.
        if (MatchState.IllusionFor(target) != null) return IllusionWorth / (1 + .1f * MatchState.DamageOf(attacker)) - .9f * Harm(attacker, taken);
        return spread + burned + Harm(target, dealt) + Poisoning(attacker, target, dealt) - .9f * (Harm(attacker, taken) + Poisoning(target, attacker, taken));
    }

    // Poison will take some turns of health from a victim that survives the hit.
    static float Poisoning(ChampionInPlay source, ChampionInPlay victim, int damage) =>
        !source.Ability || victim.Warded || damage <= victim.Shield || victim.FallsTo(damage) ? 0 : 2 * System.Math.Max(0, source.Ability.Poison(source) - victim.Poison);

    // Abilities grow with every form, so evolved champions are worth more than their numbers.
    static float Worth(ChampionInPlay champion) => champion.Attack + champion.Health + (champion.Ability ? 3 * (champion.Level + 1) : 0);
}
