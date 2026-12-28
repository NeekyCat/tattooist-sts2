using MegaCrit.Sts2.Core.Nodes.CommonUi;
using UltimateStrike = MegaCrit.Sts2.Core.Models.Cards.UltimateStrike;

namespace Scar;

public sealed class TwoInks() : InkCard(1, CardType.Skill, CardRarity.Uncommon)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<StrengthPower>(), HoverTipFactory.FromPower<DexterityPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new HpLossVar(3), Ink(1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        if (!await PayHp(ctx, play)) return;
        await Buff<StrengthPower>(ctx, Amount);
        await Buff<DexterityPower>(ctx, Amount);
    }
    protected override void OnUpgrade() => DynamicVars["Ink"].UpgradeValueBy(1);
}

public sealed class FrailWard() : InkCard(1, CardType.Power, CardRarity.Uncommon)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<FrailPower>(), HoverTipFactory.Static(StaticHoverTip.Block)];
    protected override IEnumerable<DynamicVar> CanonicalVars => [Ink(1)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Buff<FrailWardPower>(ctx, Amount);
    protected override void OnUpgrade() => DynamicVars["Ink"].UpgradeValueBy(1);
}

public sealed class BindingCut() : InkCard(1, CardType.Skill, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<WeakPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(1), Ink(1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Draw(ctx);
        if (Self.IsDead) return;
        await Buff<WeakPower>(ctx, 1);
        if (play.Target is { IsHittable: true } enemy) await PowerCmd.Apply<WeakPower>(ctx, enemy, Amount, Self, this);
    }
    protected override void OnUpgrade()
    {
        DynamicVars.Cards.UpgradeValueBy(1);
        DynamicVars["Ink"].UpgradeValueBy(1);
    }
}

public sealed class VeiledStudy() : InkCard(0, CardType.Skill, CardRarity.Uncommon)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<ForbiddenCursePower>(1), HoverTipFactory.FromPower<WeakPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Buff<ForbiddenCursePower>(ctx, 1);
        await Draw(ctx);
    }
    protected override void OnUpgrade() => DynamicVars.Cards.UpgradeValueBy(1);
}

public sealed class SplitShield() : InkCard(1, CardType.Skill, CardRarity.Uncommon)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<FrailPower>()];
    public override bool GainsBlock => true;
    protected override IEnumerable<DynamicVar> CanonicalVars => [Guard(10)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Block(play);
        await Buff<FrailPower>(ctx, 1);
    }
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(4);
}

public sealed class PaleStrike() : InkCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override HashSet<CardTag> CanonicalTags => [CardTag.Strike];
    protected override IEnumerable<DynamicVar> CanonicalVars => [Hit(8)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Attack(ctx, play);
    // The engine already included enchantment replays in playCount. Add exactly
    // one extra play for this card, with its own enchantment and play hooks.
    public override int ModifyCardPlayCount(CardModel card, Creature? target, int playCount) =>
        card == this && Enchantment != null ? playCount + 1 : playCount;
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

public sealed class SharedBlight() : InkCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.AllEnemies)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<WeakPower>(), HoverTipFactory.FromPower<VulnerablePower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars => [Ink(2)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Buff<WeakPower>(ctx, 1);
        await Buff<VulnerablePower>(ctx, 1);
        if (Self.IsDead || Self.CombatState is not { } combat) return;
        await PowerCmd.Apply<WeakPower>(ctx, combat.HittableEnemies, Amount, Self, this);
        await PowerCmd.Apply<VulnerablePower>(ctx, combat.HittableEnemies, Amount, Self, this);
    }
    protected override void OnUpgrade() => DynamicVars["Ink"].UpgradeValueBy(1);
}

public sealed class Runesmith() : InkCard(1, CardType.Skill, CardRarity.Common)
{
    public override bool GainsBlock => true;
    protected override IEnumerable<DynamicVar> CanonicalVars => [Guard(6), new DynamicVar("Choices", 2)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Block(play);
        await Engraving.ChooseRandomOptions(ctx, Owner, this, DynamicVars["Choices"].IntValue);
    }
    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(3);
        DynamicVars["Choices"].UpgradeValueBy(1);
    }
}

public sealed class LostAlphabet() : InkCard(1, CardType.Skill, CardRarity.Rare)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Engraving.Recover(ctx, Owner);
    protected override void OnUpgrade() => RemoveKeyword(CardKeyword.Exhaust);
}

public sealed class BlackStar() : InkCard(2, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<FrailPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars => [Hit(20)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Attack(ctx, play);
        if (!Self.IsDead) await Buff<FrailPower>(ctx, 2);
    }
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(5);
}

public sealed class TwinOath() : InkCard(0, CardType.Skill, CardRarity.Rare)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<WeakPower>(), HoverTipFactory.FromPower<FrailPower>(),
         HoverTipFactory.FromPower<VulnerablePower>(), HoverTipFactory.Static(StaticHoverTip.Energy)];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(2), new EnergyVar(1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Buff<WeakPower>(ctx, 1);
        if (!Self.IsDead) await Buff<FrailPower>(ctx, 1);
        if (!Self.IsDead) await Buff<VulnerablePower>(ctx, 1);
        if (!Self.IsDead) await Draw(ctx);
        if (!Self.IsDead) await PlayerCmd.GainEnergy(DynamicVars.Energy.BaseValue, Owner);
    }
    protected override void OnUpgrade() => DynamicVars.Energy.UpgradeValueBy(1);
}

public sealed class FinalVerse() : InkCard(2, CardType.Skill, CardRarity.Rare)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<StrengthPower>(), HoverTipFactory.FromCard<UltimateStrike>(IsUpgraded)];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(0), new CalculationExtraVar(1),
        new CalculatedVar("CalculatedStrength").WithMultiplier(static (card, _) => Strikes(card).Count())
    ];

    // Use the same tag as Perfected Strike, including Scar's Edge enchantment.
    // Exclude already exhausted cards, permanent deck entries and the current play.
    private static IEnumerable<CardModel> Strikes(CardModel source) =>
        source.Owner.PlayerCombatState!.AllCards.Where(IsStrike);
    private static bool IsStrike(CardModel card) =>
        (card.Pile?.Type is PileType.Hand or PileType.Draw or PileType.Discard) && card.Tags.Contains(CardTag.Strike);

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        int gain = 0;
        foreach (var card in Strikes(this).ToArray())
        {
            if (Self.IsDead) return;
            if (IsStrike(card) && await CardCmd.Exhaust(ctx, card) != null) gain++;
        }
        if (!Self.IsDead && gain > 0) await Buff<StrengthPower>(ctx, gain);

        // Generate after all Strike exhaustion and its triggers, including when
        // there were no Strikes. The new card belongs only to this combat.
        if (Self.IsDead || Self.CombatState is not { } combat) return;
        var strike = combat.CreateCard<UltimateStrike>(Owner);
        if (IsUpgraded) CardCmd.Upgrade(strike, CardPreviewStyle.None);
        await CardPileCmd.AddGeneratedCardToCombat(strike, PileType.Hand, Owner, CardPilePosition.Bottom);
    }
}
