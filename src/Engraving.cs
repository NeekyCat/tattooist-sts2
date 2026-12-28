using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Localization;

namespace Scar;

// Each result occupies the game's single enchantment slot. Recheck the source
// pile after selection, especially during discard recovery and multiplayer.
internal static class Engraving
{
    // The native model consumes its amount as base Block, even when the source
    // card presents Adroit as an unnumbered keyword.
    internal const int AdroitBlock = 3;

    public static bool Blank(CardModel c) => c.IsMutable && c.Enchantment == null &&
        c.Type is CardType.Attack or CardType.Skill or CardType.Power &&
        !c.Keywords.Contains(CardKeyword.Unplayable);

    internal static bool TargetsEnemies(CardModel card) =>
        card.TargetType is TargetType.AnyEnemy or TargetType.AllEnemies;

    public static bool Eligible(CardModel card, EnchantmentModel model) =>
        Blank(card) && !(model is Steady && card.Keywords.Contains(CardKeyword.Retain)) &&
        (model is not Inky || TargetsEnemies(card)) &&
        (model.CanEnchant(card) || (model is Spiral && card.Pile?.Type == PileType.Hand));

    public static bool Apply(CardModel card, EnchantmentModel model, int amount = 1,
        CardKeyword? keyword = null, PileType expected = PileType.Hand)
    {
        if (!Eligible(card, model)) return false;
        bool deck = expected == PileType.Deck;
        if (deck ? !InDeck(card) : card.Pile?.Type != expected || expected is not (PileType.Hand or PileType.Discard)) return false;
        if (!deck && model is Spiral && !model.CanEnchant(card))
        {
            // Only Scar's hand effect relaxes the event's basic-card filter.
            // Use the game's actual Spiral instance without patching the event.
            var spiral = model.ToMutable();
            card.EnchantInternal(spiral, amount);
            spiral.ModifyCard();
            card.FinalizeUpgradeInternal();
        }
        else if (CardCmd.Enchant(model.ToMutable(), card, amount) == null) return false;
        if (keyword is { } k && !card.Keywords.Contains(k)) CardCmd.ApplyKeyword(card, k);
        return true;
    }

    public static async Task Select(PlayerChoiceContext ctx, Player player, AbstractModel source,
        EnchantmentModel first, int amount, CardKeyword? keyword = null, CardType? type = null,
        EnchantmentModel? other = null, int count = 1)
    {
        bool Valid(CardModel c) => c.Owner == player && c != source && (type == null || c.Type == type) &&
            (Eligible(c, first) || (other != null && Eligible(c, other)));
        foreach (var card in await ChooseMany(ctx, player, source, count, Valid))
        {
            if (!Valid(card)) continue;
            if (other == null) Apply(card, first, amount, keyword);
            else
            {
                var choices = new[] { first, other }.Where(model => Eligible(card, model))
                    .Select(model => (model, amount)).ToList();
                await ChoosePreview(ctx, player, card, choices);
            }
        }
    }

    public static async Task<bool> RemoveFromHand(PlayerChoiceContext ctx, Player player, ManaSiphon source)
    {
        bool Valid(CardModel c) => c.IsMutable && c != source && c.Owner == player &&
            c.Pile?.Type == PileType.Hand && c.Enchantment != null && !InDeck(c);
        var card = await Choose(ctx, player, source, Valid,
            new LocString("cards", source.Id.Entry + ".selectionScreenPrompt"));
        if (card?.Enchantment is not { } removed) return false;
        // Only the selected combat instance changes. Its DeckVersion is the
        // source for the next combat, even after re-engraving this copy.
        CardCmd.ClearEnchantment(card);
        if (card.Enchantment != null) return false;
        EnchantmentChanges.Undo(card, removed);
        TemporaryInkVisuals.MarkCleared(card);
        return true;
    }

    private static async Task<CardModel?> Choose(PlayerChoiceContext ctx, Player player, AbstractModel source,
        Func<CardModel, bool> valid, LocString? prompt = null)
    {
        if (player.PlayerCombatState?.Hand.Cards.Any(valid) != true) return null;
        var prefs = new CardSelectorPrefs(prompt ?? CardSelectorPrefs.EnchantSelectionPrompt, 1);
        // Don't skip the potion's target selection even with a single legal card.
        if (source is PotionModel) prefs = prefs with { RequireManualConfirmation = true };
        var choice = (await CardSelectCmd.FromHand(ctx, player, prefs, valid, source)).FirstOrDefault();
        return choice != null && valid(choice) ? choice : null;
    }

