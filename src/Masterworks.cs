using HarmonyLib;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Hooks;
using BaseLib.Patches.Features;

namespace Scar;

public sealed class ThousandNeedles() : InkCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.RandomEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        Hit(5), new CalculationBaseVar(1), new CalculationExtraVar(1),
        new CalculatedHitCountVar("CalculatedHits").WithMultiplier(static (card, _) => InkLedger.Played(card.Owner))
    ];

    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) =>
        Attack(ctx, play, (int)((CalculatedHitCountVar)DynamicVars["CalculatedHits"]).Calculate(play.Target));
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(1);
}

public sealed class ThornCrown() : InkCard(2, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    private const int Constrict = 3;
    private const int Multiplier = 3;
    public override bool GainsBlock => true;
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(0), new ExtraDamageVar(Multiplier), new CalculationExtraVar(Multiplier),
        new CrownDamage().WithMultiplier(ProjectedStacks), new CrownBlock().WithMultiplier(ProjectedStacks)
    ];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower(ScarDebuffText.CrownPreview.Value, Constrict)];

    private int Stacks => InkLedger.DebuffStacks(Self);

    private static decimal ProjectedStacks(CardModel card, Creature? _target)
    {
        // Preview the incoming stacks through the same modifiers as PowerCmd,
        // without consuming Artifact or triggering debuff reactions.
        var crown = (ThornCrown)card;
        var power = ModelDb.Power<ConstrictPower>();
        var given = Hook.ModifyPowerAmountGiven(card.CombatState!, power, crown.Self, Constrict, crown.Self, card, out _);
        var received = Hook.ModifyPowerAmountReceived(card.CombatState!, power, crown.Self, given, crown.Self, out _);
        return crown.Stacks + (int)received;
    }

    private sealed class CrownBlock() : CalculatedBlockVar(ValueProp.Move)
    {
        public override void UpdateCardPreview(CardModel card, CardPreviewMode previewMode, Creature? target, bool runGlobalHooks)
        {
            if (Calculate(target) <= 0) PreviewValue = 0;
            else base.UpdateCardPreview(card, previewMode, target, runGlobalHooks);
        }
    }

    private sealed class CrownDamage() : CalculatedDamageVar(ValueProp.Move)
    {
        public override void UpdateCardPreview(CardModel card, CardPreviewMode previewMode, Creature? target, bool runGlobalHooks)
        {
            // Without any stacks there is no attack for Strength or Sharp to modify.
            if (Calculate(target) <= 0) PreviewValue = 0;
            else base.UpdateCardPreview(card, previewMode, target, runGlobalHooks);
        }
    }

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Buff<ConstrictPower>(ctx, Constrict);
        // Use one snapshot for both effects, even if attacking changes our powers.
        int value = Stacks * Multiplier;
        if (value <= 0 || Self.IsDead) return;
        await Attack(ctx, play, damage: value);
        if (!Self.IsDead) await CreatureCmd.GainBlock(Self, value, ValueProp.Move, play);
    }
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

// The native description assumes that the applier is always a Strangler.
// Keep the actual native debuff, icon and turn-end behaviour. Only a dedicated
// preview and self-applied stacks need text without the monster condition.
internal static class ScarDebuffText
{
    internal static readonly Lazy<PowerModel> CrownPreview = new(() => ModelDb.Power<ConstrictPower>().ToMutable(0));
    private const string Key = "SCAR-THORN_CROWN.constrict";

    internal static void Install(Harmony harmony)
    {
        harmony.Patch(AccessTools.PropertyGetter(typeof(PowerModel), nameof(PowerModel.Description)),
            postfix: new HarmonyMethod(typeof(ScarDebuffText), nameof(Description)));
        harmony.Patch(AccessTools.PropertyGetter(typeof(PowerModel), "SmartDescription"),
            postfix: new HarmonyMethod(typeof(ScarDebuffText), nameof(CollapseTotal)));
        harmony.Patch(AccessTools.PropertyGetter(typeof(PowerModel), "SmartDescriptionLocKey"),
            postfix: new HarmonyMethod(typeof(ScarDebuffText), nameof(SmartKey)));
    }

    private static bool FromCrown(PowerModel power) => power is ConstrictPower && power.IsMutable &&
        ((CrownPreview.IsValueCreated && power == CrownPreview.Value) ||
         (power.Applier is { } applier && applier == power.Owner && applier.Player != null));

    private static void Description(PowerModel __instance, ref LocString __result)
    {
        if (FromCrown(__instance)) __result = new LocString("powers", Key);
    }

    private static void CollapseTotal(PowerModel __instance, LocString __result)
    {
        if (__instance is CollapsePower { IsMutable: true, Owner: not null } collapse)
            __result.Add("HpLoss", collapse.PreviewLoss());
    }

    private static void SmartKey(PowerModel __instance, ref string __result)
    {
        if (FromCrown(__instance)) __result = Key;
        else if (__instance is VulnerablePower && __instance.IsMutable &&
                 __instance.Owner?.HasPower<UnfazedPower>() == true)
            __result = "SCAR-UNFAZED_POWER.vulnerable";
    }
}

public sealed class SecondWind() : InkCard(1, CardType.Skill, CardRarity.Uncommon)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new EnergyVar(3)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) =>
        InkLedger.Debuffed(Owner) ? PlayerCmd.GainEnergy(DynamicVars.Energy.BaseValue, Owner) : Task.CompletedTask;
    protected override void OnUpgrade() => DynamicVars.Energy.UpgradeValueBy(1);
}

public sealed class TwinKoi() : InkCard(1, CardType.Skill, CardRarity.Rare)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(1)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Buff<EchoPower>(ctx, DynamicVars.Cards.IntValue);
    protected override void OnUpgrade() => DynamicVars.Cards.UpgradeValueBy(1);
}

public sealed class BloodPact() : InkCard(1, CardType.Skill, CardRarity.Uncommon, CustomTargetType.Anyone)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<StrengthPower>()];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        if (play.Target is not { IsDead: false } target) return;
        await CreatureCmd.Damage(ctx, target, 3, ValueProp.Unblockable | ValueProp.Unpowered | ValueProp.Move, this, play);
        if (!target.IsDead) await PowerCmd.Apply<StrengthPower>(ctx, target, 3, Self, this);
    }
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

public sealed class InkWard() : InkCard(1, CardType.Power, CardRarity.Uncommon)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.Static(StaticHoverTip.Block)];
    protected override IEnumerable<DynamicVar> CanonicalVars => [Ink(2)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Buff<InkWardPower>(ctx, Amount);
    protected override void OnUpgrade() => DynamicVars["Ink"].UpgradeValueBy(1);
}

public sealed class PainJournal() : InkCard(2, CardType.Power, CardRarity.Rare)
{
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Buff<PainJournalPower>(ctx, 1);
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

public sealed class ThunderDrum() : InkCard(1, CardType.Power, CardRarity.Uncommon)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Ink(7)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Buff<ThunderDrumPower>(ctx, Amount);
    protected override void OnUpgrade() => DynamicVars["Ink"].UpgradeValueBy(3);
}

public sealed class Overpaint() : InkCard(3, CardType.Power, CardRarity.Rare)
{
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Buff<OverpaintPower>(ctx, 1);
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}
