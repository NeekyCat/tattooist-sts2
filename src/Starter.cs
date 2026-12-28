namespace Scar;

public sealed class NeedleStrike() : InkCard(1, CardType.Attack, CardRarity.Basic, TargetType.AnyEnemy)
{
    protected override HashSet<CardTag> CanonicalTags => [CardTag.Strike];
    protected override IEnumerable<DynamicVar> CanonicalVars => [Hit(6)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Attack(ctx, play);
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

public sealed class Defend() : InkCard(1, CardType.Skill, CardRarity.Basic)
{
    public override bool GainsBlock => true;
    protected override HashSet<CardTag> CanonicalTags => [CardTag.Defend];
    protected override IEnumerable<DynamicVar> CanonicalVars => [Guard(5)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Block(play);
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}
