using System.Runtime.CompilerServices;

namespace Scar;

// BaseLib subscribes this singleton to combat hooks. Each combat creates a new
// PlayerCombatState, so histories cannot leak between players, combats or runs.
public sealed class InkLedger() : CustomSingletonModel(CustomSingletonModel.HookType.Combat)
{
    private sealed class History
    {
        public int Played;
        public bool Debuffed;
    }
    private static readonly ConditionalWeakTable<PlayerCombatState, History> Histories = new();
    private static readonly ConditionalWeakTable<CardPlay, History> Pending = new();
    public static int Played(Player p) => p.PlayerCombatState is { } state ? Histories.GetOrCreateValue(state).Played : 0;
    public static bool Debuffed(Player p) => p.PlayerCombatState is { } state && Histories.GetOrCreateValue(state).Debuffed;
    public static int DebuffStacks(Creature creature) => creature.Powers
        .Where(p => p.TypeForCurrentAmount == PowerType.Debuff).Sum(p => Math.Abs(p.Amount));
    public static bool IsDebuffGain(PowerModel power, decimal change) =>
        power.TypeForCurrentAmount == PowerType.Debuff && (power.Amount > 0 ? change > 0 : power.Amount < 0 && change < 0);

    public override bool TryModifyEnergyCostInCombat(CardModel card, decimal originalCost, out decimal modifiedCost)
    {
        modifiedCost = card is TripleNeedle { Enchantment: not null } ? Math.Max(0, originalCost - 1) : originalCost;
        return modifiedCost != originalCost;
    }

    public override Task BeforeCardPlayed(CardPlay cardPlay)
    {
        if (cardPlay.Player.Character is Tattooist && !MegaCrit.Sts2.Core.TestSupport.TestMode.IsOn)
            BattleMotion.Start(cardPlay);
        // Capture eligibility before any effects resolve, then count completed plays.
        if (cardPlay.Card.Enchantment != null && cardPlay.Player.PlayerCombatState is { } state)
            Pending.AddOrUpdate(cardPlay, Histories.GetOrCreateValue(state));
        return Task.CompletedTask;
    }

    public override Task AfterCardPlayed(PlayerChoiceContext ctx, CardPlay cardPlay)
    {
        if (Pending.TryGetValue(cardPlay, out var history))
        {
            history.Played++;
            Pending.Remove(cardPlay);
        }
        return Task.CompletedTask;
    }

    public override Task AfterPowerAmountChanged(PlayerChoiceContext ctx, PowerModel power, decimal amount,
        Creature? applier, CardModel? cardSource)
    {
        if (power.Owner.Player?.PlayerCombatState is { } state && IsDebuffGain(power, amount))
            Histories.GetOrCreateValue(state).Debuffed = true;
        return Task.CompletedTask;
    }

    public override Task AfterSideTurnEnd(PlayerChoiceContext ctx, CombatSide side, IEnumerable<Creature> participants)
    {
        foreach (var creature in participants)
            if (creature.CombatState is { } combat)
            {
                foreach (var player in combat.Players)
                    if (player.PlayerCombatState is { } state) Histories.GetOrCreateValue(state).Debuffed = false;
                break;
            }
        return Task.CompletedTask;
    }
}

public abstract class InkPower : CustomPowerModel
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string CustomPackedIconPath => $"res://Scar/images/{GetType().Name}.png";
    public override string CustomBigIconPath => CustomPackedIconPath;
}

public sealed class FrailWardPower : InkPower
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<FrailPower>(), HoverTipFactory.Static(StaticHoverTip.Block)];
    // Modify the actual Frail multiplier. An independent multiplier's input
    // would depend on whether the player gained this power before or after Frail.
    public static void Mitigate(Creature target, decimal block, CardModel? cardSource, ref decimal __result)
    {
        if (__result < 1m && cardSource?.Enchantment is KintsugiRune rune)
        {
            __result = rune.Invert(__result);
            return;
        }
        if (block <= 0 || __result >= 1m || target.GetPower<FrailWardPower>() is not { } ward) return;
        __result = Math.Min(1m, __result + ward.Amount / block);
    }
}

public sealed class ApprenticePower : InkPower
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => CardTips.Basics();
    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? cardPlay) =>
        dealer == Owner && props.IsPoweredAttack() && cardSource?.Tags.Contains(CardTag.Strike) == true ? Amount : 0;
    public override decimal ModifyBlockAdditive(Creature target, decimal block, ValueProp props, CardModel? cardSource, CardPlay? cardPlay) =>
        target == Owner && props.IsPoweredCardOrMonsterMoveBlock() && cardSource?.Tags.Contains(CardTag.Defend) == true ? Amount : 0;
}

public sealed class EchoPower : InkPower
{
    public override int ModifyCardPlayCount(CardModel card, Creature? target, int playCount) =>
        card.Owner.Creature == Owner && card.Enchantment != null ? playCount + 1 : playCount;
    public override Task AfterModifyingCardPlayCount(CardModel card) => PowerCmd.Decrement(this);
    public override Task AfterSideTurnEnd(PlayerChoiceContext ctx, CombatSide side, IEnumerable<Creature> participants) =>
        Owner.Side == side ? PowerCmd.Remove(this) : Task.CompletedTask;
}

public sealed class InkWardPower : InkPower
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.Static(StaticHoverTip.Block)];
    public override async Task BeforeCardPlayed(CardPlay cardPlay)
    {
        if (cardPlay.Player.Creature != Owner || cardPlay.Card.Enchantment == null) return;
        Flash();
        await CreatureCmd.GainBlock(Owner, Amount, ValueProp.Unpowered, null);
    }
}

public sealed class PainJournalPower : InkPower
{
    public override async Task AfterPowerAmountChanged(PlayerChoiceContext ctx, PowerModel power, decimal amount,
        Creature? applier, CardModel? cardSource)
    {
        if (power.Owner != Owner || !InkLedger.IsDebuffGain(power, amount) || Owner.IsDead) return;
        Flash();
        await CardPileCmd.Draw(ctx, Amount, Owner.Player!);
    }
}

public sealed class ThunderDrumPower : InkPower
{
    public override async Task AfterPowerAmountChanged(PlayerChoiceContext ctx, PowerModel power, decimal amount,
        Creature? applier, CardModel? cardSource)
    {
        if (power.Owner != Owner || !InkLedger.IsDebuffGain(power, amount) || Owner.IsDead) return;
        if (Owner.CombatState?.HittableEnemies is not { Count: > 0 } enemies) return;
        Flash();
        await CreatureCmd.Damage(ctx, enemies.ToArray(), Amount, ValueProp.Unpowered, Owner);
    }
}
