using MegaCrit.Sts2.Core.Entities.RestSite;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Entities.Potions;

namespace Scar;

[Pool(typeof(InkRelics))]
public abstract class InkRelic : CustomRelicModel
{
    public override RelicRarity Rarity => RelicRarity.Shop;
    public override string PackedIconPath => $"res://Scar/images/{GetType().Name}.png";
    protected override string BigIconPath => PackedIconPath;
    protected override string PackedIconOutlinePath => $"res://Scar/images/{GetType().Name}_outline.png";
}

public abstract class NibRelic : InkRelic
{
    private const int Charges = 3;
    private int _remaining = Charges;
    private bool _inCombat;
    public override bool ShowCounter => _inCombat && _remaining > 0;
    public override int DisplayAmount => _remaining;

    private Task ResetCharges(bool inCombat)
    {
        _inCombat = inCombat;
        _remaining = Charges;
        Status = RelicStatus.Normal;
        InvokeDisplayAmountChanged();
        return Task.CompletedTask;
    }

    public override Task BeforeCombatStart() => ResetCharges(true);
    public override Task AfterCombatEnd(CombatRoom room) => ResetCharges(false);

    public override async Task AfterCardPlayed(PlayerChoiceContext ctx, CardPlay play)
    {
        if (Owner != play.Player || play.Card.Enchantment == null || Owner.Creature.IsDead || _remaining <= 0) return;
        // Reserve the charge before a draw can trigger another play.
        if (--_remaining == 0) Status = RelicStatus.Disabled;
        InvokeDisplayAmountChanged();
        Flash();
        await CardPileCmd.Draw(ctx, 1, Owner);
        if (!Owner.Creature.IsDead) await AfterDraw();
    }

    protected virtual Task AfterDraw() => Task.CompletedTask;
}

public sealed class StarlitNib : NibRelic
{
    public override RelicRarity Rarity => RelicRarity.Starter;
    public override RelicModel GetUpgradeReplacement() => ModelDb.Relic<CelestialNib>();
}

public sealed class CelestialNib : NibRelic
{
    public override RelicRarity Rarity => RelicRarity.Ancient;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new EnergyVar(1)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.Static(StaticHoverTip.Energy)];
    protected override Task AfterDraw() => PlayerCmd.GainEnergy(DynamicVars.Energy.BaseValue, Owner);
}

public sealed class EchoPrism : InkRelic
{
    private bool _used;
    public override Task BeforeCombatStart()
    {
        _used = false;
        return Task.CompletedTask;
    }
    public override int ModifyCardPlayCount(CardModel card, Creature? target, int playCount) =>
        !_used && card.Owner == Owner && card.Enchantment != null ? playCount + 1 : playCount;
    public override Task AfterModifyingCardPlayCount(CardModel card)
    {
        if (card.Owner == Owner && !_used)
        {
            _used = true;
            Flash();
        }
        return Task.CompletedTask;
    }
}

public sealed class PocketAtelier : InkRelic
{
    public override RelicRarity Rarity => RelicRarity.Rare;

    public override bool TryModifyRestSiteOptions(Player player, ICollection<RestSiteOption> options)
    {
        if (player != Owner || options.Any(o => o is EtchOption)) return false;
        options.Add(new EtchOption(player));
        return true;
    }
}

public sealed class EtchOption(Player player) : CustomRestSiteOption(player)
{
    public override string OptionId => "SCAR_ETCH";
    public override string CustomIconPath => "res://Scar/images/PocketAtelier.png";
    public override bool IsEnabled => Owner.Deck.Cards.Any(Engraving.DeckTarget);
    public override Task<bool> OnSelect() => Engraving.Deck(Owner);
}

[Pool(typeof(InkPotions))]
public sealed class AstralInk : CustomPotionModel
{
    private const int Choices = 3;
    public override bool PassesCustomUsabilityCheck => IsMutable && Owner?.PlayerCombatState is { } state &&
        state.Hand.Cards.Any(c => Engraving.CanOfferInHand(c, Choices));
    public override PotionRarity Rarity => PotionRarity.Rare;
    public override PotionUsage Usage => PotionUsage.CombatOnly;
    public override TargetType TargetType => TargetType.Self;
    public override string CustomPackedImagePath => "res://Scar/images/AstralInk.png";
    public override string CustomPackedOutlinePath => "res://Scar/images/AstralInk_outline.png";
    public override string CustomLargeImagePath => CustomPackedImagePath;
    protected override Task OnUse(PlayerChoiceContext ctx, Creature? target) =>
        Engraving.ChooseRandomOptions(ctx, Owner, this, Choices, preferRare: true);
}
