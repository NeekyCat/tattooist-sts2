using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Enchantments;

namespace Scar;

public abstract class Rune : CustomEnchantmentModel
{
    protected override string CustomIconPath => $"res://Scar/images/{GetType().Name}.png";
    protected override IEnumerable<IHoverTip> ExtraHoverTips => this switch
    {
        GraceRune => [HoverTipFactory.FromPower<DexterityPower>()],
        MightRune => [HoverTipFactory.FromPower<StrengthPower>()],
        PollutionRune => [HoverTipFactory.FromPower<VulnerablePower>()],
        ReverseRune => [HoverTipFactory.FromPower<WeakPower>()],
        KintsugiRune => [HoverTipFactory.FromPower<FrailPower>(), HoverTipFactory.Static(StaticHoverTip.Block)],
        EdgeRune => [HoverTipFactory.FromCard<NeedleStrike>()],
        GuardRune => [HoverTipFactory.FromCard<Defend>(), HoverTipFactory.Static(StaticHoverTip.Block)],
        SparkRune => [HoverTipFactory.Static(StaticHoverTip.Fatal), HoverTipFactory.Static(StaticHoverTip.Energy)],
        HeartRune => [HoverTipFactory.Static(StaticHoverTip.Fatal)],
        _ => []
    };

    public override bool HasExtraCardText => true;
    protected int Factor => OverpaintPower.MultiplierFor(this);
    public override bool CanEnchant(CardModel card) => Engraving.Blank(card) && base.CanEnchant(card);
}

public abstract class FirstUseRune : Rune
{
    public override bool ShowAmount => true;
    public sealed override async Task OnPlay(PlayerChoiceContext ctx, CardPlay? play)
    {
        if (Status == EnchantmentStatus.Disabled || Card.Owner.Creature.IsDead) return;
        // Native status both prevents a second activation and notifies the UI.
        Status = EnchantmentStatus.Disabled;
        await Activate(ctx, Card.Owner.Creature, Amount * Factor);
    }
    protected abstract Task Activate(PlayerChoiceContext ctx, Creature owner, int amount);
}

public sealed class GraceRune : FirstUseRune
{
    protected override Task Activate(PlayerChoiceContext ctx, Creature owner, int amount) =>
        PowerCmd.Apply<DexterityPower>(ctx, owner, amount, owner, Card);
}

public sealed class MightRune : FirstUseRune
{
    protected override Task Activate(PlayerChoiceContext ctx, Creature owner, int amount) =>
        PowerCmd.Apply<StrengthPower>(ctx, owner, amount, owner, Card);
}

public sealed class PollutionRune : Rune
{
    public override bool ShowAmount => false;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<VulnerablePower>(1)];
    public override bool CanEnchant(CardModel card) => Engraving.TargetsEnemies(card) && base.CanEnchant(card);
    public override async Task OnPlay(PlayerChoiceContext ctx, CardPlay? play)
    {
        var amount = DynamicVars.Vulnerable.BaseValue * Factor;
        if (Card.TargetType == TargetType.AllEnemies && Card.CombatState is { } combat)
            await PowerCmd.Apply<VulnerablePower>(ctx, combat.HittableEnemies, amount, Card.Owner.Creature, Card);
        else if (Card.TargetType == TargetType.AnyEnemy && play?.Target is { IsHittable: true } target)
            await PowerCmd.Apply<VulnerablePower>(ctx, target, amount, Card.Owner.Creature, Card);
    }
}

public abstract class AttackRune : Rune
{
    public override bool CanEnchantCardType(CardType cardType) => cardType == CardType.Attack;
}

public sealed class EdgeRune : AttackRune
{
    public override bool CanEnchant(CardModel card) => !card.Tags.Contains(CardTag.Strike) && base.CanEnchant(card);
}

public sealed class GuardRune : Rune
{
    public override bool CanEnchant(CardModel card) => card.GainsBlock && !card.Tags.Contains(CardTag.Defend) && base.CanEnchant(card);
}

// Tags are a cached set that may be shared with previews. Project the extra tag
// from the attached enchantment so that clearing it never changes the base model.
internal static class RuneTags
{
    public static void Install()
    {
        var harmony = new Harmony("scar.runes");
        MirrorEffects.Install(harmony);
        ScarDebuffText.Install(harmony);
        ResonantInkPower.Install(harmony);
        harmony.Patch(AccessTools.Method(typeof(VulnerablePower), nameof(VulnerablePower.ModifyDamageMultiplicative)),
            postfix: new HarmonyMethod(typeof(UnfazedPower), nameof(UnfazedPower.IgnoreVulnerable)));
        EnchantmentChanges.Install(harmony);
        harmony.Patch(AccessTools.PropertyGetter(typeof(CardModel), nameof(CardModel.Tags)),
            postfix: new HarmonyMethod(typeof(RuneTags), nameof(Append)));
        harmony.Patch(AccessTools.Method(typeof(WeakPower), nameof(WeakPower.ModifyDamageMultiplicative)),
            postfix: new HarmonyMethod(typeof(ReverseRune), nameof(ReverseRune.Invert)));
        harmony.Patch(AccessTools.Method(typeof(FrailPower), nameof(FrailPower.ModifyBlockMultiplicative)),
            postfix: new HarmonyMethod(typeof(FrailWardPower), nameof(FrailWardPower.Mitigate)));
    }
    public static void Append(CardModel __instance, ref IEnumerable<CardTag> __result)
    {
        if (__instance.Enchantment is EdgeRune) __result = __result.Append(CardTag.Strike);
        else if (__instance.Enchantment is GuardRune) __result = __result.Append(CardTag.Defend);
    }
}

