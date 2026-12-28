namespace Scar;

// Darv's Dusty Tome selects ITomeCard by character. The starter's Archaic
// Tooth transformation is independent and continues to grant PrimeScript.
public sealed class VantomBlood() : InkCard(3, CardType.Power, CardRarity.Ancient), ITomeCard
{
    public CharacterModel TomeCharacter => ModelDb.Character<Tattooist>();
    protected override IEnumerable<DynamicVar> CanonicalVars => [Ink(2)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<SlipperyPower>(Amount), HoverTipFactory.FromPower<StrengthPower>(Amount)];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        // Add only the bonus. The one stack granted below goes through the same
        // receive hook as any subsequent buff, including from another player.
        await Buff<VantomBloodPower>(ctx, Amount - 1);
        if (!Self.IsDead) await Buff<SlipperyPower>(ctx, 1);
        if (!Self.IsDead) await Buff<StrengthPower>(ctx, 1);
    }

    protected override void OnUpgrade() => DynamicVars["Ink"].UpgradeValueBy(1);
}

public sealed class VantomBloodPower : InkPower
{
    public override int DisplayAmount => Amount + 1;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Factor", 2)];

    public override Task AfterPowerAmountChanged(PlayerChoiceContext ctx, PowerModel power, decimal amount,
        Creature? applier, CardModel? cardSource)
    {
        if (power == this) DynamicVars["Factor"].BaseValue = DisplayAmount;
        return Task.CompletedTask;
    }

    public override bool TryModifyPowerAmountReceived(PowerModel canonicalPower, Creature target, decimal amount,
        Creature? applier, out decimal modifiedAmount)
    {
        modifiedAmount = amount;
        // Affect only gains, never consumption, debuff removal or existing stacks.
        // A second copy adds its own bonus without amplifying the multiplier itself.
        if (target != Owner || amount <= 0 || canonicalPower is VantomBloodPower ||
            canonicalPower.StackType != PowerStackType.Counter ||
            canonicalPower.GetTypeForAmount(amount) != PowerType.Buff) return false;
        modifiedAmount = amount * DisplayAmount;
        return true;
    }
}
