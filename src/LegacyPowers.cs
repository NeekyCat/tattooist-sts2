using HarmonyLib;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Helpers;

namespace Scar;

public sealed class UnfinishedWill() : InkCard(2, CardType.Power, CardRarity.Rare)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromKeyword(CardKeyword.Retain)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Buff<UnfinishedWillPower>(ctx, 1);
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

public sealed class UnfinishedWillPower : InkPower
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromKeyword(CardKeyword.Retain)];

    public override async Task BeforeFlush(PlayerChoiceContext ctx, Player player)
    {
        if (player != Owner.Player || Owner.IsDead || player.PlayerCombatState is not { } state) return;
        // Select before this turn's hand enters the discard pile.
        bool Valid(CardModel c) => c.Owner == player && c.Pile == state.DiscardPile && c.Enchantment == null;
        var options = state.DiscardPile.Cards.Where(Valid).ToList();
        int take = Math.Min(Amount, Math.Min(options.Count, CardPile.MaxCardsInHand - state.Hand.Cards.Count));
        if (take <= 0) return;
        var prompt = new LocString("cards", "SCAR-UNFINISHED_WILL.selectionScreenPrompt");
        prompt.Add("Count", take);
        var selected = await CardSelectCmd.FromSimpleGrid(ctx, options, player, new CardSelectorPrefs(prompt, take));
        bool flashed = false;
        foreach (var card in selected.Distinct().Take(take).ToArray())
        {
            if (Owner.IsDead || state.Hand.Cards.Count >= CardPile.MaxCardsInHand) break;
            if (!Valid(card)) continue;
            await CardPileCmd.Add(card, PileType.Hand);
            if (card.Pile != state.Hand) continue;
            if (!flashed) { Flash(); flashed = true; }
            if (!card.ShouldRetainThisTurn) CardCmd.ApplySingleTurnRetain(card);
        }
    }
}

public sealed class Mastery() : InkCard(1, CardType.Power, CardRarity.Rare)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => CardTips.Basics();
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Buff<MasteryPower>(ctx, 1);
    protected override void OnUpgrade() => AddKeyword(CardKeyword.Innate);
}

public sealed class MasteryPower : InkPower
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => CardTips.Basics();
    public override async Task AfterCardPlayed(PlayerChoiceContext ctx, CardPlay play)
    {
        if (play.Player != Owner.Player || Owner.IsDead ||
            !play.Card.Tags.Any(tag => tag is CardTag.Strike or CardTag.Defend)) return;
        Flash();
        await CardPileCmd.Draw(ctx, Amount, play.Player);
    }
}

public sealed class ResonantInk() : InkCard(2, CardType.Power, CardRarity.Rare)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new EnergyVar(1)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.Static(StaticHoverTip.Energy)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Buff<ResonantInkPower>(ctx, DynamicVars.Energy.IntValue);
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

public sealed class ResonantInkPower : InkPower
{
    private bool _spent;
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.Static(StaticHoverTip.Energy)];

    internal static void Install(Harmony harmony) =>
        harmony.Patch(AccessTools.Method(typeof(CardModel), nameof(CardModel.EnchantInternal)),
            postfix: new HarmonyMethod(typeof(ResonantInkPower), nameof(AfterEnchant)));

    public override Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side == Owner.Side && participants.Contains(Owner)) _spent = false;
        return Task.CompletedTask;
    }

    // Native enchantment application is synchronous. Listen at this boundary
    // to include vanilla sources and Spiral, but never cloned choice previews.
    private static void AfterEnchant(CardModel __instance)
    {
        if (__instance.IsEnchantmentPreview || __instance.Pile?.IsCombatPile != true ||
            __instance.Enchantment == null || __instance.Owner?.Creature is not { IsDead: false } owner ||
            owner.GetPower<ResonantInkPower>() is not { _spent: false } power) return;
        power._spent = true;
        power.Flash();
        _ = TaskHelper.RunSafely(PlayerCmd.GainEnergy(power.Amount, __instance.Owner));
    }
}