public abstract class LethalRune : AttackRune
{
    public override async Task AfterDamageGiven(PlayerChoiceContext ctx, Creature? dealer, DamageResult result,
        ValueProp props, Creature target, CardModel? cardSource)
    {
        if (cardSource != Card || !result.WasTargetKilled || dealer != Card.Owner.Creature || target.Side == dealer.Side) return;
        await OnKill(ctx, Card.Owner, Factor);
    }
    protected abstract Task OnKill(PlayerChoiceContext ctx, Player player, int factor);
}
public sealed class SparkRune : LethalRune
{
    protected override async Task OnKill(PlayerChoiceContext ctx, Player player, int factor)
    {
        await PlayerCmd.GainEnergy(factor, player);
        await CardPileCmd.Draw(ctx, factor, player);
    }
}
public sealed class HeartRune : LethalRune
{
    public override bool ShowAmount => true;
    protected override Task OnKill(PlayerChoiceContext ctx, Player player, int factor) =>
        CreatureCmd.GainMaxHp(player.Creature, Amount * factor);
}

public sealed class MirrorRune : Rune
{
    public override decimal ModifyPowerAmountGivenMultiplicative(PowerModel power, Creature giver, decimal amount,
        Creature? target, CardModel? cardSource) =>
        Status == EnchantmentStatus.Normal && cardSource == Card && giver == Card.Owner.Creature && power.GetTypeForAmount(amount) == PowerType.Debuff
            ? 2 * Factor : 1;
    public override Task AfterCardPlayed(PlayerChoiceContext ctx, CardPlay play)
    {
        if (play.Card == Card) Status = EnchantmentStatus.Disabled;
        return Task.CompletedTask;
    }
}

public sealed class FeatherRune : Rune
{
    public override bool CanEnchant(CardModel card) => !card.EnergyCost.CostsX && card.EnergyCost.Canonical > 0 && base.CanEnchant(card);
    public override bool TryModifyEnergyCostInCombat(CardModel card, decimal originalCost, out decimal modifiedCost)
    {
        modifiedCost = card == Card ? Math.Max(0, originalCost - Factor) : originalCost;
        return modifiedCost != originalCost;
    }
}

public sealed class BurdenRune : AttackRune
{
    public override bool CanEnchant(CardModel card) =>
        (card.EnergyCost.CostsX || card.EnergyCost.Canonical >= 0) && base.CanEnchant(card);

    public override bool TryModifyEnergyCostInCombat(CardModel card, decimal originalCost, out decimal modifiedCost)
    {
        modifiedCost = card == Card && !card.EnergyCost.CostsX ? originalCost + 1 : originalCost;
        return modifiedCost != originalCost;
    }

    // The enchantment-only multiplier runs before Strength and Mystic Lighter.
    // The combat multiplier runs after all additive bonuses, once per hit.
    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? cardPlay) =>
        cardSource == Card && dealer == Card.Owner.Creature && props.IsPoweredAttack() ? 1m + 0.5m * Factor : 1m;
}

public sealed class TitanRune : AttackRune
{
    public override bool CanEnchant(CardModel card) =>
        (card.EnergyCost.CostsX || card.EnergyCost.Canonical >= 0) && base.CanEnchant(card);

    protected override void OnEnchant()
    {
        // Set only the base. Local modifiers (Enlightenment and Confused)
        // resolve before global cost hooks. X keeps its normal payment and hits.
        if (!Card.EnergyCost.CostsX) Card.EnergyCost.SetCustomBaseCost(3);
    }

    public override decimal EnchantDamageMultiplicative(decimal originalDamage, ValueProp props) =>
        props.IsPoweredAttack() ? 3 * Factor : 1;
}

// Invert the native penalty at the point where it would have been applied.
// Other multipliers, additive stats and the game's final rounding stay intact.
public sealed class ReverseRune : AttackRune
{
    public static void Invert(CardModel? cardSource, ref decimal __result)
    {
        // Cancel Weak at its own multiplier, before Reversal can invert it.
        if (cardSource is InkSpear) __result = 1m;
        else if (__result < 1m && cardSource?.Enchantment is ReverseRune rune)
            __result = 1m + (1m - __result) * rune.Factor;
    }
}

public sealed class KintsugiRune : Rune
{
    public override bool CanEnchant(CardModel card) => card.GainsBlock && base.CanEnchant(card);
    internal decimal Invert(decimal multiplier) => 1m + (1m - multiplier) * Factor;
}
