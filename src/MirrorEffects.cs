using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;

namespace Scar;

public sealed class OverpaintPower : InkPower
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Factor", 2)];
    public override Task AfterPowerAmountChanged(PlayerChoiceContext ctx, PowerModel power, decimal amount, Creature? applier, CardModel? cardSource)
    {
        if (power == this) DynamicVars["Factor"].BaseValue = Amount + 1;
        return Task.CompletedTask;
    }

    internal static int MultiplierFor(EnchantmentModel enchantment)
    {
        if (!enchantment.HasCard || !enchantment.Card.IsMutable || enchantment.Card.Pile?.IsCombatPile != true)
            return 1;
        return 1 + enchantment.Card.Owner.Creature.GetPowerAmount<OverpaintPower>();
    }

    // Keep conditional effects (first use, attack-only bonuses) in the native model.
    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? cardPlay) =>
        dealer == Owner && cardSource?.Enchantment is Sharp or Vigorous or TezcatarasEmber
            ? Amount * cardSource.Enchantment.EnchantDamageAdditive(amount, props) : 0;
    public override decimal ModifyBlockAdditive(Creature target, decimal block, ValueProp props, CardModel? cardSource, CardPlay? cardPlay) =>
        target == Owner && props.IsPoweredCardOrMonsterMoveBlock() && cardSource?.Enchantment is Nimble nimble
            ? Amount * nimble.EnchantBlockAdditive(block) : 0;
}

// Change the value at the point where the vanilla enchantment consumes it.
// Replaying OnPlay would consume Artifact more than once, reapply Dexterity
// and make first-play rewards depend on the ordering of combat hooks.
internal static class MirrorEffects
{
    public static void Install(Harmony harmony)
    {
        foreach (var type in new[] { typeof(Spiral), typeof(Glam) })
            harmony.Patch(AccessTools.Method(type, "EnchantPlayCount"),
                postfix: new HarmonyMethod(typeof(MirrorEffects), nameof(Replays)));
        foreach (var type in new[] { typeof(Instinct), typeof(Corrupted) })
            harmony.Patch(AccessTools.Method(type, "EnchantDamageMultiplicative"),
                postfix: new HarmonyMethod(typeof(MirrorEffects), nameof(Damage)));
        foreach (var type in new[] { typeof(Momentum), typeof(Swift), typeof(Sown), typeof(Adroit),
                     typeof(Inky), typeof(Goopy), typeof(SlumberingEssence) })
        {
            string method = type == typeof(Goopy) ? "AfterCardPlayed" :
                type == typeof(SlumberingEssence) ? "BeforeFlush" : "OnPlay";
            var original = AccessTools.Method(type, method);
            harmony.Patch(AccessTools.AsyncMoveNext(original) ?? original,
                transpiler: new HarmonyMethod(typeof(MirrorEffects), nameof(ScaleValues)));
        }
    }

    private static void Replays(EnchantmentModel __instance, int originalPlayCount, ref int __result) =>
        __result = originalPlayCount + (__result - originalPlayCount) * OverpaintPower.MultiplierFor(__instance);

    private static void Damage(EnchantmentModel __instance, ref decimal __result)
    {
        if (__result <= 1) return;
        int factor = OverpaintPower.MultiplierFor(__instance);
        __result = __instance is Corrupted ? 1 + (__result - 1) * factor : __result * factor;
    }

    private static int ScaleInt(int value, EnchantmentModel source) => value * OverpaintPower.MultiplierFor(source);
    private static decimal ScaleDecimal(decimal value, EnchantmentModel source) => value * OverpaintPower.MultiplierFor(source);
    private static BlockVar ScaleBlock(BlockVar value, EnchantmentModel source)
    {
        int factor = OverpaintPower.MultiplierFor(source);
        return factor == 1 ? value : new BlockVar(value.BaseValue * factor, value.Props);
    }

    private static IEnumerable<CodeInstruction> ScaleValues(IEnumerable<CodeInstruction> instructions, MethodBase original)
    {
        var owner = original.DeclaringType!;
        var stateField = original.Name == "MoveNext" ? AccessTools.Field(owner, "<>4__this") : null;
        var type = stateField?.FieldType ?? owner;
        var ops = instructions.ToList();
        for (int i = 0; i < ops.Count; i++)
        {
            var op = ops[i];
            yield return op;
            string? scale = null;
            var getter = (op.operand as MethodInfo)?.Name;
            if (type == typeof(Adroit) && getter == "get_Block") scale = nameof(ScaleBlock);
            if (type == typeof(Inky) && getter == "get_BaseValue") scale = nameof(ScaleDecimal);
            if ((type == typeof(Momentum) || type == typeof(Swift) || type == typeof(Sown)) &&
                getter == "get_Amount") scale = nameof(ScaleInt);
            if (type == typeof(Goopy) && op.opcode == OpCodes.Ldc_I4_1 && i+1 < ops.Count && ops[i+1].opcode == OpCodes.Add)
                scale = nameof(ScaleInt);
            if (type == typeof(SlumberingEssence) && op.opcode == OpCodes.Ldc_I4_M1) scale = nameof(ScaleInt);
            if (scale == null) continue;
            yield return new CodeInstruction(OpCodes.Ldarg_0);
            if (stateField != null) yield return new CodeInstruction(OpCodes.Ldfld, stateField);
            yield return CodeInstruction.Call(typeof(MirrorEffects), scale);
        }
    }
}
