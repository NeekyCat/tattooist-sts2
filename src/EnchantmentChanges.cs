using System.Runtime.CompilerServices;
using HarmonyLib;
using MegaCrit.Sts2.Core.Saves.Runs;

namespace Scar;

// ClearEnchantment detaches the model, but does not undo edits made by
// OnEnchant. Record the actual differences so a card's own Retain, Exhaust,
// cost changes or keywords added separately by another card survive removal.
internal static class EnchantmentChanges
{
    private sealed record Snapshot(CardKeyword[] Keywords, int Cost);
    private sealed record Delta(CardKeyword[] Added, CardKeyword[] Removed, int Cost);
    private static readonly ConditionalWeakTable<EnchantmentModel, Delta> Changes = new();

    internal static void Install(Harmony harmony)
    {
        harmony.Patch(AccessTools.Method(typeof(EnchantmentModel), nameof(EnchantmentModel.FromSerializable)),
            prefix: new HarmonyMethod(typeof(EnchantmentChanges), nameof(LoadLegacySteady)));
        harmony.Patch(AccessTools.Method(typeof(EnchantmentModel), nameof(EnchantmentModel.ModifyCard)),
            prefix: new HarmonyMethod(typeof(EnchantmentChanges), nameof(BeforeApply)),
            postfix: new HarmonyMethod(typeof(EnchantmentChanges), nameof(AfterApply)));
        // Combat copies clone the modified keywords and cost, without
        // invoking OnEnchant again. Carry the same immutable delta over.
        harmony.Patch(AccessTools.Method(typeof(CardModel), "DeepCloneFields"),
            prefix: new HarmonyMethod(typeof(EnchantmentChanges), nameof(BeforeCopy)),
            postfix: new HarmonyMethod(typeof(EnchantmentChanges), nameof(AfterCopy)));
    }

    // Early development decks may carry this permanent workshop roll. Redirect only
    // the retired Scar ID, without registering another enchantment or editing the save.
    private static void LoadLegacySteady(ref SerializableEnchantment save)
    {
        if (save.Id is not { Entry: "SCAR-MEMORY_RUNE" } id) return;
        var steady = ModelDb.Enchantment<Steady>().Id;
        if (id.Category == steady.Category)
            save = new SerializableEnchantment { Id = steady, Amount = save.Amount };
    }

    private static void BeforeApply(EnchantmentModel __instance, out Snapshot? __state)
    {
        __state = null;
        if (__instance is not (TitanRune or Steady or Goopy or RoyallyApproved or SoulsPower or TezcatarasEmber)
            || !__instance.HasCard) return;
        var card = __instance.Card;
        __state = new(card.GetKeywordsWithSources(KeywordSources.Local).ToArray(),
            card.EnergyCost.GetWithModifiers(CostModifiers.None));
    }

    private static void AfterApply(EnchantmentModel __instance, Snapshot? __state)
    {
        if (__state == null) return;
        var card = __instance.Card;
        var current = card.GetKeywordsWithSources(KeywordSources.Local);
        Changes.TryAdd(__instance, new(current.Except(__state.Keywords).ToArray(),
            __state.Keywords.Except(current).ToArray(),
            card.EnergyCost.GetWithModifiers(CostModifiers.None) - __state.Cost));
    }

    private static void BeforeCopy(CardModel __instance, out Delta? __state)
    {
        __state = null;
        if (__instance.Enchantment is { } original) Changes.TryGetValue(original, out __state);
    }

    private static void AfterCopy(CardModel __instance, Delta? __state)
    {
        if (__state != null && __instance.Enchantment is { } copy) Changes.TryAdd(copy, __state);
    }

    internal static void Undo(CardModel card, EnchantmentModel removed)
    {
        if (Changes.TryGetValue(removed, out var delta))
        {
            foreach (var keyword in delta.Added) card.RemoveKeyword(keyword);
            foreach (var keyword in delta.Removed) card.AddKeyword(keyword);
            if (delta.Cost != 0)
                card.EnergyCost.SetCustomBaseCost(Math.Max(0, card.EnergyCost.GetWithModifiers(CostModifiers.None) - delta.Cost));
        }
        card.DynamicVars.RecalculateForUpgradeOrEnchant();
    }
}
