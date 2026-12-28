namespace Scar;

public sealed class PrimeScript() : InkCard(1, CardType.Attack, CardRarity.Ancient, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Hit(15), new CardsVar(1)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => HoverTipFactory.FromEnchantment<Spiral>(1);
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Attack(ctx, play);
        if (!Self.IsDead) await Engraving.Select(ctx, Owner, this, ModelDb.Enchantment<Spiral>(), 1, count: DynamicVars.Cards.IntValue);
    }
    protected override void OnUpgrade() => DynamicVars.Cards.UpgradeValueBy(1);
}

public sealed class LiquidForm() : InkCard(2, CardType.Power, CardRarity.Rare)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Ink(1)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<SlipperyPower>(Amount)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Buff<SlipperyPower>(ctx, Amount);
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

public sealed class TripleNeedle() : InkCard(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    // The live discount is applied by InkLedger, so an enchantment gained in hand also qualifies.
    protected override IEnumerable<DynamicVar> CanonicalVars => [Hit(5), new HitCountVar(3)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Attack(ctx, play, DynamicVars.HitCount.IntValue);
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2);
}

public sealed class DoubleVeil() : InkCard(1, CardType.Skill, CardRarity.Common)
{
    public override bool GainsBlock => true;
    protected override IEnumerable<DynamicVar> CanonicalVars => [Guard(6)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Block(play);
    public override int ModifyCardPlayCount(CardModel card, Creature? target, int playCount) =>
        card == this && Enchantment != null ? playCount + 1 : playCount;
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(2);
}

public sealed class FireEtching() : InkCard(1, CardType.Power, CardRarity.Uncommon)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Ink(4)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Buff<FireEtchingPower>(ctx, Amount);
    protected override void OnUpgrade() => DynamicVars["Ink"].UpgradeValueBy(2);
}

public sealed class FireEtchingPower : InkPower
{
    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? cardPlay) =>
        dealer == Owner && props.IsPoweredAttack() && cardSource is { Type: CardType.Attack, Enchantment: not null } ? Amount : 0;
}

public sealed class LostPages() : InkCard(3, CardType.Skill, CardRarity.Rare)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(0), new CalculationExtraVar(1),
        new CalculatedVar("CalculatedCards").WithMultiplier(static (card, _) =>
            card.Owner.PlayerCombatState!.DiscardPile.Cards.Count(CanPlayFromDiscard))
    ];

    private static bool CanPlayFromDiscard(CardModel card) =>
        card.Pile?.Type == PileType.Discard && card.Enchantment != null && !card.Keywords.Contains(CardKeyword.Unplayable);

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var discard = Owner.PlayerCombatState!.DiscardPile;
        // Freeze the list before playing anything. Drawn, exhausted or otherwise
        // displaced cards no longer qualify, nor do cards discarded mid-chain.
        var cards = discard.Cards.Where(c => c.Enchantment != null).ToArray();
        foreach (var card in cards)
        {
            if (Self.IsDead || Self.CombatState?.HittableEnemies.Count == 0) break;
            if (card.Pile != discard || !CanPlayFromDiscard(card)) continue;
            await CardCmd.AutoPlay(ctx, card, null, AutoPlayType.Default);
        }
    }
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

public sealed class SpiteShell() : InkCard(2, CardType.Power, CardRarity.Uncommon)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.Static(StaticHoverTip.Block)];
    protected override IEnumerable<DynamicVar> CanonicalVars => [Ink(3)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Buff<SpiteShellPower>(ctx, Amount);
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

public sealed class SpiteShellPower : InkPower
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.Static(StaticHoverTip.Block)];
    public override async Task AfterPowerAmountChanged(PlayerChoiceContext ctx, PowerModel power, decimal amount,
        Creature? applier, CardModel? cardSource)
    {
        if (power.Owner != Owner || Owner.IsDead || !InkLedger.IsDebuffGain(power, amount)) return;
        Flash();
        await CreatureCmd.GainBlock(Owner, Amount, ValueProp.Unpowered, null);
    }
}

public sealed class Starfall() : InkCard(0, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    protected override bool HasEnergyCostX => true;
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        Hit(7), new CalculationBaseVar(0), new CalculationExtraVar(1),
        new CalculatedHitCountVar("CalculatedHits").WithMultiplier(PreviewHits)
    ];

    private static int Hits(CardModel card, int x) => x + (card.Enchantment == null ? 0 : 2);

    private static decimal PreviewHits(CardModel card, Creature? target) =>
        Hits(card, (int)PreviewEnergyX(card, target));

    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var count = Hits(this, ResolveEnergyXValue());
        return count > 0 ? Attack(ctx, play, count) : Task.CompletedTask;
    }
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

public sealed class Shatterproof() : InkCard(2, CardType.Skill, CardRarity.Uncommon)
{
    public override bool GainsBlock => true;
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<FrailPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(0), new CalculationExtraVar(10),
        new FrailBlock().WithMultiplier(static (card, _) => card.Owner.Creature.GetPowerAmount<FrailPower>())
    ];

    private sealed class FrailBlock() : CalculatedBlockVar(ValueProp.Move)
    {
        public override void UpdateCardPreview(CardModel card, CardPreviewMode previewMode, Creature? target, bool runGlobalHooks)
        {
            // No block command runs at zero Frail, even with Dexterity or Nimble.
            if (Calculate(target) <= 0) PreviewValue = 0;
            else base.UpdateCardPreview(card, previewMode, target, runGlobalHooks);
        }
    }

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var block = DynamicVars.CalculatedBlock.Calculate(null);
        if (block > 0) await CreatureCmd.GainBlock(Self, block, ValueProp.Move, play);
    }
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}