    private static IEnumerable<(EnchantmentModel model, int amount)> Pool(bool rare)
    {
        if (!rare)
        {
            yield return (ModelDb.Enchantment<Sharp>(), 3);
            yield return (ModelDb.Enchantment<Sharp>(), 6);
            yield return (ModelDb.Enchantment<Nimble>(), 3);
            yield return (ModelDb.Enchantment<Nimble>(), 6);
            yield return (ModelDb.Enchantment<Adroit>(), AdroitBlock);
            yield return (ModelDb.Enchantment<Swift>(), 1);
            yield return (ModelDb.Enchantment<Swift>(), 2);
            yield return (ModelDb.Enchantment<GraceRune>(), 1);
            yield return (ModelDb.Enchantment<GraceRune>(), 2);
            yield return (ModelDb.Enchantment<MightRune>(), 1);
            yield return (ModelDb.Enchantment<MightRune>(), 2);
            yield return (ModelDb.Enchantment<PollutionRune>(), 1);
            yield return (ModelDb.Enchantment<EdgeRune>(), 1);
            yield return (ModelDb.Enchantment<GuardRune>(), 1);
            yield return (ModelDb.Enchantment<Steady>(), 1);
            yield return (ModelDb.Enchantment<BurdenRune>(), 1);
        }
        yield return (ModelDb.Enchantment<SparkRune>(), 1);
        yield return (ModelDb.Enchantment<HeartRune>(), 1);
        yield return (ModelDb.Enchantment<MirrorRune>(), 1);
        yield return (ModelDb.Enchantment<FeatherRune>(), 1);
        yield return (ModelDb.Enchantment<TitanRune>(), 1);
        yield return (ModelDb.Enchantment<ReverseRune>(), 1);
        yield return (ModelDb.Enchantment<KintsugiRune>(), 1);
    }

    // Weight belongs only to this roll. Leave enchantment models, save data
    // and permanent workshop rolls untouched.
    private static int CombatWeight(EnchantmentModel model) => model switch
    {
        Rune => 4,
        Glam or Instinct or TezcatarasEmber => 1,
        _ => 2 // Events, shop relics and other native sources.
    };

    private static IEnumerable<(EnchantmentModel model, int amount)> CombatOnly(bool rare)
    {
        // Clone and Imbued need a rest site or the start of combat. Goopy
        // writes to the deck version's enchantment, which may not even exist.
        yield return (ModelDb.Enchantment<Glam>(), 1);
        yield return (ModelDb.Enchantment<Instinct>(), 1);
        yield return (ModelDb.Enchantment<TezcatarasEmber>(), 1);
        if (rare) yield break;
        yield return (ModelDb.Enchantment<Corrupted>(), 1);
        yield return (ModelDb.Enchantment<Inky>(), 1);
        yield return (ModelDb.Enchantment<Momentum>(), 5);
        yield return (ModelDb.Enchantment<PerfectFit>(), 1);
        yield return (ModelDb.Enchantment<RoyallyApproved>(), 1);
        yield return (ModelDb.Enchantment<Slither>(), 1);
        yield return (ModelDb.Enchantment<SlumberingEssence>(), 1);
        yield return (ModelDb.Enchantment<SoulsPower>(), 1);
        yield return (ModelDb.Enchantment<Sown>(), 1);
        yield return (ModelDb.Enchantment<Spiral>(), 1);
        yield return (ModelDb.Enchantment<Vigorous>(), 8);
    }

    private static bool CombatCandidate(CardModel card, EnchantmentModel model)
    {
        // Respect vanilla CanEnchant (including Spiral's basic-only rule).
        // Some sources also filter before they call CanEnchant themselves.
        if (!model.CanEnchant(card)) return false;
        return model switch
        {
            Inky => TargetsEnemies(card),
            TezcatarasEmber => !card.EnergyCost.CostsX && card.Tags.Contains(CardTag.Strike),
            SlumberingEssence => !card.EnergyCost.CostsX && card.EnergyCost.Canonical > 0,
            Steady or RoyallyApproved => !card.Keywords.Contains(CardKeyword.Retain),
            _ => true
        };
    }

    private static List<(EnchantmentModel model, int amount)> Options(CardModel card, bool rare, bool deck = false)
    {
        if (!Blank(card)) return [];
        if (deck) return Pool(false).Where(p => Eligible(card, p.model)).ToList();
        return Pool(rare).Concat(CombatOnly(rare)).Where(p => CombatCandidate(card, p.model)).ToList();
    }

