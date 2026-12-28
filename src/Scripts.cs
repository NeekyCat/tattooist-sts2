namespace Scar;

// Each lesson grants a regular enchantment on the chosen combat copy.
public abstract class RuneScript<T>(int cost, CardRarity rarity, int strength,
    int damage = 0, int block = 0, TargetType target = TargetType.AnyEnemy, int hits = 1)
    : InkCard(cost, damage > 0 ? CardType.Attack : CardType.Skill, rarity, damage > 0 ? target : TargetType.Self) where T : EnchantmentModel
{
    protected virtual bool Cantrip => false;
    public override bool GainsBlock => block > 0;
    protected override IEnumerable<DynamicVar> CanonicalVars
    {
        get
        {
            yield return Ink(strength);
            if (damage > 0) yield return Hit(damage);
            if (hits > 1) yield return new HitCountVar(hits);
            if (block > 0) yield return Guard(block);
            if (Cantrip) yield return new CardsVar(1);
        }
    }
    protected override IEnumerable<IHoverTip> ExtraHoverTips => HoverTipFactory.FromEnchantment<T>(Amount);
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        if (damage > 0) await Attack(ctx, play, hits > 1 ? DynamicVars.HitCount.IntValue : 1);
        if (Self.IsDead) return;
        if (block > 0) await Block(play);
        await Etch<T>(ctx, Amount);
        if (Cantrip) await Draw(ctx);
    }
}

public sealed class DexterScript() : RuneScript<GraceRune>(1, CardRarity.Uncommon, 1, block: 7)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(3);
        DynamicVars["Ink"].UpgradeValueBy(1);
    }
}

public sealed class MightScript() : RuneScript<MightRune>(1, CardRarity.Uncommon, 1, damage: 10)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3);
        DynamicVars["Ink"].UpgradeValueBy(1);
    }
}

public sealed class RiftScript() : InkCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Hit(9)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        HoverTipFactory.FromEnchantment<Inky>(1).Concat(HoverTipFactory.FromEnchantment<PollutionRune>(1));
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Attack(ctx, play);
        if (!Self.IsDead)
            await Engraving.Select(ctx, Owner, this, ModelDb.Enchantment<Inky>(), 1, other: ModelDb.Enchantment<PollutionRune>());
    }
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(4);
}

public sealed class DuskScript() : InkCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Hit(7), Ink(3)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<CollapsePower>(Amount)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Attack(ctx, play);
        if (!Self.IsDead && play.Target is { IsHittable:true } enemy)
            await PowerCmd.Apply<CollapsePower>(ctx, enemy, Amount, Self, this);
    }
    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3);
        DynamicVars["Ink"].UpgradeValueBy(1);
    }
}

public sealed class EdgeScript() : RuneScript<EdgeRune>(1, CardRarity.Uncommon, 1, damage: 9)
{
    protected override HashSet<CardTag> CanonicalTags => [CardTag.Strike];
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

public sealed class GuardScript() : RuneScript<GuardRune>(0, CardRarity.Uncommon, 1)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override void OnUpgrade() => DynamicVars.Cards.UpgradeValueBy(1);
    protected override bool Cantrip => true;
}

public sealed class InkSpear() : InkCard(3, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Hit(25)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<WeakPower>()];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Attack(ctx, play);
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(6);
}

public sealed class BurdenScript() : RuneScript<BurdenRune>(1, CardRarity.Uncommon, 1, damage: 7, target: TargetType.AllEnemies)
{
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(1);
}

public sealed class MirrorScript() : RuneScript<MirrorRune>(1, CardRarity.Uncommon, 1)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

public sealed class MemoryScript() : RuneScript<Steady>(1, CardRarity.Uncommon, 1)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

public sealed class FeatherScript() : RuneScript<FeatherRune>(1, CardRarity.Uncommon, 1)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

public sealed class SparkScript() : InkCard(1, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Hit(10), Ink(1)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<WeakPower>(), HoverTipFactory.FromPower<VulnerablePower>(),
         .. HoverTipFactory.FromEnchantment<SparkRune>(1)];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Attack(ctx, play);
        if (Self.IsDead) return;
        if (play.Target is { IsHittable: true } target)
        {
            await PowerCmd.Apply<WeakPower>(ctx, target, Amount, Self, this);
            if (target.IsHittable) await PowerCmd.Apply<VulnerablePower>(ctx, target, Amount, Self, this);
        }
        if (!Self.IsDead) await Etch<SparkRune>(ctx);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2);
        DynamicVars["Ink"].UpgradeValueBy(1);
    }
}

public sealed class HeartScript() : RuneScript<HeartRune>(1, CardRarity.Rare, 1)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

public sealed class TitanScript() : RuneScript<TitanRune>(1, CardRarity.Rare, 1)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}
