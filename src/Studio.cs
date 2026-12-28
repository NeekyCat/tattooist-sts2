namespace Scar;

public sealed class Shard() : InkCard(1, CardType.Attack, CardRarity.Common, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Hit(10)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Attack(ctx, play);
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2);
}

public sealed class Veil() : InkCard(1, CardType.Skill, CardRarity.Common)
{
    public override bool GainsBlock => true;
    protected override IEnumerable<DynamicVar> CanonicalVars => [Guard(3)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Block(play);
        if (Self.IsDead || Owner.PlayerCombatState is not { } state || state.DiscardPile.Cards.Count == 0) return;
        var prefs = new CardSelectorPrefs(SelectionScreenPrompt, 1);
        var card = (await CardSelectCmd.FromCombatPile(ctx, state.DiscardPile, Owner, prefs)).FirstOrDefault();
        if (card == null || card.Owner != Owner || card.Pile != state.DiscardPile) return;
        bool unenchanted = card.Enchantment == null;
        await CardPileCmd.Add(card, PileType.Draw, CardPilePosition.Top);
        if (unenchanted && card.Pile == state.DrawPile && !Self.IsDead) await Block(play);
    }

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(2);
}

public sealed class Linework() : InkCard(2, CardType.Attack, CardRarity.Basic, TargetType.AnyEnemy), ITranscendenceCard
{
    public CardModel GetTranscendenceTransformedCard() => ModelDb.Card<PrimeScript>();
    protected override IEnumerable<DynamicVar> CanonicalVars => [Hit(8), Ink(3)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        HoverTipFactory.FromEnchantment<Sharp>(Amount).Concat(HoverTipFactory.FromEnchantment<Nimble>(Amount));
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Attack(ctx, play);
        if (!Self.IsDead) await Engraving.Select(ctx, Owner, this, ModelDb.Enchantment<Sharp>(), Amount, other: ModelDb.Enchantment<Nimble>());
    }
    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2);
        DynamicVars["Ink"].UpgradeValueBy(1);
    }
}

public sealed class TigerClaw() : InkCard(0, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Hit(3), new HitCountVar(2)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) =>
        Attack(ctx, play, DynamicVars.HitCount.IntValue);
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2);
}

public sealed class RedBreaker() : InkCard(2, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Hit(16)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<FrailPower>()];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Attack(ctx, play);
        if (!Self.IsDead) await Buff<FrailPower>(ctx, 2);
    }
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(5);
}

public sealed class LooseEnds() : InkCard(2, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Hit(12)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<WeakPower>()];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        if (Self.GetPower<WeakPower>() is { } weak) await PowerCmd.Remove(weak);
        await Attack(ctx, play);
    }
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

public sealed class BrokenMirror() : InkCard(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Hit(10)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<VulnerablePower>()];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        if (Self.GetPower<VulnerablePower>() is { } vuln && play.Target is { IsHittable: true } target)
        {
            int stacks = vuln.Amount;
            await PowerCmd.Remove(vuln);
            await PowerCmd.Apply<VulnerablePower>(ctx, target, stacks, Self, this);
        }
        await Attack(ctx, play);
    }
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(6);
}

public sealed class PaperCrane() : InkCard(0, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Hit(5)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => HoverTipFactory.FromEnchantment<Adroit>(Engraving.AdroitBlock);
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Attack(ctx, play);
        if (!Self.IsDead) await Etch<Adroit>(ctx, Engraving.AdroitBlock);
    }
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2);
}

public sealed class Spatter() : InkCard(0, CardType.Skill, CardRarity.Common)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) =>
        IsUpgraded ? Engraving.ChooseRandomOptions(ctx, Owner, this, 3) : Engraving.ChooseRandom(ctx, Owner, this);
}

public sealed class GhostBlade() : InkCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Hit(8), Ink(8)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => HoverTipFactory.FromEnchantment<Sharp>(Amount).Append(HoverTipFactory.FromKeyword(CardKeyword.Exhaust));
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Attack(ctx, play);
        if (!Self.IsDead) await Etch<Sharp>(ctx, Amount, keyword: CardKeyword.Exhaust, type: CardType.Attack);
    }
    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2);
        DynamicVars["Ink"].UpgradeValueBy(2);
    }
}

public sealed class FeatherShield() : InkCard(1, CardType.Skill, CardRarity.Uncommon)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => HoverTipFactory.FromEnchantment<Nimble>(5).Append(HoverTipFactory.FromKeyword(CardKeyword.Ethereal));
    public override bool GainsBlock => true;
    protected override IEnumerable<DynamicVar> CanonicalVars => [Guard(6)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Block(play);
        await Etch<Nimble>(ctx, 5, keyword: CardKeyword.Ethereal, type: CardType.Skill);
    }
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

public sealed class BurningCharm() : InkCard(0, CardType.Skill, CardRarity.Uncommon)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars => [Ink(2)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => HoverTipFactory.FromEnchantment<Swift>(Amount);
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) =>
        Etch<Swift>(ctx, Amount);
    protected override void OnUpgrade() => DynamicVars["Ink"].UpgradeValueBy(1);
}

public sealed class Blindfold() : InkCard(1, CardType.Skill, CardRarity.Uncommon)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(3)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<VulnerablePower>()];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Buff<VulnerablePower>(ctx, 1);
        await Draw(ctx);
    }
    protected override void OnUpgrade() => DynamicVars.Cards.UpgradeValueBy(1);
}

public sealed class SharedCracks() : InkCard(0, CardType.Skill, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Ink(2)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<VulnerablePower>()];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Buff<VulnerablePower>(ctx, 1);
        if (play.Target is { IsHittable: true } target) await PowerCmd.Apply<VulnerablePower>(ctx, target, Amount, Self, this);
    }
    protected override void OnUpgrade() => DynamicVars["Ink"].UpgradeValueBy(1);
}

public sealed class SharedKnot() : InkCard(0, CardType.Skill, CardRarity.Common, TargetType.AnyEnemy)
{
    public override bool GainsBlock => true;
    protected override IEnumerable<DynamicVar> CanonicalVars => [Guard(3), Ink(1)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<WeakPower>()];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Block(play);
        await Buff<WeakPower>(ctx, 1);
        if (play.Target is { IsHittable: true } target) await PowerCmd.Apply<WeakPower>(ctx, target, Amount, Self, this);
    }
    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(2);
        DynamicVars["Ink"].UpgradeValueBy(1);
    }
}

public sealed class IronBell() : InkCard(2, CardType.Skill, CardRarity.Common)
{
    public override bool GainsBlock => true;
    protected override IEnumerable<DynamicVar> CanonicalVars => [Guard(20)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<FrailPower>()];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Buff<FrailPower>(ctx, 2);
        await Block(play);
    }
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(6);
}

public sealed class Apprentice() : InkCard(1, CardType.Power, CardRarity.Uncommon)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => CardTips.Basics();
    protected override IEnumerable<DynamicVar> CanonicalVars => [Ink(2)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Buff<ApprenticePower>(ctx, Amount);
    protected override void OnUpgrade() => DynamicVars["Ink"].UpgradeValueBy(1);
}

public sealed class AmberSeal() : InkCard(1, CardType.Power, CardRarity.Rare)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Ink(1)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<ArtifactPower>()];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Buff<ArtifactPower>(ctx, Amount);
    protected override void OnUpgrade() => DynamicVars["Ink"].UpgradeValueBy(1);
}
