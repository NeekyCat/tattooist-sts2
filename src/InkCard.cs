using MegaCrit.Sts2.Core.Hooks;

namespace Scar;

[Pool(typeof(InkCards))]
public abstract class InkCard(int cost, CardType type, CardRarity rarity, TargetType target = TargetType.Self)
    : CustomCardModel(cost, type, rarity, target)
{
    public override string CustomPortraitPath => $"res://Scar/images/{GetType().Name}.png";
    public override string PortraitPath => CustomPortraitPath;
    protected override string PortraitPngPath => CustomPortraitPath;
    public override string BetaPortraitPath => CustomPortraitPath;
    protected Creature Self => Owner.Creature;
    protected static DamageVar Hit(int amount) => new(amount, ValueProp.Move);
    protected static BlockVar Guard(int amount) => new(amount, ValueProp.Move);
    protected static DynamicVar Ink(int amount) => new("Ink", amount);
    protected int Amount => DynamicVars["Ink"].IntValue;
    protected Task Block(CardPlay play) => CreatureCmd.GainBlock(Self, DynamicVars.Block, play);
    protected Task Draw(PlayerChoiceContext ctx) => CardPileCmd.Draw(ctx, DynamicVars.Cards.BaseValue, Owner);
    protected Task Buff<T>(PlayerChoiceContext ctx, int amount) where T : PowerModel =>
        PowerCmd.Apply<T>(ctx, Self, amount, Self, this);

    // CapturedXValue still reflects the previous payment while in hand.
    protected static decimal PreviewEnergyX(CardModel card, Creature? _) =>
        card.Pile?.Type == PileType.Play ? card.ResolveEnergyXValue() :
            Hook.ModifyXValue(card.CombatState!, card, card.EnergyCost.GetAmountToSpend());

    protected Task Attack(PlayerChoiceContext ctx, CardPlay play, int hits = 1, decimal? damage = null)
    {
        var cmd = new AttackCommand(damage ?? DynamicVars.Damage.BaseValue).FromCard(this, play);
        if (Self.CombatState is not { } combat) return Task.CompletedTask;
        if (TargetType == TargetType.AllEnemies) cmd.TargetingAllOpponents(combat);
        else if (TargetType == TargetType.RandomEnemy) cmd.TargetingRandomOpponents(combat, allowDuplicates: true);
        else if (play.Target is { IsHittable: true } target) cmd.Targeting(target);
        else return Task.CompletedTask;
        return cmd.WithHitCount(hits).WithHitFx("vfx/vfx_attack_slash").Execute(ctx);
    }

    protected async Task<bool> PayHp(PlayerChoiceContext ctx, CardPlay play)
    {
        await CreatureCmd.Damage(ctx, Self, DynamicVars.HpLoss.BaseValue,
            ValueProp.Unblockable | ValueProp.Unpowered | ValueProp.Move, this, play);
        return !Self.IsDead;
    }

    protected Task Etch<T>(PlayerChoiceContext ctx, int amount = 1, CardKeyword? keyword = null,
        CardType? type = null) where T : EnchantmentModel =>
        Engraving.Select(ctx, Owner, this, ModelDb.Enchantment<T>(), amount, keyword, type);
}