    private static (EnchantmentModel model, int amount) Draw(Rng rng,
        List<(EnchantmentModel model, int amount)> pool)
    {
        int ticket = rng.NextInt(pool.Sum(p => CombatWeight(p.model)));
        for (int i = 0; i < pool.Count; i++)
        {
            var choice = pool[i];
            ticket -= CombatWeight(choice.model);
            if (ticket >= 0) continue;
            // Each strength has its own weight, but only one can occupy a choice slot.
            pool.RemoveAll(p => p.model.Id == choice.model.Id);
            return choice;
        }
        throw new InvalidOperationException("No enchantment for the rolled weight.");
    }

    private static void Roll(CardModel card)
    {
        var pool = Options(card, false);
        if (pool.Count == 0) return;
        var (model, amount) = Draw(card.Owner.RunState.Rng.CombatCardGeneration, pool);
        Apply(card, model, amount);
    }

    public static void RandomGlam(Player player)
    {
        var glam = ModelDb.Enchantment<Glam>();
        var cards = player.PlayerCombatState!.Hand.Cards.Where(c => Eligible(c, glam)).ToList();
        if (cards.Count > 0) Apply(player.RunState.Rng.CombatCardSelection.NextItem(cards)!, glam);
    }

    public static async Task Sacrifice(PlayerChoiceContext ctx, Player player, AbstractModel source)
    {
        bool CanPay(CardModel c) => c != source && c.Pile?.Type == PileType.Hand && c.Owner == player;
        var payment = await Choose(ctx, player, source, CanPay, CardSelectorPrefs.ExhaustSelectionPrompt);
        if (payment == null || await CardCmd.Exhaust(ctx, payment) == null || player.Creature.IsDead) return;
        await ChooseRandomOptions(ctx, player, source, 3, exclude: payment);
    }

    public static async Task Recover(PlayerChoiceContext ctx, Player player)
    {
        if (player.PlayerCombatState is not { } state) return;
        bool Valid(CardModel c) => c.Owner == player && c.Pile == state.DiscardPile && Options(c, false).Count > 0;
        var choices = state.DiscardPile.Cards.Where(Valid).ToList();
        if (choices.Count == 0) return;
        var prefs = new CardSelectorPrefs(CardSelectorPrefs.EnchantSelectionPrompt, 1);
        var target = (await CardSelectCmd.FromSimpleGrid(ctx, choices, player, prefs)).FirstOrDefault();
        if (target == null || !Valid(target)) return;
        if (await Offer(ctx, player, target, 3, true, PileType.Discard) && target.Pile == state.DiscardPile)
            await CardPileCmd.Add(target, PileType.Hand);
    }

    public static async Task ChooseRandom(PlayerChoiceContext ctx, Player player, AbstractModel source, int count = 1)
    {
        bool Valid(CardModel card) => card.Owner == player && card != source && Options(card, false).Count > 0;
        foreach (var card in await ChooseMany(ctx, player, source, count, Valid))
            if (Valid(card)) Roll(card);
    }

    private static async Task<CardModel[]> ChooseMany(PlayerChoiceContext ctx, Player player, AbstractModel source,
        int count, Func<CardModel, bool> valid)
    {
        int take = Math.Min(count, player.PlayerCombatState?.Hand.Cards.Count(valid) ?? 0);
        if (take <= 0) return [];
        var prefs = new CardSelectorPrefs(CardSelectorPrefs.EnchantSelectionPrompt, take);
        var selected = await CardSelectCmd.FromHand(ctx, player, prefs, valid, source);
        return selected.Distinct().Take(take).ToArray();
    }

    // The ordinary pool includes all rare candidates, plus the fallback choices.
    public static bool CanOfferInHand(CardModel card, int count) =>
        card.Pile?.Type == PileType.Hand && Options(card, false).DistinctBy(p => p.model.Id).Count() >= count;

    public static async Task ChooseRandomOptions(PlayerChoiceContext ctx, Player player, AbstractModel source,
        int count, bool preferRare = false, CardModel? exclude = null)
    {
        int required = source is PotionModel ? count : 1;
        var target = await Choose(ctx, player, source, c => c.Owner == player && c != source &&
            c != exclude && CanOfferInHand(c, required));
        if (target != null) await Offer(ctx, player, target, count, preferRare, PileType.Hand);
    }

