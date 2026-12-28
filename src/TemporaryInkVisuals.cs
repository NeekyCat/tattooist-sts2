using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Entities.Enchantments;

namespace Scar;

internal static class TemporaryInkVisuals
{
    private const string Name = "ScarFleetingInk";

    public static void Install()
    {
        var harmony = new Harmony("scar.temporary-ink");
        harmony.Patch(AccessTools.PropertyGetter(typeof(EnchantmentModel), nameof(EnchantmentModel.HoverTip)),
            postfix: new HarmonyMethod(typeof(TemporaryInkVisuals), nameof(ShowDuration)));
        // Both a card refresh and a live StatusChanged event call this method.
        harmony.Patch(AccessTools.Method(typeof(NCard), "SetEnchantmentStatus"),
            postfix: new HarmonyMethod(typeof(TemporaryInkVisuals), nameof(Refresh)));
    }

    private static readonly ConditionalWeakTable<CardModel, object> CombatPreviews = new();
    internal static void MarkCombatPreview(CardModel card) => CombatPreviews.GetOrCreateValue(card);

    private static void ShowDuration(EnchantmentModel __instance, ref HoverTip __result)
    {
        if (!__instance.HasCard) return;
        var card = __instance.Card;
        if (card.Enchantment != __instance || !(Temporary(card) || CombatPreviews.TryGetValue(card, out _))) return;
        // Use the fully formatted tooltip, including amounts and inline energy.
        // Spent enchantments lose their glow but still expire with this combat.
        var duration = new LocString("enchantments", "SCAR-TEMPORARY_INK.duration").GetFormattedText();
        __result = new HoverTip(__instance.Title, __result.Description + "\n" + duration, __result.Icon);
    }

    private static readonly ConditionalWeakTable<CardModel, object> Cleared = new();
    internal static void MarkCleared(CardModel card)
    {
        if (card.DeckVersion?.Enchantment != null) Cleared.GetOrCreateValue(card);
    }

    internal static bool Temporary(CardModel? card) =>
        card is { IsMutable: true, Enchantment: not null, IsEnchantmentPreview: false } &&
        card.Pile?.IsCombatPile == true && card.Owner?.Character is Tattooist &&
        (card.DeckVersion?.Enchantment == null || Cleared.TryGetValue(card, out _));

    internal static bool ShowHalo(CardModel? card) =>
        Temporary(card) && card!.Enchantment!.Status == EnchantmentStatus.Normal;

    // Keep the halo on the enchantment icon. It follows the card's transform
    // without changing its shader, hitbox, Ethereal state or numeric label.
    private static void Refresh(NCard __instance, TextureRect ____enchantmentIcon)
    {
        var icon = ____enchantmentIcon;
        if (!GodotObject.IsInstanceValid(icon)) return;
        var halo = icon.GetNodeOrNull<Node2D>(Name);
        if (!ShowHalo(__instance.Model))
        {
            if (halo != null) halo.Visible = false;
            return;
        }
        if (halo != null)
        {
            halo.Visible = true;
            return;
        }
        halo = new Node2D { Name = Name };
        icon.AddChild(halo);
        var span = icon.Size;
        if (span.X < 1 || span.Y < 1) span = new Vector2(46, 46);
        halo.Position = span * 0.5f;
        float radius = Math.Min(span.X, span.Y) * 0.55f;
        for (var i = 0; i < 3; i++)
        {
            var stroke = new Line2D { Width = Math.Max(1.5f, radius * 0.085f), Antialiased = true,
                DefaultColor = new Color("68ffec"), BeginCapMode = Line2D.LineCapMode.Round,
                EndCapMode = Line2D.LineCapMode.Round };
            float theta = Mathf.Tau * i / 3;
            for (int j = 0; j <= 14; ++j)
                stroke.AddPoint(Vector2.FromAngle(theta + j * 0.093f) * (radius + 0.16f * j));
            halo.AddChild(stroke);
            var spark = new Polygon2D { Color = new Color("fff1aa"), Position = Vector2.FromAngle(theta + 1.62f) * (radius + 2),
                Polygon = [new(0,-3),new(1.8f,0),new(0,3),new(-1.8f,0)] };
            halo.AddChild(spark);
        }
        // Card previews can be built before the control enters the scene tree.
        if (halo.IsInsideTree()) Animate(halo);
        else halo.Ready += () => Animate(halo);
    }

    private static void Animate(Node2D halo)
    {
        var spin = halo.CreateTween().SetLoops();
        spin.TweenProperty(halo, "rotation", Mathf.Tau, 4.6).From(0f);
        var pulse = halo.CreateTween().SetLoops().SetTrans(Tween.TransitionType.Sine);
        pulse.TweenProperty(halo, "modulate:a", 0.42f, 0.85);
        pulse.TweenProperty(halo, "modulate:a", 1f, 0.85);
    }
}
