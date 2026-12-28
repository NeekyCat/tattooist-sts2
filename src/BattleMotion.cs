using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Screens.GameOverScreen;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens.Shops;

namespace Scar;

// BaseLib supplies the death, hurt and revive triggers for non-Spine characters.
// Skills and powers don't necessarily issue a native Cast trigger, so begin
// their animation at the play hook. This never blocks the game action queue.
internal static class BattleMotion
{
    internal static void Install()
    {
        var harmony = new Harmony("scar.abandon");
        harmony.Patch(AccessTools.Method(typeof(NGameOverScreen), "MoveCreaturesToDifferentLayerAndDisableUi"),
            postfix: new HarmonyMethod(typeof(BattleMotion), nameof(PlayAbandonDefeat)));
        // Converted shop scenes may have a wrapper between NMerchantCharacter
        // and Visuals. Never pass Scar's Node2D to the native Spine binding.
        harmony.Patch(AccessTools.Method(typeof(NMerchantCharacter), "_Ready"),
            prefix: new HarmonyMethod(typeof(BattleMotion), nameof(ShopReady)) { priority = Priority.First });
        harmony.Patch(AccessTools.Method(typeof(NMerchantCharacter), "PlayAnimation"),
            prefix: new HarmonyMethod(typeof(BattleMotion), nameof(ShopAnimation)) { priority = Priority.First });
    }

    private static Sprite2D? ShopSprite(NMerchantCharacter actor) =>
        actor.FindChild("Visuals", true, false) is Sprite2D sprite && sprite.HasMeta("scar_shop") ? sprite : null;

    private static bool ShopReady(NMerchantCharacter __instance) => ShopSprite(__instance) == null;

    private static bool ShopAnimation(NMerchantCharacter __instance, string anim)
    {
        if (ShopSprite(__instance) is not { } sprite) return true;
        if (anim == "die") PlayDefeat(sprite);
        return false;
    }

    // Game over can reuse the combat or shop actor, or create fresh visuals
    // and request a Spine death directly. Only Scar's sprites carry this marker.
    private static void PlayAbandonDefeat(Control ____creatureContainer)
    {
        if (!RunManager.Instance.IsAbandoned) return;
        foreach (var node in ____creatureContainer.FindChildren("Visuals", "Sprite2D", true, false))
        {
            if (node is not Sprite2D sprite || !sprite.HasMeta("scar_defeat")) continue;
            PlayDefeat(sprite);
        }
    }

    private static void PlayDefeat(Sprite2D sprite)
    {
        var player = sprite.GetNodeOrNull<AnimationPlayer>("AnimationPlayer");
        if (player == null || !player.HasAnimation("die")) return;
        if (player.CurrentAnimation == "die" || sprite.SelfModulate.A <= 0.001f) return;
        player.Play("die");
        player.Advance(0);
    }

    public static void Start(CardPlay play)
    {
        var owner = play.Player.Creature;
        if (owner.IsDead) return;
        var visuals = NCombatRoom.Instance?.GetCreatureNode(owner)?.Visuals;
        var animation = visuals?.GetNodeOrNull<AnimationPlayer>("Visuals/AnimationPlayer");
        if (animation == null || !animation.IsInsideTree()) return;
        var name = play.Card.Type == CardType.Attack ? "attack" : "cast";
        if (animation.CurrentAnimation == name) animation.Stop();
        animation.Play(name);
    }
}