    private static async Task<bool> Offer(PlayerChoiceContext ctx, Player player, CardModel target,
        int count, bool preferRare, PileType expected)
    {
        var choices = new List<(EnchantmentModel model, int amount)>();
        var rng = player.RunState.Rng.CombatCardGeneration;
        foreach (var rare in preferRare ? new[] { true, false } : new[] { false })
        {
            var pool = Options(target, rare);
            pool.RemoveAll(p => choices.Any(c => c.model.Id == p.model.Id));
            while (choices.Count < count && pool.Count > 0)
                choices.Add(Draw(rng, pool));
            if (choices.Count == count) break;
        }
        return await ChoosePreview(ctx, player, target, choices, expected);
    }

    public static async Task ChoosePrismatic(PlayerChoiceContext ctx, PrismaticInk source, int amount)
    {
        if (amount <= 0) return;
        var player = source.Owner;
        var target = await Choose(ctx, player, source, c => c != source && c.Owner == player && Eligible(c, ModelDb.Enchantment<Swift>()));
        if (target == null) return;
        var choices = new List<(EnchantmentModel model, int amount)>();
        if (Eligible(target, ModelDb.Enchantment<Sharp>()) &&
            target.DynamicVars.Values.Any(v => v is DamageVar or CalculatedDamageVar))
            choices.Add((ModelDb.Enchantment<Sharp>(), amount));
        if (Eligible(target, ModelDb.Enchantment<Nimble>())) choices.Add((ModelDb.Enchantment<Nimble>(), amount));
        choices.Add((ModelDb.Enchantment<Swift>(), amount));
        await ChoosePreview(ctx, player, target, choices);
    }

    private static async Task<bool> ChoosePreview(PlayerChoiceContext ctx, Player player, CardModel target,
        List<(EnchantmentModel model, int amount)> choices, PileType expected = PileType.Hand)
    {
        if (choices.Count == 0) return false;
        if (choices.Count == 1) return Apply(target, choices[0].model, choices[0].amount, expected: expected);
        // Detached mutable previews preserve upgrades without adding combat
        // cards to any pile. Only the selected enchantment reaches the original.
        var previews = choices.Select(choice =>
        {
            var preview = (CardModel)target.MutableClone();
            preview.IsEnchantmentPreview = true;
            if (expected != PileType.Deck) TemporaryInkVisuals.MarkCombatPreview(preview);
            preview.EnchantInternal(choice.model.ToMutable(), choice.amount);
            preview.Enchantment!.ModifyCard();
            if (expected == PileType.Deck) preview.FinalizeUpgradeInternal();
            return preview;
        }).ToList();
        var chosen = await CardSelectCmd.FromChooseACardScreen(ctx, previews, player, false);
        int index = previews.FindIndex(c => ReferenceEquals(c, chosen));
        return index >= 0 && target.Owner == player && Apply(target, choices[index].model, choices[index].amount, expected: expected);
    }

    // Only the exact permanent instance may receive a permanent enchantment.
    private static bool InDeck(CardModel card) => card.Owner?.Deck.Cards.Any(c => ReferenceEquals(c, card)) == true;
    private const int WorkshopChoices = 3;
    public static bool DeckTarget(CardModel card) => InDeck(card) &&
        Options(card, false, deck: true).Select(p => p.model.Id).Distinct().Take(WorkshopChoices).Count() == WorkshopChoices;

    public static async Task<bool> Deck(Player player)
    {
        if (!player.Deck.Cards.Any(DeckTarget)) return false;
        var prefs = new CardSelectorPrefs(CardSelectorPrefs.EnchantSelectionPrompt, 1)
            { Cancelable = true, RequireManualConfirmation = true };
        var card = (await CardSelectCmd.FromDeckGeneric(player, prefs, DeckTarget, null)).FirstOrDefault();
        if (card == null || card.Owner != player || !DeckTarget(card)) return false;

        // Preserve the workshop's uniform roll per eligible strength and its
        // non-combat RNG. Remove every strength of an offered type together.
        var pool = Options(card, false, deck: true);
        var choices = new List<(EnchantmentModel model, int amount)>(WorkshopChoices);
        var rng = player.RunState.Rng.Niche;
        while (choices.Count < WorkshopChoices)
        {
            var choice = pool[rng.NextInt(pool.Count)];
            choices.Add(choice);
            pool.RemoveAll(p => p.model.Id == choice.model.Id);
        }
        return await ChoosePreview(new BlockingPlayerChoiceContext(), player, card, choices, PileType.Deck);
    }
}
