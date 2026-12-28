using BaseLib.Hooks;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Hooks;

namespace Scar;

public sealed class CollapsePower : InkPower
{
    public override PowerType Type => PowerType.Debuff;
    private const ValueProp LossProps = ValueProp.Unblockable | ValueProp.Unpowered;
    private static readonly Color InkBar = new(0x203984ffu);
    private static readonly Color InkLabel = new(0x526ecbffu);
    private int HpLoss => InkLedger.DebuffStacks(Owner);

    // BaseLib discovers forecasts on the creature's own powers. Its right lane
    // accounts for Poison first and colors the label only for the finishing hit.
    public override IEnumerable<HealthBarForecastSegment> GetHealthBarForecastSegments(HealthBarForecastContext context)
    {
        var target = context.Creature;
        if (!IsMutable || Amount <= 0 || target != Owner || target.IsDead ||
            target.HpDisplay != HpDisplay.Normal || target.CombatState == null) return [];
        int loss = PreviewLoss();
        if (loss <= 0) return [];
        return HealthBarForecasts.FromRight(context, InkLabel, InkBar, affectsHpLabel: true)
            .AtSideTurnStart(target.Side, loss).Build();
    }

    // Share the Poison-style damage preview between the tooltip and the HP bar.
    // Resolve actual HP loss from live stacks only when the turn begins.
    internal int PreviewLoss()
    {
        var target = Owner;
        if (target.CombatState is not { } combat) return HpLoss;
        decimal damage = Hook.ModifyDamage(combat.RunState, combat, target, null, NextTickStacks(),
            LossProps, null, null, ModifyDamageHookType.All, CardPreviewMode.None, out _);
        return CreatureCmd.GetDamageResultsPreview(combat.RunState, combat, target, damage,
                LossProps, null, null, DamagePreviewTiming.Poison)
            .Where(result => result.Receiver == target).Sum(result => result.UnblockedDamage);
    }

    // Both powers run in hook order. If Poison resolves first, its stacks will
    // already have fallen by the time Collapse counts the remaining debuffs.
    private static readonly Func<PoisonPower, int>? PoisonTicks =
        AccessTools.PropertyGetter(typeof(PoisonPower), "TriggerCount")?.CreateDelegate<Func<PoisonPower, int>>();

    private int NextTickStacks()
    {
        int total = HpLoss;
        foreach (var power in Owner.Powers)
        {
            if (power == this) break;
            if (power is PoisonPower poison) return total - (PoisonTicks?.Invoke(poison) ?? 1);
        }
        return total;
    }

    public override async Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        // Poison uses the participating creatures, including on extra turns.
        if (!participants.Contains(Owner) || Owner.IsDead || Amount <= 0) return;
        Flash();
        await CreatureCmd.Damage(new ThrowingPlayerChoiceContext(), Owner, HpLoss,
            LossProps, null, null);
        if (Owner.IsAlive && Owner.GetPower<CollapsePower>() == this) await PowerCmd.Decrement(this);
    }
}

public sealed class ForbiddenCursePower : InkPower
{
    public override PowerType Type => PowerType.Debuff;
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<WeakPower>()];

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext ctx, Player player)
    {
        if (Owner.Player != player || Owner.IsDead) return;
        Flash();
        int weak = Amount;
        var owner = Owner;
        await PowerCmd.Remove(this);
        if (!owner.IsDead) await PowerCmd.Apply<WeakPower>(ctx, owner, weak, owner, null);
    }
}
