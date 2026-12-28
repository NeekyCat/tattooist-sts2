using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace Scar;

internal static class EnergyLayout
{
    // Card controls are pooled. Save their original layout only while they
    // display Scar's drop, including the pivot used by card animations.
    private sealed record Layout(float Left, float Top, float Right, float Bottom, Vector2 Pivot);
    private static readonly ConditionalWeakTable<TextureRect, Layout> Original = new();
    private sealed record LabelLayout(float Top, float Bottom);
    private static readonly ConditionalWeakTable<Control, LabelLayout> Labels = new();
    internal const float CardPadding = 4f;
    internal const float CardLift = 7f;
    internal const float CounterLift = 14f;

    public static void Install()
    {
        var harmony = new Harmony("scar.energy-layout");
        harmony.Patch(AccessTools.Method(typeof(NCard), "Reload"),
            postfix: new HarmonyMethod(typeof(EnergyLayout), nameof(CardIcon)));
        harmony.Patch(AccessTools.Method(typeof(NEnergyCounter), "_Ready"),
            postfix: new HarmonyMethod(typeof(EnergyLayout), nameof(Counter)));
    }

    private static void CardIcon(NCard __instance, TextureRect ____energyIcon, Control ____energyLabel)
    {
        var icon = ____energyIcon;
        if (!GodotObject.IsInstanceValid(icon)) return;
        bool scar = __instance.Model is InkCard || icon.Texture?.ResourcePath == "res://Scar/images/InkEnergy.png";
        if (!Original.TryGetValue(icon, out var layout))
        {
            if (!scar) return;
            layout = new Layout(icon.OffsetLeft, icon.OffsetTop, icon.OffsetRight, icon.OffsetBottom, icon.PivotOffset);
            Original.Add(icon, layout);
        }
        float extra = scar ? CardPadding : 0;
        // Align the round part of the drop to the number, ignoring the pointed tip.
        float lift = scar ? CardLift : 0;
        // FitWidth derives its minimum width from the intermediate height.
        // Suspend it until all four edges have been updated.
        var expand = icon.ExpandMode;
        icon.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
        icon.OffsetLeft = layout.Left - extra;
        icon.OffsetTop = layout.Top - extra - lift;
        icon.OffsetRight = layout.Right + extra;
        icon.OffsetBottom = layout.Bottom + extra - lift;
        icon.ExpandMode = expand;
        icon.PivotOffset = layout.Pivot + new Vector2(extra, extra + lift);
        var label = ____energyLabel;
        if (GodotObject.IsInstanceValid(label) && icon.IsAncestorOf(label))
        {
            var original = Labels.GetValue(label, c => new LabelLayout(c.OffsetTop, c.OffsetBottom));
            label.OffsetTop = original.Top + lift;
            label.OffsetBottom = original.Bottom + lift;
            if (!scar) Labels.Remove(label);
        }
        if (!scar) Original.Remove(icon);
    }

    private static void Counter(NEnergyCounter __instance, Player ____player)
    {
        if (____player?.Character is not Tattooist) return;
        // BaseLib creates a full-rect Layer1 for the stationary background.
        // Leave the number, VFX, tooltip hit area and the other layers in place.
        if (__instance.FindChild("Layer1", true, false) is TextureRect drop)
        {
            drop.OffsetTop = -CounterLift;
            drop.OffsetBottom = -CounterLift;
        }
    }
}
