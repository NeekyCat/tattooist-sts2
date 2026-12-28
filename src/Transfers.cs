namespace Scar;

public sealed class Facsimile() : InkCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Hit(9)];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Attack(ctx, play);
        if (Self.IsDead || Enchantment is not { } rune) return;
        // Each recipient gets its own first-play state, at the source's raw
        // amount. Overpaint applies once when that new enchantment resolves.
        var template = ModelDb.GetById<EnchantmentModel>(rune.Id);
        await Engraving.Select(ctx, Owner, this, template, rune.Amount);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

public sealed class ManaSiphon() : InkCard(0, CardType.Skill, CardRarity.Uncommon)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new EnergyVar(2)];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        if (await Engraving.RemoveFromHand(ctx, Owner, this))
            await PlayerCmd.GainEnergy(DynamicVars.Energy.BaseValue, Owner);
    }

    protected override void OnUpgrade() => DynamicVars.Energy.UpgradeValueBy(1);
}
