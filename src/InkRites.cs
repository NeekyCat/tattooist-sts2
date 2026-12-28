using MegaCrit.Sts2.Core.Nodes.CommonUi;

namespace Scar;

public sealed class Backstroke() : RuneScript<ReverseRune>(1, CardRarity.Rare, 1, damage: 5, hits: 2)
{
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2);
}

public sealed class GildedGuard() : RuneScript<KintsugiRune>(1, CardRarity.Rare, 1, block: 8)
{
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

public sealed class Unfazed() : InkCard(1, CardType.Power, CardRarity.Rare)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<VulnerablePower>()];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Buff<UnfazedPower>(ctx, 1);
    protected override void OnUpgrade() => AddKeyword(CardKeyword.Innate);
}

public sealed class UnfazedPower : InkPower
{
    public override PowerStackType StackType => PowerStackType.Single;
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<VulnerablePower>()];

    // Keep Vulnerable itself, including its duration and all debuff triggers.
    // Neutralize only its own multiplier for the affected creature.
    internal static void IgnoreVulnerable(VulnerablePower __instance, Creature? target, ref decimal __result)
    {
        if (__result != 1m && target == __instance.Owner && target.HasPower<UnfazedPower>())
            __result = 1m;
    }
}

public sealed class IronCarapace() : InkCard(1, CardType.Power, CardRarity.Rare)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<FrailPower>(), HoverTipFactory.FromPower<PlatingPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<PlatingPower>(6)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Buff<FrailPower>(ctx, 10);
        if (!Self.IsDead) await Buff<PlatingPower>(ctx, DynamicVars["PlatingPower"].IntValue);
    }
    protected override void OnUpgrade() => DynamicVars["PlatingPower"].UpgradeValueBy(2);
}

// Shard is already the internal ID of 硝子片. Keep that card's save identity.
public sealed class InkShard() : InkCard(0, CardType.Attack, CardRarity.Common, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Hit(5)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Attack(ctx, play);
        if (Self.IsDead) return;
        var result = await CardPileCmd.AddGeneratedCardToCombat(CreateClone(), PileType.Discard, Owner, CardPilePosition.Bottom);
        CardCmd.PreviewCardPileAdd(result, 2.2f, CardPreviewStyle.HorizontalLayout);
    }
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2);
}

public sealed class ToxicQuills() : InkCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        Hit(7), new CalculationBaseVar(1), new CalculationExtraVar(1),
        new CalculatedHitCountVar("CalculatedHits").WithMultiplier(static (card, _) =>
            card.Owner.Creature.Powers.Where(p => p.TypeForCurrentAmount == PowerType.Debuff).Select(p => p.Id).Distinct().Count())
    ];

    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        int hits = (int)((CalculatedHitCountVar)DynamicVars["CalculatedHits"]).Calculate(play.Target);
        return Attack(ctx, play, hits);
    }
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2);
}

public sealed class FlourishingStrike() : InkCard(1, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    protected override HashSet<CardTag> CanonicalTags => [CardTag.Strike];
    protected override IEnumerable<DynamicVar> CanonicalVars => [Hit(10)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => HoverTipFactory.FromEnchantment<Glam>(1);
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Attack(ctx, play);
        if (Self.IsDead) return;
        if (IsUpgraded) await Etch<Glam>(ctx);
        else Engraving.RandomGlam(Owner);
    }
}

public sealed class StoneGaze() : InkCard(3, CardType.Skill, CardRarity.Rare, TargetType.AnyEnemy)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<SlowPower>()];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        if (play.Target is { IsHittable: true } target)
            await PowerCmd.Apply<SlowPower>(ctx, target, 1, Self, this);
    }
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

public sealed class BurntOffering() : InkCard(1, CardType.Skill, CardRarity.Rare)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Engraving.Sacrifice(ctx, Owner, this);
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}
