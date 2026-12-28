using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Ancients;
using MegaCrit.Sts2.Core.Models.Events;
using MegaCrit.Sts2.Core.Entities.Characters;
using MegaCrit.Sts2.Core.Modding;

namespace Scar;

[ModInitializer(nameof(Initialize))]
public static class Entry
{
    // BaseLib discovers concrete models, prefixes their IDs and registers [Pool] members.
    public static void Initialize()
    {
        RuneTags.Install();
        ArchitectEnding.Install();
        TemporaryInkVisuals.Install();
        EnergyLayout.Install();
        BattleMotion.Install();
        GD.Print("[Scar] Loaded Scar The Tattooist v0.1.0");
    }
}

// Without a character-specific dialogue, the game correctly offers Proceed
// but WinRun reads Dialogue.EndAttackers unconditionally. Supply only the
// missing data and let the original event handle victory and synchronization.
internal static class ArchitectEnding
{
    internal static void Install() =>
        new Harmony("scar.architect").Patch(AccessTools.Method(typeof(TheArchitect), "WinRun"),
            prefix: new HarmonyMethod(typeof(ArchitectEnding), nameof(EnsureDialogue)));

    private static void EnsureDialogue(TheArchitect __instance, ref AncientDialogue? ____dialogue)
    {
        // The constructor requires an SFX entry. No line is spoken on Proceed.
        if (__instance.Owner?.Character is Tattooist && ____dialogue == null)
            ____dialogue = new AncientDialogue("") { EndAttackers = ArchitectAttackers.None };
    }
}

public sealed class Tattooist : PlaceholderCharacterModel
{
    public override Color NameColor => new("A8F9EC");
    public override CharacterGender Gender => CharacterGender.Neutral;
    public override float DeathAnimTime => 1.54f;
    public override CustomEnergyCounter? CustomEnergyCounter => new CustomEnergyCounter(
        layer => layer == 1 ? "res://Scar/images/InkCounter.png" : "res://Scar/images/ClearLayer.png",
        new Color("071324"), new Color("57EFDC"));
    public override BaseLib.Patches.UI.RelicIconData CustomYummyCookie => new(
        "res://Scar/images/InkCookie.png", "res://Scar/images/InkCookie.png", "res://Scar/images/InkCookie_outline.png");
    public override int StartingHp => 74;
    public override CardPoolModel CardPool => ModelDb.CardPool<InkCards>();
    public override RelicPoolModel RelicPool => ModelDb.RelicPool<InkRelics>();
    public override PotionPoolModel PotionPool => ModelDb.PotionPool<InkPotions>();

    public override IEnumerable<CardModel> StartingDeck =>
    [
        ModelDb.Card<NeedleStrike>(), ModelDb.Card<NeedleStrike>(),
        ModelDb.Card<NeedleStrike>(), ModelDb.Card<NeedleStrike>(), ModelDb.Card<NeedleStrike>(),
        ModelDb.Card<Defend>(), ModelDb.Card<Defend>(), ModelDb.Card<Defend>(),
        ModelDb.Card<Defend>(), ModelDb.Card<Linework>()
    ];

    public override IReadOnlyList<RelicModel> StartingRelics => [ModelDb.Relic<StarlitNib>()];

    // BaseLib converts each PackedScene into its corresponding game node type.
    public override string CustomVisualPath => "res://Scar/battle.tscn";
    public override string CustomRestSiteAnimPath => "res://Scar/camp.tscn";
    public override string CustomMerchantAnimPath => "res://Scar/shop.tscn";
    public override string CustomCharacterSelectBg => "res://Scar/select.tscn";
    public override string CustomIconPath => "res://Scar/icon.tscn";
    public override string CustomIconTexturePath => "res://Scar/images/face.png";
    public override string CustomIconOutlineTexturePath => "res://Scar/images/face_outline.png";
    public override string CustomCharacterSelectIconPath => "res://Scar/images/select.png";
    public override string CustomCharacterSelectLockedIconPath => CustomCharacterSelectIconPath;
    public override string CustomMapMarkerPath => "res://Scar/images/marker.png";
}

public sealed class InkCards : CustomCardPoolModel
{
    public override string Title => "Scar";
    public override string BigEnergyIconPath => "res://Scar/images/InkEnergy.png";
    public override string TextEnergyIconPath => "res://Scar/images/InkEnergyText.png";
    public override bool IsColorless => false;
    public override Color ShaderColor => new("55418A");
    public override Color DeckEntryCardColor => new("95E7F3");
    public override Color EnergyOutlineColor => new("301944");
}

public sealed class InkRelics : CustomRelicPoolModel
{
    public override string BigEnergyIconPath => "res://Scar/images/InkEnergy.png";
    public override string TextEnergyIconPath => "res://Scar/images/InkEnergyText.png";
}

public sealed class InkPotions : CustomPotionPoolModel
{
    public override string BigEnergyIconPath => "res://Scar/images/InkEnergy.png";
    public override string TextEnergyIconPath => "res://Scar/images/InkEnergyText.png";
}
