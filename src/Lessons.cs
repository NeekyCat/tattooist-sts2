using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Localization;

namespace Scar;

public sealed class Bookmark() : InkCard(1, CardType.Skill, CardRarity.Common)
{
    public override bool GainsBlock => true;
    protected override IEnumerable<DynamicVar> CanonicalVars => [Guard(7), new CardsVar(1)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromKeyword(CardKeyword.Retain)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Block(play);
        if (!Self.IsDead) await Buff<BookmarkPower>(ctx, DynamicVars.Cards.IntValue);
    }
    protected override void OnUpgrade() => DynamicVars.Cards.UpgradeValueBy(1);
}

public sealed class BookmarkPower : InkPower
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromKeyword(CardKeyword.Retain)];

    public override async Task BeforeFlushLate(PlayerChoiceContext choiceContext, Player player)
    {
        if (player != Owner.Player || Owner.IsDead || player.PlayerCombatState is not { } state ||
            !Hook.ShouldFlush(Owner.CombatState!, player)) return;
        bool Eligible(CardModel card) => card.Owner == player && card.Pile == state.Hand && !card.ShouldRetainThisTurn &&
            !card.Keywords.Contains(CardKeyword.Ethereal);
        int limit = Math.Min(Amount, state.Hand.Cards.Count(Eligible));
        if (limit <= 0) return;
        var prompt = new LocString("cards", "SCAR-BOOKMARK.selectionScreenPrompt");
        prompt.Add("Count", limit);
        var prefs = new CardSelectorPrefs(prompt, 0, limit);
        var selected = await CardSelectCmd.FromHand(choiceContext, player, prefs, Eligible, this);
        foreach (var card in selected.Distinct().Take(limit).ToArray())
            if (Eligible(card)) CardCmd.ApplySingleTurnRetain(card);
    }

    public override async Task AfterSideTurnEnd(PlayerChoiceContext ctx, CombatSide side, IEnumerable<Creature> participants)
    {
        if (Owner.Side == side) await PowerCmd.Remove(this);
    }
}

public sealed class SeedWard() : InkCard(2, CardType.Skill, CardRarity.Uncommon)
{
    public override bool GainsBlock => true;
    protected override IEnumerable<DynamicVar> CanonicalVars => [Guard(11)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => HoverTipFactory.FromEnchantment<Sown>(1);
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Block(play);
        if (!Self.IsDead) await Etch<Sown>(ctx);
    }
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(4);
}

public sealed class PrismaticInk() : InkCard(0, CardType.Skill, CardRarity.Uncommon)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override bool HasEnergyCostX => true;
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(0), new CalculationExtraVar(1),
        new CalculatedVar("CalculatedInk").WithMultiplier(PreviewEnergyX)
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips
    {
        get
        {
            int amount = IsMutable && CombatState != null
                ? (int)((CalculatedVar)DynamicVars["CalculatedInk"]).Calculate(null) : 1;
            return [.. HoverTipFactory.FromEnchantment<Sharp>(amount),
                .. HoverTipFactory.FromEnchantment<Nimble>(amount), .. HoverTipFactory.FromEnchantment<Swift>(amount)];
        }
    }

    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) =>
        Engraving.ChoosePrismatic(ctx, this, ResolveEnergyXValue() + DynamicVars.CalculationBase.IntValue);
    protected override void OnUpgrade() => DynamicVars.CalculationBase.UpgradeValueBy(1);
}
