using UltimateStrike = MegaCrit.Sts2.Core.Models.Cards.UltimateStrike;
using MysticLighter = MegaCrit.Sts2.Core.Models.Relics.MysticLighter;
using DustyTome = MegaCrit.Sts2.Core.Models.Relics.DustyTome;
using YummyCookie = MegaCrit.Sts2.Core.Models.Relics.YummyCookie;
using TheArchitect = MegaCrit.Sts2.Core.Models.Events.TheArchitect;
using MegaCrit.Sts2.Core.Entities.Ancients;
using MegaCrit.Sts2.Core.Runs;
using IronWave = MegaCrit.Sts2.Core.Models.Cards.IronWave;
using Enlightenment = MegaCrit.Sts2.Core.Models.Cards.Enlightenment;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Saves.Managers;
using RunSaves = MegaCrit.Sts2.Core.Saves.Runs;
using DeprecatedRelic = MegaCrit.Sts2.Core.Models.Relics.DeprecatedRelic;
using DeprecatedCard = MegaCrit.Sts2.Core.Models.Cards.DeprecatedCard;
using System.Runtime.CompilerServices;
using Whirlwind = MegaCrit.Sts2.Core.Models.Cards.Whirlwind;
using SneckoEye = MegaCrit.Sts2.Core.Models.Relics.SneckoEye;
using MegaCrit.Sts2.Core.Localization;
using Scar;
using BaseLib.Hooks;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Entities.Enchantments;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Entities.RestSite;
using MegaCrit.Sts2.Core.ValueProps;
using MegaCrit.Sts2.Core.Models.Enchantments;
using MegaCrit.Sts2.Core.Hooks;
using BaseLib.Patches.Content;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.TestSupport;
using MegaCrit.Sts2.Core.Unlocks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Models.Monsters.Mocks;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Debug;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.CardSelection;
using System.Text.Json;
using System.Text.RegularExpressions;

void Check(bool condition, string label)
{
    if (!condition) throw new Exception(label);
    Console.WriteLine("PASS " + label);
}

TestMode.IsOn = true;
LocalizationChecks.Validate(args.FirstOrDefault());
using (var file = File.OpenRead("Scar.json"))
{
    var manifest = ModManifest.ReadFromStream(file, out var errors)!;
    Check(errors == null && manifest.id == "Scar" && manifest.hasDll && manifest.hasPck &&
          manifest.dependencies!.Single().id == "BaseLib" &&
          SemanticVersion.FromString(manifest.minGameVersion!).Equals(new SemanticVersion(0,115,0)), "game manifest");
}
var harmony = new Harmony("scar.tests");
harmony.CreateClassProcessor(typeof(PrefixIdPatch)).Patch();
harmony.CreateClassProcessor(typeof(PrefixIdPatch).Assembly.GetType("BaseLib.Patches.Content.AddCustomCharacters")!).Patch();
AccessTools.Method(typeof(Entry).Assembly.GetType("Scar.RuneTags"), "Install").Invoke(null, null);
AccessTools.Method(typeof(Entry).Assembly.GetType("Scar.BattleMotion"), "Install").Invoke(null, null);
var moveToGameOver = AccessTools.Method(typeof(MegaCrit.Sts2.Core.Nodes.Screens.GameOverScreen.NGameOverScreen),
    "MoveCreaturesToDifferentLayerAndDisableUi");
Check(Harmony.GetPatchInfo(moveToGameOver).Postfixes.Any(p=>p.owner=="scar.abandon"),
    "Abandon defeat hook installed on the native game over screen");
foreach (var method in new[]{"_Ready","PlayAnimation"})
{
    var shopMethod=AccessTools.Method(typeof(MegaCrit.Sts2.Core.Nodes.Screens.Shops.NMerchantCharacter),method);
    Check(Harmony.GetPatchInfo(shopMethod).Prefixes.Any(p=>p.owner=="scar.abandon" && p.priority==Priority.First),
        $"Scar's merchant sprite intercepts {method} before the native Spine binding");
}
var types = typeof(Tattooist).Assembly.GetTypes().Where(t => !t.IsAbstract && t.IsSubclassOf(typeof(AbstractModel))).ToArray();
ModelDb.Init(types);
var scar = ModelDb.Character<Tattooist>();
Check(scar.Id.Entry == "SCAR-TATTOOIST", "BaseLib ID prefix");
Check(scar.CustomVisualPath == "res://Scar/battle.tscn" &&
    scar.CustomMerchantAnimPath == "res://Scar/shop.tscn" &&
    scar.CustomRestSiteAnimPath == "res://Scar/camp.tscn", "Scar battle, merchant and seated rest site scenes");
Check(scar.CustomCharacterSelectBg == "res://Scar/select.tscn" &&
    scar.CustomCharacterSelectIconPath == "res://Scar/images/select.png" &&
    scar.CustomCharacterSelectLockedIconPath == scar.CustomCharacterSelectIconPath &&
    scar.CustomIconPath == "res://Scar/icon.tscn" &&
    scar.CustomIconTexturePath == "res://Scar/images/face.png" &&
    scar.CustomIconOutlineTexturePath == "res://Scar/images/face_outline.png" &&
    scar.CustomMapMarkerPath == "res://Scar/images/marker.png", "Scar character selection, HUD, collection and map artwork bindings");
Check(scar.CustomEnergyCounter is {} counter && counter.LayerImagePath(1).EndsWith("InkCounter.png") &&
    scar.CardPool is InkCards {BigEnergyIconPath:"res://Scar/images/InkEnergy.png",TextEnergyIconPath:"res://Scar/images/InkEnergyText.png"},
    "black drop paths for combat, card and text energy");
Check(scar.StartingDeck.Count() == 10 && scar.StartingRelics.Single() is StarlitNib, "starting inventory");
var cards = scar.CardPool.AllCards.ToArray();
var played = new HashSet<Type>();
Check(cards.Length == 82 && cards.Distinct().Count() == 82, "82 unique cards");
foreach (var (rarity, count) in new[] { (CardRarity.Basic, 3), (CardRarity.Common, 17), (CardRarity.Uncommon, 35), (CardRarity.Rare, 25), (CardRarity.Ancient, 2) })
    Check(cards.Count(c => c.Rarity == rarity) == count, $"{rarity} x{count}");
Check(scar.RelicPool.AllRelics.Count() == 4 &&
      scar.RelicPool.AllRelics.Single(r=>r.Rarity==RelicRarity.Rare) is PocketAtelier &&
      scar.RelicPool.AllRelics.Single(r=>r.Rarity==RelicRarity.Shop) is EchoPrism &&
      scar.RelicPool.AllRelics.All(r=>r is EchoPrism or PocketAtelier or StarlitNib or CelestialNib),
      "four relics, with Echo Prism the only shop relic");
Check(ModelDb.Card<Apprentice>().Rarity == CardRarity.Uncommon && ModelDb.Card<BindingCut>().Rarity == CardRarity.Common,
      "First Principles is uncommon and Languid Strokes is common");
Check(scar.PotionPool.AllPotions.Single() is AstralInk, "rare potion registered");
Check(types.Count(t => t.IsSubclassOf(typeof(EnchantmentModel))) == 13 &&
    types.All(t=>t.Name is not ("SpringScript" or "SpringRune" or "RiftRune" or "DuskRune")), "13 custom enchantments, retired runes removed");
Check(scar.StartingDeck.Count(c => c is NeedleStrike) == 5 && scar.StartingDeck.Count(c => c is Defend) == 4 &&
    scar.StartingDeck.Count(c => c is Linework) == 1 && ModelDb.Card<SharedKnot>().Rarity == CardRarity.Common &&
    scar.StartingDeck.All(c => c.Rarity == CardRarity.Basic), "starting deck 5/4/1, Binding is common");
Check(scar.CardPool is InkCards { SeenByDefault:false } && scar.RelicPool is InkRelics { SeenByDefault:false } &&
    scar.PotionPool is InkPotions { SeenByDefault:false }, "Scar leaves cards, relics and potions to normal discovery");
var jaCards = JsonSerializer.Deserialize<Dictionary<string,string>>(File.ReadAllText("Scar/localization/jpn/cards.json"))!;
var jaRunes = JsonSerializer.Deserialize<Dictionary<string,string>>(File.ReadAllText("Scar/localization/jpn/enchantments.json"))!;
Check(jaCards["SCAR-LIQUID_FORM.title"] == "回帰" &&
    jaCards["SCAR-SHARD.description"] == "すべての敵に{Damage:diff()}ダメージを与える。" &&
    jaCards["SCAR-VEIL.description"].StartsWith("{Block:diff()}[gold]ブロック[/gold]を得る。\n[gold]捨て札[/gold]のカードを1枚[gold]山札[/gold]の一番上に置く。") &&
    jaCards["SCAR-VEIL.selectionScreenPrompt"] == "山札の一番上に置くカードを1枚選ぶ。",
    "Japanese Reversion, Dramatic Entrance and Cosmic Indifference wording");
Check(jaCards["SCAR-TIGER_CLAW.title"]=="分裂撃" && jaCards["SCAR-SHARED_CRACKS.title"]=="痛み分け" &&
    jaCards["SCAR-VEIL.title"]=="代謝" && jaCards["SCAR-SHATTERPROOF.title"]=="ひび接ぎ" &&
    jaRunes["SCAR-SPARK_RUNE.title"]=="招集" && jaCards["SCAR-SPARK_SCRIPT.description"].Contains("[purple]招集[/purple]"),
    "Renamed cards and Muster keep their original IDs");
Check(jaCards["SCAR-PAPER_CRANE.description"].EndsWith("[purple]巧妙[/purple]を[gold]エンチャント[/gold]する。") &&
    jaCards["SCAR-TIGER_CLAW.description"] == "{Damage:diff()}ダメージを{HitCount:diff()}回与える。" &&
    jaCards["SCAR-PALE_STRIKE.description"].EndsWith("もう1回プレイする。"), "Japanese Kifuda, multi-hit and extra play patterns");
Check(jaRunes["SCAR-GRACE_RUNE.description"] == "各戦闘で初めてプレイした時、[gold]敏捷[/gold][blue]{Amount}[/blue]を得る。" &&
    jaRunes["SCAR-GRACE_RUNE.extraCardText"] == "初めてプレイした時、[gold]敏捷[/gold]{Amount}を得る。", "Swift-style tooltip and in-card text");
Check(jaRunes["SCAR-MIRROR_RUNE.title"] == "悪化" && jaCards["SCAR-MIRROR_SCRIPT.description"].Contains("[purple]悪化[/purple]") &&
    jaCards["SCAR-FACSIMILE.title"] == "複写" && jaCards["SCAR-MANA_SIPHON.title"] == "魔力吸収",
    "Aggravation and Facsimile have distinct Japanese names");
foreach(var t in new[] {typeof(DeprecatedCard),typeof(DeprecatedEnchantment),typeof(DeprecatedRelic),typeof(Corrupted),typeof(PerfectFit),typeof(Slither),typeof(SoulsPower),typeof(Steady),typeof(Vigorous),
    typeof(UltimateStrike),typeof(ConstrictPower),typeof(SlowPower),typeof(PlatingPower),typeof(Enlightenment),typeof(Whirlwind),typeof(SneckoEye),typeof(ConfusedPower),
    typeof(MysticLighter),typeof(IronWave),typeof(RoyallyApproved),typeof(TezcatarasEmber),typeof(Spiral),typeof(SlipperyPower),typeof(Momentum),typeof(Inky),typeof(Sown),typeof(Instinct),typeof(Glam),typeof(Goopy),typeof(SlumberingEssence),typeof(Sharp),typeof(Adroit),typeof(Swift),typeof(Nimble),typeof(ArtifactPower),
    typeof(PoisonPower),typeof(DoomPower),typeof(FrailPower),typeof(StrengthPower),typeof(DexterityPower),typeof(WeakPower),typeof(VulnerablePower),typeof(MockAttackMonster)})
    ModelDb.Inject(t);
foreach (var lang in new[] { "jpn", "eng" })
{
    var potionText = JsonSerializer.Deserialize<Dictionary<string,string>>(File.ReadAllText($"Scar/localization/{lang}/potions.json"))!;
    var cardText = JsonSerializer.Deserialize<Dictionary<string,string>>(File.ReadAllText($"Scar/localization/{lang}/cards.json"))!;
    Check(cardText["SCAR-EDGE_SCRIPT.title"] == (lang=="jpn" ? "刻印のストライク" : "Inscribed Strike"),lang+" Inscribed Strike title");
    Check(cardText["SCAR-PRISMATIC_INK.title"] == (lang=="jpn" ? "必要のインク" : "Ink of Requirement") &&
        cardText["SCAR-BURNT_OFFERING.title"] == (lang=="jpn" ? "流転" : "Transmigration"), lang+" renamed skills retain their save IDs");
    var runeText = JsonSerializer.Deserialize<Dictionary<string,string>>(File.ReadAllText($"Scar/localization/{lang}/enchantments.json"))!;
    Check(new[]{"description", "extraCardText"}.All(key => !runeText["SCAR-TITAN_RUNE."+key].Contains("X")) &&
        cardText["SCAR-IRON_CARAPACE.title"] == (lang=="jpn" ? "ハリボテ" : "Paper Shell") &&
        cardText["SCAR-TOXIC_QUILLS.title"] == (lang=="jpn" ? "返報" : "Reprisal"), lang + " names and compact Giant Star text");
    Check(!runeText.Keys.Any(k=>k.StartsWith("SCAR-MEMORY_RUNE.")) &&
        cardText["SCAR-MEMORY_SCRIPT.description"].Contains(lang=="jpn" ? "[purple]安定性[/purple]" : "[purple]Steady[/purple]"),
        lang + " Indelible Line uses the native Steady name and the retired enchantment has no text");
    Check(potionText["SCAR-ASTRAL_INK.description"] == (lang=="jpn"
        ? "[gold]手札[/gold]のカードを1枚選ぶ。\nこの戦闘中、ランダムな3つの[gold]エンチャント[/gold]から1つを選んで付与する。"
        : "Choose a card in your [gold]Hand[/gold].\nChoose 1 of 3 random Enchantments to give it this combat.") &&
        cardText["SCAR-LOST_ALPHABET.description"].Contains(lang=="jpn" ? "[gold]捨て札[/gold]" : "discard pile"),
        lang + " Nebula Ink targets the hand, Lost Alphabet still targets discard");
    foreach (var group in new[] { "cards", "characters", "relics", "powers", "enchantments", "potions" })
    {
        var table = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText($"Scar/localization/{lang}/{group}.json"))!;
        foreach (var type in types)
        {
            var id = ModelDb.GetId(type);
            if (id.Category.ToLowerInvariant() + "s" != group) continue;
            if (!table.ContainsKey(id.Entry + ".title")) throw new Exception("Missing " + id);
            if (type == typeof(ManaSiphon) && string.IsNullOrWhiteSpace(table[id.Entry + ".selectionScreenPrompt"]))
                throw new Exception("Missing Siphon prompt");
            var text = table[id.Entry + ".description"];
            if (ModelDb.GetById<AbstractModel>(id) is not CardModel card) continue;
            foreach (Match match in Regex.Matches(text, @"\{(\w+):"))
                if (match.Groups[1].Value is not ("InCombat" or "IfUpgraded")) _ = card.DynamicVars[match.Groups[1].Value];
        }
    }
    Check(true, lang + " localization keys and dynamic variables");
}
Check(ModelDb.Card<Linework>().GetTranscendenceTransformedCard() is PrimeScript { Rarity: CardRarity.Ancient } &&
      ModelDb.Relic<StarlitNib>().GetUpgradeReplacement() is CelestialNib { Rarity: RelicRarity.Ancient }, "Ancient Tooth and Touch of Orobas replacements");
var patchAssembly = typeof(PrefixIdPatch).Assembly;
var upgradePatch = patchAssembly.GetType("BaseLib.Patches.Content.StarterUpgradePatches")!;
harmony.CreateClassProcessor(upgradePatch).Patch();
ModelDb.Inject(typeof(MegaCrit.Sts2.Core.Models.Relics.TouchOfOrobas));
Check(ModelDb.Relic<MegaCrit.Sts2.Core.Models.Relics.TouchOfOrobas>().GetUpgradedStarterRelic(ModelDb.Relic<StarlitNib>()) is CelestialNib,
    "Touch of Orobas resolves the upgraded nib through BaseLib");
var ancientPatch=patchAssembly.GetType("BaseLib.Patches.Content.ArchaicToothTranscendenceUpgradesPatch")!;
var lookup=new Dictionary<ModelId,CardModel>();
// The test ModelDb omits all base-game character pools. Supply the same
// Scar card sequence the registration patch would enumerate in a full run.
var cache=AccessTools.Field(typeof(ModelDb),"_allCards");
var oldCache=cache.GetValue(null);
try
{
    cache.SetValue(null,cards);
    AccessTools.Method(ancientPatch,"AddTranscendenceUpgradeForCustomCharacters").Invoke(null,[lookup]);
}
finally { cache.SetValue(null,oldCache); }
Check(lookup.TryGetValue(ModelDb.Card<Linework>().Id,out var prime) && prime is PrimeScript,
    "BaseLib registers the ancient upgrade for Linework");
var catalog = new List<object>();
object Describe(CardModel card) => new {
    Cost = card.EnergyCost.CostsX ? "X" : card.EnergyCost.GetWithModifiers(CostModifiers.None).ToString(),
    Values = card.DynamicVars.ToDictionary(x => x.Key, x => x.Value.IntValue),
    Exhaust = card.Keywords.Contains(CardKeyword.Exhaust)
};
foreach (var original in cards)
{
    var card = original.ToMutable();
    _ = card.DynamicVars;
    card.UpgradeInternal(true);
    card.FinalizeUpgradeInternal();
    catalog.Add(new { Id=card.Id.Entry, Type=card.Type.ToString(), Rarity=card.Rarity.ToString(), Base=Describe(original), Plus=Describe(card) });
    if (card is LostAlphabet)
        Check(original.Keywords.Contains(CardKeyword.Exhaust) && !card.Keywords.Contains(CardKeyword.Exhaust), card.Id.Entry + " removes Exhaust on upgrade");
    if (card is Mastery)
        Check(!original.Keywords.Contains(CardKeyword.Innate) && card.Keywords.Contains(CardKeyword.Innate) &&
              card.EnergyCost.Canonical==1 && card.EnergyCost.GetWithModifiers(CostModifiers.None)==1, "Mastery+ adds Innate and stays at cost 1");
    if (card is Mastery or ResonantInk or UnfinishedWill)
        Check(card is { Type: CardType.Power, Rarity: CardRarity.Rare }, card.Id.Entry + " joins the rare power pool");
    if (card is ThornCrown or LiquidForm or UnfinishedWill or ResonantInk or Shatterproof)
        Check(original.EnergyCost.GetWithModifiers(CostModifiers.None) == 2 && card.EnergyCost.GetWithModifiers(CostModifiers.None) == 1,
            card.Id.Entry + " upgrades from 2 to 1 energy");
    if (card is TitanScript)
        Check(original.EnergyCost.GetWithModifiers(CostModifiers.None) == 1 && card.EnergyCost.GetWithModifiers(CostModifiers.None) == 0,
            "Triple Invocation still upgrades from 1 to 0 energy");
    if (card is EdgeScript)
        Check(new[]{original,card}.All(c => c is { Type: CardType.Attack, Rarity: CardRarity.Uncommon, TargetType: TargetType.AnyEnemy }
            && c.EnergyCost.GetWithModifiers(CostModifiers.None)==1 && c.Tags.Contains(CardTag.Strike)
            && !c.Keywords.Contains(CardKeyword.Exhaust)) && original.DynamicVars.Damage.IntValue==9 && card.DynamicVars.Damage.IntValue==12
            && jaCards["SCAR-EDGE_SCRIPT.title"]=="刻印のストライク",
            "Inscribed Strike retains its save ID, costs 1, has Strike and deals 9/12 without Exhaust");
    if (card is BurningCharm or Shatterproof or DexterScript or MightScript or HeartScript or FinalVerse or TitanScript or LostPages
        or MirrorScript or MemoryScript or FeatherScript or Spatter
        or TwinOath or GuardScript or ThornCrown or BurntOffering or StoneGaze or PrismaticInk)
        Check(original.Keywords.Contains(CardKeyword.Exhaust) && card.Keywords.Contains(CardKeyword.Exhaust), card.Id.Entry + " Exhaust before and after upgrade");
    if (card is MirrorScript or MemoryScript or FeatherScript or SpiteShell)
        Check(original.EnergyCost.GetWithModifiers(CostModifiers.None) == (card is SpiteShell ? 2 : 1) &&
              card.EnergyCost.GetWithModifiers(CostModifiers.None) == (card is SpiteShell ? 1 : 0),
            card.Id.Entry + " retains the existing energy upgrade");
    if (!card.IsUpgraded || original.IsUpgraded) throw new Exception(original.Id.Entry);
}
Directory.CreateDirectory(".local");
File.WriteAllText(".local/catalog.json",JsonSerializer.Serialize(catalog));
var layoutType=typeof(Entry).Assembly.GetType("Scar.EnergyLayout")!;
var cardPadding=(float)AccessTools.Field(layoutType,"CardPadding").GetRawConstantValue()!;
var cardLift=(float)AccessTools.Field(layoutType,"CardLift").GetRawConstantValue()!;
var counterLift=(float)AccessTools.Field(layoutType,"CounterLift").GetRawConstantValue()!;
Check(AccessTools.Method(typeof(NCard),"Reload") != null &&
    AccessTools.Field(typeof(NCard),"_energyIcon")?.FieldType==typeof(Godot.TextureRect) &&
    typeof(Godot.Control).IsAssignableFrom(AccessTools.Field(typeof(NCard),"_energyLabel")?.FieldType) &&
    AccessTools.Method(typeof(NCard),"SetEnchantmentStatus")?.GetParameters().Single().ParameterType==typeof(EnchantmentStatus) &&
    AccessTools.Field(typeof(NCard),"_enchantmentIcon")?.FieldType==typeof(Godot.TextureRect) &&
    AccessTools.Method(typeof(NEnergyCounter),"_Ready") != null &&
    AccessTools.Field(typeof(NEnergyCounter),"_player")?.FieldType==typeof(Player),"UI hook targets and field bindings match game DLL");
File.WriteAllText(".local/ui-layout.json",JsonSerializer.Serialize(new {cardPadding,cardLift,counterLift,deathTime=scar.DeathAnimTime}));
Check(true, "82 upgrades leave originals unchanged");
// Avoid SaveManager and the native platform API in this offline test process.
var ctor = typeof(Player).GetConstructors(System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Single();
var player = (Player)ctor.Invoke([scar, 1UL, 74, 74, 3, 99, 3, 0, new MegaCrit.Sts2.Core.Runs.RelicGrabBag(),
    new UnlockState([], [], 0), null, null, null, null, null]);
AccessTools.Method(typeof(Player), "PopulateStartingDeck").Invoke(player, null);
// A normal run binds deck cards to the player after creating the starting deck.
foreach (var c in player.Deck.Cards) c.Owner ??= player;
player.ResetCombatState();
var combat = new CombatState();
combat.AddPlayer(player);
var hand = player.PlayerCombatState!.Hand;
var ctx = new ThrowingPlayerChoiceContext();
var self = player.Creature;
ModelDb.Inject(typeof(YummyCookie));
var cookiePatch=patchAssembly.GetType("BaseLib.Patches.UI.RelicImageOverridePatch")!;
harmony.CreateClassProcessor(cookiePatch).Patch();
AccessTools.Method(patchAssembly.GetType("BaseLib.Patches.Content.CustomContentDictionary")!, "AddCharacter").Invoke(null,[scar]);
var cookie=(YummyCookie)ModelDb.Relic<YummyCookie>().ToMutable();
cookie.Owner = player;
Check(cookie.PackedIconPath=="res://Scar/images/InkCookie.png" &&
    (string)AccessTools.PropertyGetter(typeof(RelicModel),"BigIconPath").Invoke(cookie,null)! == cookie.PackedIconPath &&
    (string)AccessTools.PropertyGetter(typeof(RelicModel),"PackedIconOutlinePath").Invoke(cookie,null)! == "res://Scar/images/InkCookie_outline.png",
    "BaseLib resolves Scar's small, large and outline Yummy Cookie images");
// The console has no HUD. Supply deterministic hand choices and an active combat flag.
harmony.Patch(AccessTools.Method(typeof(CardSelectCmd), nameof(CardSelectCmd.FromHand)),
    prefix: new HarmonyMethod(typeof(Offline), nameof(Offline.Choose)));
harmony.Patch(AccessTools.Method(typeof(CardSelectCmd), nameof(CardSelectCmd.FromDeckGeneric)),
    prefix: new HarmonyMethod(typeof(Offline), nameof(Offline.Deck)));
harmony.Patch(AccessTools.PropertyGetter(typeof(CombatManager), nameof(CombatManager.IsInProgress)),
    prefix: new HarmonyMethod(typeof(Offline), nameof(Offline.InCombat)));

async Task Play(CardModel card, Creature? target = null, int count = 1, int index = 0)
{
    var play = new CardPlay { Card = card, Player = player, Target = target, Resources = default,
        IsAutoPlay = false, ResultPile = PileType.Discard, PlayCount = count, PlayIndex = index };
    var oldPile = card.Pile;
    oldPile?.RemoveInternal(card, silent: true);
    player.PlayerCombatState!.PlayPile.AddInternal(card, silent: true);
    await Hook.BeforeCardPlayed(combat, play);
    await (Task)AccessTools.Method(card.GetType(), "OnPlay").Invoke(card, [ctx, play])!;
    if (card.Enchantment != null) await card.Enchantment.OnPlay(ctx, play);
    await Hook.AfterCardPlayed(combat, ctx, play);
    player.PlayerCombatState.PlayPile.RemoveInternal(card, silent: true);
    oldPile?.AddInternal(card, silent: true);
    if (card is InkCard) played.Add(card.GetType());
}

harmony.Patch(AccessTools.Method(typeof(CardSelectCmd), nameof(CardSelectCmd.FromChooseACardScreen)),
    prefix: new HarmonyMethod(typeof(Offline), nameof(Offline.Preview)));
harmony.Patch(AccessTools.Method(typeof(CardSelectCmd),nameof(CardSelectCmd.FromSimpleGrid)),
    prefix: new HarmonyMethod(typeof(Offline),nameof(Offline.Grid)));
harmony.Patch(AccessTools.Method(typeof(CardSelectCmd), nameof(CardSelectCmd.FromCombatPile),
    [typeof(PlayerChoiceContext), typeof(CardPile), typeof(Player), typeof(CardSelectorPrefs)]),
    prefix: new HarmonyMethod(typeof(Offline), nameof(Offline.CombatPile)));
var drawPile = player.PlayerCombatState.DrawPile;
var draw = AccessTools.Method(typeof(CardPileCmd), "DrawInternal");
var moveNext = AccessTools.AsyncMoveNext(draw);
harmony.Patch(moveNext, transpiler: new HarmonyMethod(typeof(Offline), nameof(Offline.SilenceDraw)));

for(int i=0;i<80;i++) drawPile.AddInternal(combat.CreateCard<Defend>(player), silent:true);
var dummy = combat.CreateCreature(ModelDb.Monster<MockAttackMonster>().ToMutable(), CombatSide.Enemy, null);
combat.AddCreature(dummy);
dummy.SetMaxHpInternal(100000);
dummy.SetCurrentHpInternal(100000);
var dummyHp = dummy.CurrentHp;

void EmptyHand()
{
    foreach (var card in hand.Cards.ToArray())
    {
        hand.RemoveInternal(card, silent: true);
        drawPile.AddInternal(card, silent: true);
    }
}
T InHand<T>() where T : CardModel
{
    var card = combat.CreateCard<T>(player);
    hand.AddInternal(card, silent: true);
    return card;
}


T Plus<T>() where T : CardModel
{
    var card=combat.CreateCard<T>(player);
    card.UpgradeInternal(true);
    card.FinalizeUpgradeInternal();
    return card;
}
void Imprint<T>(CardModel card,int amount=1) where T : EnchantmentModel =>
    CardCmd.Enchant(ModelDb.Enchantment<T>().ToMutable(),card,amount);
// Resolve the count in the same pile as OnPlayWrapper. The game's own method
// combines native enchantment replays, card-specific bonuses and other hooks.
async Task<int> ResolvePlays(CardModel card)
{
    var pile = player.PlayerCombatState!.PlayPile;
    hand.RemoveInternal(card, silent:true);
    pile.AddInternal(card,silent:true);
    int count = await (Task<int>)AccessTools.Method(typeof(CardModel), "GeneratePlayCount").Invoke(card,[combat,dummy])!;
    pile.RemoveInternal(card,silent:true);
    hand.AddInternal(card,silent:true);
    for (int i=0;i<count;i++) await Play(card,dummy,count,i);
    return count;
}
bool HasHalo(CardModel card) => (bool)AccessTools.Method(typeof(Entry).Assembly.GetType("Scar.TemporaryInkVisuals"),"ShowHalo")
    .Invoke(null,[card])!;
// Use the game's formatting engine with Scar's own localization tables.
var locManager = (LocManager)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(LocManager));
AccessTools.PropertySetter(typeof(LocManager), "Instance").Invoke(null, [locManager]);
AccessTools.Method(typeof(LocManager), "LoadLocFormatters").Invoke(locManager, null);
var translations = new Dictionary<string,LocTable>();
AccessTools.Field(typeof(LocManager), "_tables").SetValue(locManager, translations);
var cardTables = LocalizationChecks.Cultures.Keys.ToDictionary(lang => lang, lang => LocalizationChecks.Read(lang, "cards"));
var enCards = cardTables["eng"];
string RenderCard(CardModel card, bool inCombat, bool japanese = true) =>
    RenderLocalized(card, inCombat, japanese ? "jpn" : "eng");
void SetCardLanguage(string lang)
{
    var culture = System.Globalization.CultureInfo.GetCultureInfo(LocalizationChecks.Cultures[lang]);
    AccessTools.PropertySetter(typeof(LocManager), "CultureInfo").Invoke(locManager, [culture]);
    AccessTools.PropertySetter(typeof(LocManager), "Language").Invoke(locManager, [lang]);
    translations["cards"] = new LocTable("cards", cardTables[lang], null);
}
string RenderLocalized(CardModel card, bool inCombat, string lang)
{
    SetCardLanguage(lang);
    var description = card.Description;
    card.DynamicVars.AddTo(description);
    description.Add("energyPrefix", "scar");
    description.Add("InCombat", inCombat);
    description.Add(new MegaCrit.Sts2.Core.Localization.DynamicVars.IfUpgradedVar(
        card.IsUpgraded ? UpgradeDisplay.Upgraded : UpgradeDisplay.Normal));
    return Regex.Replace(description.GetFormattedText(), @"\[[^\]]+\]", "");
}
decimal PreviewValue(CardModel card, string name, Creature? target = null)
{
    card.UpdateDynamicVarPreview(CardPreviewMode.Normal, target, card.DynamicVars);
    return card.DynamicVars[name].PreviewValue;
}
void CheckDisplay(CardModel card, string key, int amount, string ja, string en, Creature? target = null)
{
    var actual = PreviewValue(card, key, target);
    foreach (var lang in new[] { "zhs", "kor" })
    {
        string collection = RenderLocalized(card, false, lang);
        string combatText = RenderLocalized(card, true, lang);
        string suffix = combatText[collection.Length..];
        int[] values = card is ThornCrown ? [amount, (int)card.DynamicVars.CalculatedBlock.PreviewValue] : [amount];
        if (!combatText.StartsWith(collection, StringComparison.Ordinal) || !suffix.StartsWith(lang == "zhs" ? "\n（" : "\n(") ||
            !suffix.EndsWith(lang == "zhs" ? "）" : ")") || !Regex.Matches(suffix, @"\d+").Select(m => int.Parse(m.Value)).SequenceEqual(values))
            throw new Exception($"{lang} {card.Id.Entry}: expected {amount} in combat only, got {combatText}");
    }
    string jpText = RenderCard(card, true), enText = RenderCard(card, true, false);
    Check(actual == amount && jpText.EndsWith("\n(" + ja + ")") && enText.EndsWith("\n(" + en + ")") &&
          !RenderCard(card, false).Contains('(') && !RenderCard(card, false, false).Contains('('),
          $"{card.Id.Entry} combat display {actual} | {jpText.Split('\n').Last()} | {enText.Split('\n').Last()}");
}

foreach (bool upgraded in new[] { false, true })
{
    var binding = upgraded ? Plus<BindingCut>() : combat.CreateCard<BindingCut>(player);
    var blight = upgraded ? Plus<SharedBlight>() : combat.CreateCard<SharedBlight>(player);
    var inscription = upgraded ? Plus<GhostBlade>() : combat.CreateCard<GhostBlade>(player);
    var craft = upgraded ? Plus<Runesmith>() : combat.CreateCard<Runesmith>(player);
    int drawCount = upgraded ? 2 : 1, stacks = upgraded ? 3 : 2, sharp = upgraded ? 10 : 8;
    Check(jaCards[binding.Id.Entry+".title"]=="気だるい筆致" && enCards[binding.Id.Entry+".title"]=="Languid Strokes" &&
          RenderCard(binding,true)==$"カードを{drawCount}枚引く。\n脱力1を得る。\n脱力{drawCount}を付与する。" &&
          RenderCard(binding,true,false).StartsWith(upgraded ? "Draw 2 cards." : "Draw 1 card."),
          $"Languid Strokes keeps its ID, draw and Weak text (upgraded={upgraded})");
    var defiance = upgraded ? Plus<SpiteShell>() : combat.CreateCard<SpiteShell>(player);
    Check(RenderCard(defiance,true)=="デバフを受けるたび、3ブロックを得る。" &&
          RenderCard(defiance,true,false)=="Whenever you receive a debuff, gain 3 Block.",
          $"Defiance shows 3 Block in both languages (upgraded={upgraded})");
    var lightWings = upgraded ? Plus<FeatherShield>() : combat.CreateCard<FeatherShield>(player);
    int expectedBlock = upgraded ? 9 : 6;
    Check(RenderCard(lightWings,true)==$"{expectedBlock}ブロックを得る。\nこの戦闘中、手札のブロックを得るスキル1枚に身軽5をエンチャントする。\nそのカードはエセリアルを得る。" &&
          RenderCard(lightWings,true,false).StartsWith($"Gain {expectedBlock} Block."),
          $"Light Wings shows {expectedBlock} Block in both languages");
    Check(RenderCard(blight,true)==$"脱力1と弱体1を得る。\nすべての敵に脱力{stacks}と弱体{stacks}を付与する。" &&
          RenderCard(blight,true,false).EndsWith($"Apply {stacks} Weak and {stacks} Vulnerable to ALL enemies."),
          $"Shared Blight uses Shockwave wording (upgraded={upgraded})");
    Check(jaCards["SCAR-GHOST_BLADE.title"]=="即席の刻印" &&
          RenderCard(inscription,true)==$"{sharp}ダメージを与える。\nこの戦闘中、手札のアタック1枚に鋭利{sharp}をエンチャントする。\nそのカードは廃棄を得る。" &&
          RenderCard(inscription,true,false).Contains($"Sharp {sharp} and Exhaust"),
          $"Improvised Inscription shows matching damage, Sharp and Exhaust (upgraded={upgraded})");
    int runecraftCount = upgraded ? 3 : 2;
    Check(RenderCard(craft,true).Contains($"ランダムな{runecraftCount}つのエンチャントから1つ") &&
          RenderCard(craft,true,false).Contains($"1 of {runecraftCount} random Enchantments"), $"Runecraft text offers {runecraftCount} options");
}
async Task CheckUnfazed(bool upgraded)
{
    var card = upgraded ? Plus<Unfazed>() : combat.CreateCard<Unfazed>(player);
    Check(card.Type==CardType.Power && card.Rarity==CardRarity.Rare && card.EnergyCost.GetWithModifiers(CostModifiers.None)==1 &&
          card.Keywords.Contains(CardKeyword.Innate)==upgraded && RenderCard(card,true).Contains("弱体状態でも") &&
          RenderCard(card,true,false).Contains("while Vulnerable"), $"Unfazed costs 1, Innate only on upgrade ({upgraded})");
    int initial = self.CurrentHp;
    if (upgraded) await Play(card);
    await PowerCmd.Apply<VulnerablePower>(ctx,self,2,dummy,null);
    if (!upgraded)
    {
        await CreatureCmd.Damage(ctx,self,4,ValueProp.Move,dummy);
        Check(initial-self.CurrentHp==6,"Vulnerable normally increases incoming 4 to 6");
        await Play(card);
    }
    int before = self.CurrentHp;
    await CreatureCmd.Damage(ctx,self,4,ValueProp.Move,dummy);
    Check(before-self.CurrentHp==4 && self.GetPowerAmount<VulnerablePower>()==2 && InkLedger.Debuffed(player) &&
          self.GetPower<UnfazedPower>()?.StackType==MegaCrit.Sts2.Core.Entities.Powers.PowerStackType.Single,
          $"Unfazed ignores only the multiplier, retaining Vulnerable and its trigger (power first={upgraded})");
    var reprisal = InHand<ToxicQuills>();
    var thorns = InHand<ThornCrown>();
    CheckDisplay(reprisal,"CalculatedHits",2,"攻撃回数は2回","Hits 2 times",dummy);
    CheckCrown(thorns,15,15);
    await PowerCmd.Apply<VulnerablePower>(ctx,dummy,1,self,null);
    Check(PreviewValue(InHand<Shard>(),"Damage",dummy)==15, "Enemy Vulnerable remains fully effective");
    await PowerCmd.Remove(dummy.GetPower<VulnerablePower>()!);
    await PowerCmd.Apply<WeakPower>(ctx,dummy,2,self,null);
    before=self.CurrentHp;
    await CreatureCmd.Damage(ctx,self,4,ValueProp.Move,dummy);
    Check(before-self.CurrentHp==3, "Unfazed retains the attacker's Weak penalty");
    await PowerCmd.Remove(dummy.GetPower<WeakPower>()!);
    foreach (string lang in LocalizationChecks.Cultures.Keys)
    {
        var local = JsonSerializer.Deserialize<Dictionary<string,string>>(File.ReadAllText($"Scar/localization/{lang}/powers.json"))!;
        translations["powers"] = new LocTable("powers",local,null);
        var tip = self.GetPower<VulnerablePower>()!.SmartDescription;
        tip.Add("Amount",2);
        Check(tip.LocEntryKey=="SCAR-UNFAZED_POWER.vulnerable" && tip.GetFormattedText().Contains("[blue]2[/blue]") &&
              tip.GetFormattedText().Contains(local["SCAR-UNFAZED_POWER.title"]), lang+" Unfazed keeps Vulnerable duration visible");
    }
    await PowerCmd.Remove(self.GetPower<UnfazedPower>()!);
    before=self.CurrentHp;
    await CreatureCmd.Damage(ctx,self,4,ValueProp.Move,dummy);
    Check(before-self.CurrentHp==6, "Vulnerable applies normally after Unfazed is removed");
    await PowerCmd.Remove(self.GetPower<VulnerablePower>()!);
    self.SetCurrentHpInternal(initial);
    EmptyHand();
}
await CheckUnfazed(false);
await CheckUnfazed(true);
foreach (bool upgraded in new[] { false, true })
{
    var blood = upgraded ? Plus<VantomBlood>() : combat.CreateCard<VantomBlood>(player);
    int factor = upgraded ? 3 : 2;
    Check(blood.Type==CardType.Power && blood.Rarity==CardRarity.Ancient && blood.EnergyCost.GetWithModifiers(CostModifiers.None)==3 &&
        RenderCard(blood,true)==$"この戦闘中、得るバフの数値が{factor}倍になる。\nスリップ1と筋力1を得る。" &&
        RenderCard(blood,true,false).Contains($"{factor} times"), $"Vantom Blood costs 3 and displays x{factor}");
    await PowerCmd.Apply<StrengthPower>(ctx,self,2,self,null);
    await Play(blood);
    Check(self.GetPowerAmount<SlipperyPower>()==factor && self.GetPowerAmount<StrengthPower>()==2+factor &&
        self.GetPower<VantomBloodPower>()!.DynamicVars["Factor"].IntValue==factor,
        $"Vantom Blood grants {factor} Slippery and Strength immediately without multiplying existing buffs");
    await PowerCmd.Apply<StrengthPower>(ctx,self,2,self,null);
    await PowerCmd.Apply<DexterityPower>(ctx,self,1,dummy,null);
    await PowerCmd.Apply<WeakPower>(ctx,self,1,self,null);
    await PowerCmd.Apply<StrengthPower>(ctx,dummy,1,dummy,null);
    Check(self.GetPowerAmount<StrengthPower>()==2+factor*3 && self.GetPowerAmount<DexterityPower>()==factor &&
        self.GetPowerAmount<WeakPower>()==1 && dummy.GetPowerAmount<StrengthPower>()==1,
        $"Vantom x{factor} scales incoming buffs including existing stacks but not Weak or enemy Strength");
    await PowerCmd.Decrement(self.GetPower<SlipperyPower>()!);
    Check(self.GetPowerAmount<SlipperyPower>()==factor-1, "Vantom does not amplify charge consumption");
    await Play(combat.CreateCard<LiquidForm>(player));
    Check(self.GetPowerAmount<SlipperyPower>()==factor*2-1, "Vantom amplifies Slippery from Reversion");
    await Play(combat.CreateCard<VantomBlood>(player));
    Check(self.GetPower<VantomBloodPower>()!.DisplayAmount==factor+1 && self.GetPowerAmount<SlipperyPower>()==factor*3,
        "Extra Vantom Blood increases the multiplier additively before its Slippery");
    await PowerCmd.Remove(self.GetPower<VantomBloodPower>()!);
    await PowerCmd.Remove(self.GetPower<StrengthPower>()!);
    await PowerCmd.Remove(self.GetPower<DexterityPower>()!);
    await PowerCmd.Remove(self.GetPower<SlipperyPower>()!);
    await PowerCmd.Remove(self.GetPower<WeakPower>()!);
    await PowerCmd.Remove(dummy.GetPower<StrengthPower>()!);
}
// The Vantom cases deliberately caused Weak. Start the remaining scenarios
// with a fresh turn so their no-debuff precondition is genuine.
MegaCrit.Sts2.Core.Context.LocalContext.NetId=player.NetId;
await Hook.AfterSideTurnEnd(combat,self.Side,[self]);
MegaCrit.Sts2.Core.Context.LocalContext.NetId=null;
var rain = InHand<ThousandNeedles>();
CheckDisplay(rain, "CalculatedHits", 1, "攻撃回数は1回", "Hits 1 time", dummy);
var rainStart = dummy.CurrentHp;
await Play(rain);
Check(rain.TargetType == TargetType.RandomEnemy && rainStart - dummy.CurrentHp == 5, "Needle Storm starts with one hit");
var runeSample = InHand<Defend>();
Imprint<Steady>(runeSample);
var shieldStart = self.Block;
await Play(runeSample);
await Play(runeSample);
self.LoseBlockInternal(self.Block-shieldStart);
CheckDisplay(rain, "CalculatedHits", 3, "攻撃回数は3回", "Hits 3 times", dummy);
rainStart = dummy.CurrentHp;
await Play(rain);
Check(rainStart - dummy.CurrentHp == 15, "Needle Storm preview includes the first hit and two completed enchanted plays");
Imprint<Steady>(rain);
rain.UpgradeInternal(true);
rain.FinalizeUpgradeInternal();
rainStart = dummy.CurrentHp;
await Play(rain);
Check(rainStart - dummy.CurrentHp == 18 && PreviewValue(rain, "CalculatedHits", dummy)==4,
    "upgraded Needle Storm counts its own enchantment only after resolution");
EmptyHand();
dummyHp = dummy.CurrentHp;

// Facsimile always hits. Copy only the enchantment and its raw amount.
var copySource = InHand<Facsimile>();
var copyTarget = InHand<Shard>();
int selections = Offline.Choices;
await Play(copySource, dummy);
Check(copySource.EnergyCost.Canonical == 1 && dummyHp - dummy.CurrentHp == 9 &&
    copyTarget.Enchantment == null && Offline.Choices == selections, "Facsimile hits for 9 with no enchantment or selection");
EmptyHand();
var incompatible = InHand<Veil>();
var occupied = InHand<Shard>();
Imprint<Steady>(occupied);
var imprintSource = Plus<Facsimile>();
Imprint<Sharp>(imprintSource, 3);
dummyHp = dummy.CurrentHp;
await Play(imprintSource, dummy);
Check(dummyHp - dummy.CurrentHp == 15 && imprintSource.DynamicVars.Damage.IntValue == 12 &&
    Offline.Choices == selections && incompatible.Enchantment == null && occupied.Enchantment is Steady,
    "Facsimile+ hits for 12 plus Sharp 3 even without an eligible target");
var recipient = InHand<Shard>();
var untouched = InHand<Shard>();
await Play(imprintSource, dummy);
Check(recipient.Enchantment is Sharp { Amount: 3 } && imprintSource.Enchantment is Sharp { Amount: 3 } &&
    recipient.Enchantment != imprintSource.Enchantment && HasHalo(recipient) && untouched.Enchantment == null &&
    Offline.Choices == selections + 1, "Facsimile copies Sharp 3 independently to one eligible hand card");
EmptyHand();
var spentSource = InHand<Facsimile>();
Imprint<MirrorRune>(spentSource);
await Play(spentSource, dummy);
var freshTarget = InHand<BindingCut>();
await Play(spentSource, dummy);
Check(spentSource.Enchantment is MirrorRune { Status: EnchantmentStatus.Disabled } &&
    freshTarget.Enchantment is MirrorRune { Status: EnchantmentStatus.Normal } && HasHalo(freshTarget),
    "spent Aggravation gives the recipient its own first-play effect");
EmptyHand();
var drain = InHand<ManaSiphon>();
var unmarked = InHand<Shard>();
var mana = player.PlayerCombatState.Energy;
selections = Offline.Choices;
await Play(drain);
Check(drain.EnergyCost.Canonical == 0 && player.PlayerCombatState.Energy == mana &&
    Offline.Choices == selections, "Mana Siphon has no reward or prompt without a target");
var absorbTarget = InHand<Shard>();
absorbTarget.AddKeyword(CardKeyword.Ethereal);
Imprint<Steady>(absorbTarget);
var secondTarget = InHand<Veil>();
Imprint<Nimble>(secondTarget, 4);
await Play(drain);
Check(player.PlayerCombatState.Energy == mana + 2 && absorbTarget.Enchantment == null &&
    !absorbTarget.Keywords.Contains(CardKeyword.Retain) && absorbTarget.Keywords.Contains(CardKeyword.Ethereal) &&
    secondTarget.Enchantment is Nimble { Amount: 4 } && !HasHalo(absorbTarget),
    "Mana Siphon gains 2, removes only the granted Retain and leaves other cards intact");
await Play(Plus<ManaSiphon>());
Check(player.PlayerCombatState.Energy == mana + 5 && secondTarget.Enchantment == null,
    "Mana Siphon+ gains 3 for one native enchantment");
EmptyHand();
// Use a separate model as the permanent original, with a real combat clone.
var master = ModelDb.Card<Shard>().ToMutable();
master.Owner = player;
Imprint<Steady>(master);
var combatCopy = combat.CloneCard(master);
combatCopy.DeckVersion = master;
hand.AddInternal(combatCopy, silent: true);
Check(!HasHalo(combatCopy) && combatCopy.Keywords.Contains(CardKeyword.Retain), "permanent Steady enters combat intact");
await Play(drain);
Check(combatCopy.Enchantment == null && !combatCopy.Keywords.Contains(CardKeyword.Retain) &&
    master.Enchantment is Steady && master.Keywords.Contains(CardKeyword.Retain),
    "removal affects only the combat clone, including inherited keyword changes");
await Play(imprintSource, dummy);
var nextCombatCopy = combat.CloneCard(master);
Check(combatCopy.Enchantment is Sharp { Amount: 3 } && HasHalo(combatCopy) &&
    nextCombatCopy.Enchantment is Steady && nextCombatCopy.Keywords.Contains(CardKeyword.Retain),
    "the vacated slot accepts temporary ink and the next combat starts with the original rune");
EmptyHand();
var retainBefore = InHand<Shard>();
retainBefore.AddKeyword(CardKeyword.Retain);
Imprint<RoyallyApproved>(retainBefore);
await Play(drain);
Check(retainBefore.Enchantment == null && retainBefore.Keywords.Contains(CardKeyword.Retain) &&
    !retainBefore.Keywords.Contains(CardKeyword.Innate), "Siphon preserves pre-existing Retain when undoing Royal Approval");
EmptyHand();
var emberTarget = InHand<Shard>();
Imprint<TezcatarasEmber>(emberTarget);
await Play(drain);
Check(emberTarget.Enchantment == null && !emberTarget.Keywords.Contains(CardKeyword.Eternal) &&
    emberTarget.EnergyCost.GetWithModifiers(CostModifiers.None) == 1, "Siphon restores base cost and removes Eternal");
EmptyHand();
dummyHp = dummy.CurrentHp;
var plainPale = InHand<PaleStrike>();
Check(await ResolvePlays(plainPale)==1 && dummyHp-dummy.CurrentHp==8,"Ink Strike plain: 1 play, 8 damage");
dummyHp=dummy.CurrentHp;
Imprint<Inky>(plainPale);
Check(await ResolvePlays(plainPale)==2 && dummyHp-dummy.CurrentHp==16 && dummy.GetPowerAmount<WeakPower>()==2,
    "Ink Strike with Inky activates twice");
Check(HasHalo(plainPale) && plainPale.Enchantment!.Status==EnchantmentStatus.Normal, "repeatable enchantment keeps its halo");
await PowerCmd.Remove(dummy.GetPower<WeakPower>()!);
EmptyHand();
var repeatPale=InHand<PaleStrike>();
Check(!ModelDb.Enchantment<Spiral>().CanEnchant(repeatPale), "the ordinary Spiral event still restricts non-basic cards");
var normalPoint=combat.CreateCard<PrimeScript>(player);
dummyHp=dummy.CurrentHp;
await Play(normalPoint,dummy);
Check(repeatPale.Enchantment is Spiral && dummyHp-dummy.CurrentHp==15 && normalPoint.EnergyCost.Canonical==1 &&
    RenderCard(normalPoint,true).Contains("カード1枚にらせん") && RenderCard(normalPoint,true,false).Contains("Enchant 1 card in hand"),
    "Primordial Point costs 1, hits for 15 and applies vanilla Spiral to a non-basic card");
dummyHp=dummy.CurrentHp;
int ledgerAtStart=InkLedger.Played(player);
int paleCount=await ResolvePlays(repeatPale);
Check(paleCount==3 && dummyHp-dummy.CurrentHp==24 && InkLedger.Played(player)==ledgerAtStart+3,
    $"Ink Strike + Spiral: {paleCount} plays, {dummyHp-dummy.CurrentHp} damage, {InkLedger.Played(player)-ledgerAtStart} ledger events");
var plusPale=Plus<PaleStrike>();
hand.AddInternal(plusPale,silent:true);
await Play(combat.CreateCard<PrimeScript>(player),dummy);
dummyHp=dummy.CurrentHp;
Check(await ResolvePlays(plusPale)==3 && dummyHp-dummy.CurrentHp==33, "Ink Strike+ with Spiral: 3 plays, 33 damage");
var firstPale=InHand<PaleStrike>();
Imprint<GraceRune>(firstPale);
int changes=0;
firstPale.Enchantment!.StatusChanged += () => changes++;
Check(HasHalo(firstPale),"unused first-play rune starts active");
Check(await ResolvePlays(firstPale)==2 && self.GetPowerAmount<DexterityPower>()==1 &&
      changes==1 && firstPale.Enchantment.Status==EnchantmentStatus.Disabled && !HasHalo(firstPale),
      "first-play rune signals Disabled once, loses the halo and remains enchanted on replay");
await PowerCmd.Remove(self.GetPower<DexterityPower>()!);
EmptyHand();
dummyHp=dummy.CurrentHp;
var claw=InHand<TigerClaw>();
Check(!InkLedger.Debuffed(player) && await ResolvePlays(claw)==1 && dummyHp-dummy.CurrentHp==6 &&
    claw.DynamicVars.Damage.IntValue==3 && claw.DynamicVars.HitCount.IntValue==2,"Twin Rend deals 3 twice without a debuff");
dummyHp=dummy.CurrentHp;
await Play(Plus<TigerClaw>(),dummy);
Check(dummyHp-dummy.CurrentHp==10,"Twin Rend+ deals 5 twice");
foreach(var improved in new[]{false,true})
{
    EmptyHand();
    var eligibleBlade=InHand<Shard>();
    var language=improved ? Plus<SparkScript>() : combat.CreateCard<SparkScript>(player);
    dummyHp=dummy.CurrentHp;
    await Play(language,dummy);
    int expected=improved?2:1;
    Check(dummyHp-dummy.CurrentHp==(improved?12:10) && dummy.GetPowerAmount<WeakPower>()==expected &&
        dummy.GetPowerAmount<VulnerablePower>()==expected && eligibleBlade.Enchantment is SparkRune {Amount:1},
        $"Old Gremlinish{(improved?"+":"")} damage, Weak, Vulnerable and unchanged Muster");
    await PowerCmd.Remove(dummy.GetPower<WeakPower>()!);
    await PowerCmd.Remove(dummy.GetPower<VulnerablePower>()!);
}
EmptyHand();
dummyHp=dummy.CurrentHp;
var starlight=InHand<Starfall>();
var savedEnergy=player.PlayerCombatState.Energy;
player.PlayerCombatState.Energy=0;
starlight.EnergyCost.CapturedXValue=0;
CheckDisplay(starlight, "CalculatedHits", 0, "攻撃回数は0回", "Hits 0 times", dummy);
await Play(starlight,dummy);
Check(dummyHp==dummy.CurrentHp,"unenhanced X=0 does not attack");
Imprint<Steady>(starlight);
CheckDisplay(starlight, "CalculatedHits", 2, "攻撃回数は2回", "Hits 2 times", dummy);
await Play(starlight,dummy);
Check(dummyHp-dummy.CurrentHp==14,"enchanted X=0 adds two hits");
var highStar=Plus<Starfall>();
hand.AddInternal(highStar,silent:true);
Imprint<Steady>(highStar);
player.PlayerCombatState.Energy=2;
highStar.EnergyCost.CapturedXValue=5;
CheckDisplay(highStar, "CalculatedHits", 4, "攻撃回数は4回", "Hits 4 times", dummy);
highStar.EnergyCost.CapturedXValue=2;
player.PlayerCombatState.Energy=0;
dummyHp=dummy.CurrentHp;
await Play(highStar,dummy);
Check(dummyHp-dummy.CurrentHp==40,"upgraded enchanted X=2 deals four hits of ten");
Check(PreviewValue(highStar, "CalculatedHits", dummy)==2,"Starfall refreshes in hand after spending energy");
player.PlayerCombatState.Energy=savedEnergy;
EmptyHand();
async Task CheckBurdenX()
{
    var state=player.PlayerCombatState!;
    var initialEnergy=state.Energy;
    foreach (var upgraded in new[]{false,true})
    {
        var skill=InHand<PrismaticInk>();
        var attack=upgraded ? Plus<Starfall>() : combat.CreateCard<Starfall>(player);
        hand.AddInternal(attack,silent:true);
        await Play(upgraded ? Plus<BurdenScript>() : combat.CreateCard<BurdenScript>(player),dummy);
        Check(attack.Enchantment is BurdenRune && skill.Enchantment==null && HasHalo(attack) &&
            !ModelDb.Enchantment<BurdenRune>().CanEnchant(skill) && !ModelDb.Enchantment<BurdenRune>().CanEnchant(attack),
            $"Gravity Etching selects X attacks, skips X skills and occupied cards (upgraded={upgraded})");
        foreach(int x in new[]{0,2,4})
        {
            state.Energy=x;
            int damage=upgraded ? 15 : 10;
            Check(attack.EnergyCost.CostsX && attack.EnergyCost.GetAmountToSpend()==x &&
                !attack.Enchantment!.TryModifyEnergyCostInCombat(attack,x,out var costAfter) && costAfter==x &&
                (int)PreviewValue(attack,"Damage",dummy)==damage && PreviewValue(attack,"CalculatedHits",dummy)==x+2,
                $"Burden Starfall X={x} previews {damage} x {x+2} with no surcharge");
            await attack.SpendResources();
            var before=dummy.CurrentHp;
            await Play(attack,dummy);
            Check(state.Energy==0 && attack.ResolveEnergyXValue()==x && before-dummy.CurrentHp==damage*(x+2),
                $"Burden Starfall X={x} pays {x}, deals {before-dummy.CurrentHp} (upgraded={upgraded})");
        }
        EmptyHand();
    }
    var whirlwind=InHand<Whirlwind>();
    await Play(combat.CreateCard<BurdenScript>(player),dummy);
    state.Energy=3;
    await whirlwind.SpendResources();
    var hpBefore=dummy.CurrentHp;
    // The native Whirlwind reads animation speed before attacking. Supply only
    // those preferences so the offline test never opens the platform save store.
    var manager=(SaveManager)RuntimeHelpers.GetUninitializedObject(typeof(SaveManager));
    var prefs=(PrefsSaveManager)RuntimeHelpers.GetUninitializedObject(typeof(PrefsSaveManager));
    AccessTools.Field(typeof(PrefsSaveManager),"<Prefs>k__BackingField").SetValue(prefs, new PrefsSave());
    AccessTools.Field(typeof(SaveManager),"_prefsSaveManager").SetValue(manager,prefs);
    SaveManager.MockInstanceForTesting(manager);
    try { await Play(whirlwind,dummy); }
    finally { SaveManager.ClearInstanceForTesting(); }
    Check(whirlwind.Enchantment is BurdenRune && whirlwind.EnergyCost.CostsX && whirlwind.ResolveEnergyXValue()==3 &&
        state.Energy==0 && hpBefore-dummy.CurrentHp==21, "Burden Whirlwind pays 3 and deals 3 hits of 7");
    EmptyHand();
    state.Energy=initialEnergy;
}
await CheckBurdenX();
async Task CheckTitanRune()
{
    // Check the same cost query and resource payment used by the game, not
    // just the global hook. Local cost setters run before that hook.
    void Price(CardModel card, int cost, string label) =>
        Check(card.EnergyCost.GetWithModifiers(CostModifiers.All) == cost &&
              card.EnergyCost.GetAmountToSpend() == cost && card.EnergyCost.GetResolved() == cost, label);
    var target = InHand<Shard>();
    await Play(combat.CreateCard<TitanScript>(player));
    Price(target,3,"Giant Star sets a normal attack's base cost to 3");
    var lesson = combat.CreateCard<Enlightenment>(player);
    await Play(lesson);
    Price(target,1,"Enlightenment lowers Giant Star to 1");
    player.PlayerCombatState!.Energy=3;
    await target.SpendResources();
    Check(player.PlayerCombatState.Energy==2,"Enlightenment on Giant Star spends exactly one energy");
    target.EnergyCost.AfterCardPlayedCleanup();
    Price(target,3,"Giant Star returns to 3 after using Enlightenment");
    await Play(lesson);
    target.EnergyCost.EndOfTurnCleanup();
    Price(target,3,"Enlightenment also expires at turn end");
    await Play(Plus<Enlightenment>());
    target.EnergyCost.AfterCardPlayedCleanup();
    target.EnergyCost.EndOfTurnCleanup();
    Price(target,1,"Enlightenment+ remains after playing and ending the turn");
    var eye = (SneckoEye)ModelDb.Relic<SneckoEye>().ToMutable();
    player.AddRelicInternal(eye,silent:true);
    await eye.BeforeCombatStart();
    Check(self.HasPower<ConfusedPower>(), "Snecko Eye applies the real Confused power");
    async Task Redraw(CardModel card, int roll)
    {
        eye.SetTestEnergyCostOverride(roll);
        hand.RemoveInternal(card,silent:true);
        drawPile.AddInternal(card,0,silent:true);
        if (await CardPileCmd.Draw(ctx,player)!=card) throw new Exception("Unexpected draw for Giant Star");
    }
    foreach (int roll in new[]{0,2,3,1})
    {
        await Redraw(target,roll);
        Price(target,roll,$"Snecko Eye redraw replaces the previous cost with {roll}");
        player.PlayerCombatState.Energy=4;
        await target.SpendResources();
        Check(player.PlayerCombatState.Energy==4-roll,$"Giant Star pays the Snecko Eye roll of {roll}");
    }
    var prior=InHand<TigerClaw>();
    await Redraw(prior,2);
    Imprint<TitanRune>(prior);
    Price(prior,2,"Confused roll from before enchanting survives on a base-zero attack");
    var xAttack=InHand<Starfall>();
    var whirlwind=InHand<Whirlwind>();
    await Play(combat.CreateCard<TitanScript>(player));
    await Play(combat.CreateCard<TitanScript>(player));
    Check(xAttack.Enchantment is TitanRune && whirlwind.Enchantment is TitanRune &&
        !ModelDb.Enchantment<TitanRune>().CanEnchant(InHand<PrismaticInk>()),"Triple Invocation accepts X attacks only");
    await Redraw(xAttack,3);
    await Redraw(whirlwind,0);
    await Play(lesson);
    player.PlayerCombatState.Energy=2;
    await whirlwind.SpendResources();
    Check(whirlwind.EnergyCost.CostsX && whirlwind.ResolveEnergyXValue()==2 && player.PlayerCombatState.Energy==0 &&
          PreviewValue(whirlwind,"Damage",dummy)==15,"Vanilla Whirlwind remains X with 15 damage per hit");
    foreach (int x in new[]{0,2,4})
    {
        player.PlayerCombatState.Energy=x;
        Check(xAttack.EnergyCost.CostsX && xAttack.EnergyCost.GetAmountToSpend()==x &&
            PreviewValue(xAttack,"CalculatedHits",dummy)==x+2 && PreviewValue(xAttack,"Damage",dummy)==21,
            $"Giant Star Starfall X={x} previews 21 damage x {x+2}");
        await xAttack.SpendResources();
        int before=dummy.CurrentHp;
        await Play(xAttack,dummy);
        Check(player.PlayerCombatState.Energy==0 && xAttack.ResolveEnergyXValue()==x && before-dummy.CurrentHp==(x+2)*21,
            $"Giant Star Starfall pays X={x}, deals {before-dummy.CurrentHp} damage");
    }
    await PowerCmd.Remove(self.GetPower<ConfusedPower>()!);
    player.RemoveRelicInternal(eye,silent:true);
    EmptyHand();
    var original = ModelDb.Card<LooseEnds>().ToMutable();
    original.Owner=player;
    Imprint<TitanRune>(original);
    var copy=combat.CloneCard(original);
    copy.DeckVersion=original;
    hand.AddInternal(copy,silent:true);
    await Play(lesson);
    await Play(combat.CreateCard<ManaSiphon>(player));
    Check(copy.Enchantment==null && copy.EnergyCost.GetWithModifiers(CostModifiers.None)==2 &&
        copy.EnergyCost.GetAmountToSpend()==1 && original.EnergyCost.GetWithModifiers(CostModifiers.None)==3,
        "Siphon on Giant Star restores only the clone's base cost and keeps Enlightenment");
    var reduced=InHand<TripleNeedle>();
    Imprint<TitanRune>(reduced);
    Price(reduced,2,"Triple Needle discounts Giant Star to 2");
    player.PlayerCombatState.Energy=savedEnergy;
}
await CheckTitanRune();
async Task CheckInkRites()
{
    var state=player.PlayerCombatState!;
    var grave=state.DiscardPile;
    var baselineEnergy=state.Energy;
    var baselineBlock=self.Block;
    void CleanPile(CardPile pile)
    {
        foreach(var c in pile.Cards.ToArray())
        {
            pile.RemoveInternal(c,silent:true);
            drawPile.AddInternal(c,silent:true);
        }
    }
    EmptyHand();
    var flipped=InHand<Shard>();
    var mended=Plus<Defend>();
    hand.AddInternal(mended, silent:true);
    foreach (var attack in new[] { combat.CreateCard<Backstroke>(player), Plus<Backstroke>() })
    {
        int before = dummy.CurrentHp, damage = attack.IsUpgraded ? 7 : 5;
        await Play(attack, dummy);
        Check(before - dummy.CurrentHp == 2 * damage && attack.DynamicVars.HitCount.IntValue == 2 &&
            RenderCard(attack, true).StartsWith($"{damage}ダメージを2回与える。") &&
            RenderCard(attack, true, false).StartsWith($"Deal {damage} damage 2 times."), $"Backstroke deals {damage} twice");
    }
    await Play(combat.CreateCard<GildedGuard>(player));
    Check(flipped.Enchantment is ReverseRune && mended.Enchantment is KintsugiRune &&
        !ModelDb.Enchantment<KintsugiRune>().CanEnchant(combat.CreateCard<NeedleStrike>(player)) &&
        !ModelDb.Enchantment<ReverseRune>().CanEnchant(combat.CreateCard<Defend>(player)),
        "Backstroke and Gilded Guard enchant only compatible cards");
    Check(PreviewValue(flipped,"Damage",dummy)==10 && PreviewValue(mended,"Block")==8,
        "Reversal and Kintsugi give no bonus without their debuffs");
    await PowerCmd.Apply<WeakPower>(ctx,self,2,self,null);
    await PowerCmd.Apply<FrailPower>(ctx,self,2,self,null);
    var ordinary=InHand<Shard>();
    var guard=Plus<Defend>();
    hand.AddInternal(guard, silent:true);
    Check((int)PreviewValue(ordinary,"Damage",dummy)==7 && (int)PreviewValue(guard,"Block")==6 &&
          (int)PreviewValue(flipped,"Damage",dummy)==12 && (int)PreviewValue(mended,"Block")==10,
          "Weak and Frail still penalize other cards but give +25% on engraved cards");
    int hp=dummy.CurrentHp, block=self.Block;
    await Play(flipped,dummy);
    await Play(mended);
    Check(hp-dummy.CurrentHp==12 && self.Block-block==10,"Reversal and Kintsugi match actual damage and Block");
    await Play(combat.CreateCard<Overpaint>(player));
    Check(PreviewValue(flipped,"Damage",dummy)==15 && PreviewValue(mended,"Block")==12,
        "Mirror Form doubles only the positive 25% reversal bonus");
    await PowerCmd.Remove(self.GetPower<OverpaintPower>()!);
    await PowerCmd.Remove(self.GetPower<WeakPower>()!);
    await PowerCmd.Remove(self.GetPower<FrailPower>()!);
    EmptyHand();
    var quills=InHand<ToxicQuills>();
    CheckDisplay(quills,"CalculatedHits",1,"攻撃回数は1回","Hits 1 time",dummy);
    hp=dummy.CurrentHp;
    await Play(quills,dummy);
    Check(hp-dummy.CurrentHp==7,"Reprisal hits once without debuffs");
    foreach(bool up in new[]{false,true})
    {
        EmptyHand();
        var oath=up ? Plus<TwinOath>() : combat.CreateCard<TwinOath>(player);
        state.Energy=0;
        await Play(oath);
        Check(hand.Cards.Count==2 && state.Energy==(up ? 2 : 1) && oath.EnergyCost.GetAmountToSpend()==0 &&
            self.GetPowerAmount<WeakPower>()==1 && self.GetPowerAmount<FrailPower>()==1 &&
            self.GetPowerAmount<VulnerablePower>()==1 && !self.HasPower<EchoPower>(),
            $"Divided Oath gives three separate debuffs, two draws and {state.Energy} energy");
        var volley=up ? Plus<ToxicQuills>() : combat.CreateCard<ToxicQuills>(player);
        await PowerCmd.Apply<FrailPower>(ctx,self,4,self,null);
        hand.AddInternal(volley,silent:true);
        CheckDisplay(volley,"CalculatedHits",4,"攻撃回数は4回","Hits 4 times",dummy);
        hp=dummy.CurrentHp;
        await Play(volley,dummy);
        Check(hp-dummy.CurrentHp==(up ? 24 : 20), $"Three distinct debuffs including Weak deal {hp-dummy.CurrentHp} with Reprisal");
        await PowerCmd.Remove(self.GetPower<WeakPower>()!);
        await PowerCmd.Remove(self.GetPower<FrailPower>()!);
        await PowerCmd.Remove(self.GetPower<VulnerablePower>()!);
        await Play(up ? Plus<IronCarapace>() : combat.CreateCard<IronCarapace>(player));
        Check(self.GetPowerAmount<FrailPower>()==10 && self.GetPowerAmount<PlatingPower>()==(up ? 8 : 6),
            $"Iron Carapace grants Frail 10 and Plating {(up ? 8 : 6)}");
        await PowerCmd.Remove(self.GetPower<FrailPower>()!);
        await PowerCmd.Remove(self.GetPower<PlatingPower>()!);
        EmptyHand();
        var target=InHand<NeedleStrike>();
        var old=Offline.Choices;
        var stroke = up ? Plus<FlourishingStrike>() : combat.CreateCard<FlourishingStrike>(player);
        hp=dummy.CurrentHp;
        await Play(stroke,dummy);
        Check(hp-dummy.CurrentHp==10 && stroke.Tags.Contains(CardTag.Strike) && target.Enchantment is Glam &&
            Offline.Choices==old+(up ? 1 : 0) && target.GetEnchantedReplayCount()==1,
            $"Flourishing Strike hits for 10, applies native Glam, manual selection={up}");
        EmptyHand();
        foreach (int choice in new[]{0,1})
        {
            EmptyHand();
            var wrong=InHand<Defend>();
            var toEtch=InHand<NeedleStrike>();
            hp=dummy.CurrentHp;
            Offline.NextPreviewIndex=choice;
            await Play(up ? Plus<RiftScript>() : combat.CreateCard<RiftScript>(player),dummy);
            Check(hp-dummy.CurrentHp==(up ? 13 : 9) && wrong.Enchantment==null &&
                Offline.LastPreviews.Select(c=>c.Enchantment!.GetType()).SequenceEqual([typeof(Inky),typeof(PollutionRune)]) &&
                Offline.LastPreviews.All(c=>c is NeedleStrike && c.Enchantment!.Amount==1) &&
                toEtch.Enchantment!.Id==Offline.LastPreviews[choice].Enchantment!.Id && toEtch.Enchantment.Amount==1,
                $"Ink Blot choice {choice} applies the selected preview with correct damage (upgraded={up})");
            EmptyHand();
            var dual=InHand<IronWave>();
            Offline.NextPreviewIndex=choice;
            await Play(up ? Plus<Linework>() : combat.CreateCard<Linework>(player),dummy);
            Check(Offline.LastPreviews.Select(c=>c.Enchantment!.GetType()).SequenceEqual([typeof(Sharp),typeof(Nimble)]) &&
                dual.Enchantment!.Id==Offline.LastPreviews[choice].Enchantment!.Id && dual.Enchantment.Amount==(up?4:3),
                $"Runic Point choice {choice} on an attack with Block (upgraded={up})");
        }
        EmptyHand();
        var familiar=InHand<Defend>();
        hp=dummy.CurrentHp;
        await Play(up ? Plus<PaperCrane>() : combat.CreateCard<PaperCrane>(player),dummy);
        Check(hp-dummy.CurrentHp==(up ? 7 : 5) && familiar.Enchantment is Adroit,
            $"Paper Familiar hits for {hp-dummy.CurrentHp} and retains Adroit");
        EmptyHand();
        var shard=up ? Plus<InkShard>() : combat.CreateCard<InkShard>(player);
        hp=dummy.CurrentHp;
        int discarded=grave.Cards.Count;
        await Play(shard,dummy);
        var copy=grave.Cards.Last();
        Check(hp-dummy.CurrentHp==(up ? 7 : 5) && shard.EnergyCost.GetAmountToSpend()==0 && grave.Cards.Count==discarded+1 &&
             copy is InkShard && copy!=shard && copy.IsUpgraded==up && shard.TargetType==TargetType.AllEnemies,
             $"Shard adds an independent copy to discard (upgraded={up})");
        CleanPile(grave);
        // Play() isolates effects; query the game's real destination separately.
        var destination = AccessTools.Method(typeof(CardModel), "GetResultLocationForCardPlay");
        PileType ResultOf(CardModel c) => ((CardLocation)destination.Invoke(c,null)!).pileType;
        var order = up ? Plus<BurningCharm>() : combat.CreateCard<BurningCharm>(player);
        var targetShard = up ? Plus<InkShard>() : combat.CreateCard<InkShard>(player);
        hand.AddInternal(targetShard,silent:true);
        int swiftAmount = up ? 3 : 2;
        await Play(order);
        Check(order.EnergyCost.GetWithModifiers(CostModifiers.None)==0 && ResultOf(order)==PileType.Exhaust &&
              targetShard.Enchantment is Swift && targetShard.Enchantment.Amount==swiftAmount &&
              !targetShard.Keywords.Contains(CardKeyword.Exhaust) && ResultOf(targetShard)==PileType.Discard &&
              RenderCard(order,true)==$"この戦闘中、手札のカード1枚に迅速{swiftAmount}をエンチャントする。" &&
              RenderCard(order,true,false)==$"Enchant a card in hand with Swift {swiftAmount} this combat.",
              $"Burn Order exhausts itself and gives Shard only Swift {swiftAmount}");
        int handBeforeShard=hand.Cards.Count;
        await Play(targetShard);
        var shardCopy=grave.Cards.Single();
        Check(hand.Cards.Count==handBeforeShard+swiftAmount && targetShard.Enchantment!.Status==EnchantmentStatus.Disabled &&
              shardCopy is InkShard && shardCopy.IsUpgraded==up && shardCopy.Enchantment is Swift &&
              shardCopy.Enchantment.Amount==swiftAmount && !shardCopy.Keywords.Contains(CardKeyword.Exhaust) &&
              ResultOf(shardCopy)==PileType.Discard && ResultOf(targetShard)==PileType.Discard,
              $"Swift {swiftAmount} draws once, leaving both original and copied Shard in circulation");
        CleanPile(grave);
        EmptyHand();
        var noTarget=Offline.Choices;
        await Play(order);
        Check(Offline.Choices==noTarget && ResultOf(order)==PileType.Exhaust,
            "Burn Order still exhausts without a legal target");
        var alreadyExhausts=InHand<DexterScript>();
        await Play(order);
        Check(alreadyExhausts.Enchantment is Swift && ResultOf(alreadyExhausts)==PileType.Exhaust,
            "Burn Order preserves a target's existing Exhaust");
        EmptyHand();
        var offering=up ? Plus<BurntOffering>() : combat.CreateCard<BurntOffering>(player);
        var paid=InHand<Defend>();
        var receive=InHand<NeedleStrike>();
        await Play(offering);
        Check(paid.Pile?.Type==PileType.Exhaust && receive.Enchantment!=null && Offline.LastPreviews.Length==3 &&
             receive.Enchantment.Id==Offline.LastPreviews.Last().Enchantment!.Id && offering.EnergyCost.GetAmountToSpend()==(up ? 0 : 1),
             $"Burnt Offering exhausts one card then enchants a different one (upgraded={up})");
        EmptyHand();
        var gaze=up ? Plus<StoneGaze>() : combat.CreateCard<StoneGaze>(player);
        await Play(gaze,dummy);
        var slow=dummy.GetPower<SlowPower>()!;
        await Play(combat.CreateCard<Defend>(player));
        Check(gaze.EnergyCost.GetAmountToSpend()==(up ? 2 : 3) && slow.DisplayAmount==20 &&
             PreviewValue(InHand<Shard>(),"Damage",dummy)==12,"Native Slow counts the casting card and the next play");
        await slow.AfterSideTurnStart(dummy.Side,[dummy],combat);
        Check(slow.DisplayAmount==0 && dummy.HasPower<SlowPower>(),"Slow persists but its damage bonus resets on the enemy turn");
        await PowerCmd.Remove(slow);
    }
    EmptyHand();
    // Balance probes use native combat hooks and rounding.
    await Play(combat.CreateCard<PainJournal>(player));
    await Play(combat.CreateCard<ThunderDrum>(player));
    await Play(combat.CreateCard<SpiteShell>(player));
    hp=dummy.CurrentHp;
    block=self.Block;
    state.Energy=0;
    await Play(Plus<TwinOath>());
    Check(hand.Cards.Count==5 && hp-dummy.CurrentHp==21 && self.Block-block==9 && state.Energy==2,
        $"BALANCE Oath+ with three active powers: {hand.Cards.Count} drawn, {hp-dummy.CurrentHp} AoE, {self.Block-block} Block, {state.Energy} energy");
    await PowerCmd.Remove(self.GetPower<ThunderDrumPower>()!);
    await PowerCmd.Remove(self.GetPower<PainJournalPower>()!);
    await PowerCmd.Remove(self.GetPower<SpiteShellPower>()!);
    await PowerCmd.Remove(self.GetPower<WeakPower>()!);
    await PowerCmd.Remove(self.GetPower<FrailPower>()!);
    await PowerCmd.Remove(self.GetPower<VulnerablePower>()!);
    EmptyHand();
    await Play(combat.CreateCard<IronCarapace>(player));
    var patchUp=Plus<Shatterproof>();
    hand.AddInternal(patchUp,silent:true);
    block=self.Block;
    await Play(patchUp);
    var regularBlock=self.Block-block;
    Imprint<KintsugiRune>(patchUp);
    block=self.Block;
    await Play(patchUp);
    Check(regularBlock==75 && self.Block-block==125,
        $"BALANCE Frail 10 + Mend the Cracks: {regularBlock} normal, {self.Block-block} with Kintsugi");
    await PowerCmd.Remove(self.GetPower<FrailPower>()!);
    await PowerCmd.Remove(self.GetPower<PlatingPower>()!);
    EmptyHand();
    var originalShard=InHand<InkShard>();
    Imprint<Sharp>(originalShard,2);
    await Play(originalShard,dummy);
    var clonedShard=grave.Cards.Single();
    Check(clonedShard is InkShard && clonedShard.Enchantment is Sharp {Amount:2} &&
        !ReferenceEquals(originalShard.Enchantment,clonedShard.Enchantment),
        "BALANCE Native Shard clone preserves Sharp 2 and owns its own enchantment");
    CleanPile(grave);
    EmptyHand();
    Check(RenderCard(Plus<Spatter>(),true).Contains("ランダムな3つ") &&
        RenderCard(combat.CreateCard<Spatter>(player),true).Contains("ランダムなエンチャント") &&
        RenderCard(Plus<FlourishingStrike>(),true).Contains("手札のカード1枚に魅惑") &&
        RenderCard(combat.CreateCard<FlourishingStrike>(player),true).Contains("手札のランダムなカード1枚に魅惑") &&
        !RenderCard(Plus<FlourishingStrike>(),true,false).Contains("random"),
        "Localized choices for Ink Spatter and Flourishing Strike switch on upgrade");
    // There are other Strikes from previous cases in the draw pile.
    var inscribed=InHand<EdgeScript>();
    var tag=InHand<Shard>();
    Imprint<EdgeRune>(tag);
    var inDraw=combat.CreateCard<NeedleStrike>(player);
    drawPile.AddInternal(inDraw,silent:true);
    var inDiscard=combat.CreateCard<FlourishingStrike>(player);
    grave.AddInternal(inDiscard,silent:true);
    var plain=InHand<Defend>();
    var verse=combat.CreateCard<FinalVerse>(player);
    var expected=state.AllCards.Count(c=>c.Pile?.Type is PileType.Hand or PileType.Draw or PileType.Discard && c.Tags.Contains(CardTag.Strike));
    hand.AddInternal(verse,silent:true);
    CheckDisplay(verse,"CalculatedStrength",expected,$"筋力{expected}を得る",$"Gain {expected} Strength");
    await Play(verse);
    var ultimate=hand.Cards.OfType<UltimateStrike>().Single();
    Check(expected>=4 && self.GetPowerAmount<StrengthPower>()==expected && tag.Pile?.Type==PileType.Exhaust &&
        inscribed.Pile?.Type==PileType.Exhaust && inDraw.Pile?.Type==PileType.Exhaust && inDiscard.Pile?.Type==PileType.Exhaust &&
        plain.Pile==hand && !ultimate.IsUpgraded && ultimate.DynamicVars.Damage.IntValue==14 && ultimate.Tags.Contains(CardTag.Strike),
        $"Final Verse exhausts Strikes across three piles before adding a native Ultimate Strike (cost {ultimate.EnergyCost.Canonical})");
    var beforeHit=dummy.CurrentHp;
    await Play(ultimate,dummy);
    Check(beforeHit-dummy.CurrentHp==14+expected,"Generated Ultimate Strike benefits from the Strength just gained");
    var versePlus=Plus<FinalVerse>();
    hand.AddInternal(versePlus,silent:true);
    CheckDisplay(versePlus,"CalculatedStrength",1,"筋力1を得る","Gain 1 Strength");
    await Play(versePlus);
    var upgradedStrike=hand.Cards.OfType<UltimateStrike>().Single();
    Check(self.GetPowerAmount<StrengthPower>()==expected+1 && ultimate.Pile?.Type==PileType.Exhaust &&
        upgradedStrike.IsUpgraded && upgradedStrike.DynamicVars.Damage.IntValue==20,
        "Final Verse+ exhausts the previous Ultimate Strike for 1 Strength, then generates Ultimate Strike+");
    beforeHit=dummy.CurrentHp;
    await Play(upgradedStrike,dummy);
    Check(beforeHit-dummy.CurrentHp==20+expected+1,"Generated Ultimate Strike+ deals 20 plus actual Strength");
    foreach (var source in new[]{verse,versePlus})
    {
        await CardCmd.Exhaust(ctx,hand.Cards.OfType<UltimateStrike>().Single());
        var suffix=source.IsUpgraded ? "+" : "";
        CheckDisplay(source,"CalculatedStrength",0,"筋力0を得る","Gain 0 Strength");
        Check(RenderCard(source,false).EndsWith($"究極のストライク{suffix}を1枚手札に加える。") &&
            RenderCard(source,false,false).EndsWith($"Add an Ultimate Strike{suffix} to your Hand."),"Final Verse localized generated card " + suffix);
        await Play(source);
        Check(hand.Cards.OfType<UltimateStrike>().Single().IsUpgraded==source.IsUpgraded &&
            self.GetPowerAmount<StrengthPower>()==expected+1, "Final Verse generates even with no Strikes, no extra Strength " + suffix);
    }
    await PowerCmd.Remove(self.GetPower<StrengthPower>()!);
    state.Energy=baselineEnergy;
    self.LoseBlockInternal(self.Block-baselineBlock);
    EmptyHand();
    MegaCrit.Sts2.Core.Context.LocalContext.NetId=player.NetId;
    await Hook.AfterSideTurnEnd(combat,self.Side,[self]);
    MegaCrit.Sts2.Core.Context.LocalContext.NetId=null;
}
await CheckInkRites();

async Task CheckRarePowers()
{
    EmptyHand();
    var state = player.PlayerCombatState!;
    int initialEnergy = state.Energy, initialBlock = self.Block;
    var grave = state.DiscardPile;
    var previous = grave.Cards.ToArray();
    foreach (var c in previous) grave.RemoveInternal(c, silent:true);
    var saved = combat.CreateCard<Defend>(player);
    var etched = combat.CreateCard<NeedleStrike>(player);
    grave.AddInternal(etched,silent:true);
    Imprint<Sharp>(etched,2);
    var alternate=combat.CreateCard<Defend>(player);
    grave.AddInternal(alternate,silent:true);
    grave.AddInternal(saved,silent:true);
    Offline.PreferredDiscard=saved;
    await Play(combat.CreateCard<UnfinishedWill>(player));
    MegaCrit.Sts2.Core.Context.LocalContext.NetId=player.NetId;
    await Hook.BeforeFlush(combat, player);
    Check(hand.Cards.Count==1 && saved.Pile==hand && saved.ShouldRetainThisTurn &&
        !saved.Keywords.Contains(CardKeyword.Retain) && etched.Pile==grave, "Will retrieves only an unenchanted discard for this turn");
    Check(alternate.Pile==grave && saved.Pile==hand,"Will respects the player choosing the second eligible card");
    grave.RemoveInternal(alternate,silent:true);
    saved.EndOfTurnCleanup();
    await Hook.BeforeFlush(combat,player);
    Check(!saved.ShouldRetainThisTurn && hand.Cards.Count==1 && etched.Pile==grave, "Will cannot retrieve an enchanted discard and Retain expires");
    await Play(Plus<UnfinishedWill>());
    var second = combat.CreateCard<Linework>(player);
    var third = combat.CreateCard<Shard>(player);
    grave.AddInternal(second,silent:true);
    grave.AddInternal(third,silent:true);
    await Hook.BeforeFlush(combat,player);
    Check(hand.Cards.Count==3 && second.ShouldRetainThisTurn && third.ShouldRetainThisTurn && grave.Cards.Single()==etched,
        "Two Will stacks return distinct cards and leave the enchanted one");
    var overflow = combat.CreateCard<Defend>(player);
    grave.AddInternal(overflow,silent:true);
    while(hand.Cards.Count<CardPile.MaxCardsInHand) InHand<Defend>();
    await Hook.BeforeFlush(combat,player);
    Check(overflow.Pile==grave, "Will leaves its target in discard when the hand is full");
    MegaCrit.Sts2.Core.Context.LocalContext.NetId=null;
    await PowerCmd.Remove(self.GetPower<UnfinishedWillPower>()!);
    foreach (var c in grave.Cards.ToArray()) grave.RemoveInternal(c,silent:true);
    foreach (var c in previous) grave.AddInternal(c,silent:true);
    second.EndOfTurnCleanup(); third.EndOfTurnCleanup();
    EmptyHand();
    await Play(combat.CreateCard<Mastery>(player));
    await Play(combat.CreateCard<NeedleStrike>(player),dummy);
    await Play(combat.CreateCard<Defend>(player));
    await Play(combat.CreateCard<Shard>(player),dummy);
    Check(hand.Cards.Count==2,"Mastery draws once per Strike and Defend, never for a plain attack");
    var sword=InHand<Shard>();
    var shield=InHand<Veil>();
    Imprint<EdgeRune>(sword);
    Imprint<GuardRune>(shield);
    await Play(sword,dummy); await Play(shield);
    Check(hand.Cards.Count==6,"Mastery recognizes Edge and Guard rune tags");
    EmptyHand();
    await Play(combat.CreateCard<EdgeScript>(player),dummy);
    Check(hand.Cards.Count==1,"Mastery draws once for Inscribed Strike even with no target for Swordname");
    EmptyHand();
    await Play(Plus<Mastery>());
    var repeated = InHand<PaleStrike>();
    Imprint<Steady>(repeated);
    Check(await ResolvePlays(repeated)==2 && hand.Cards.Count==5,"Two Mastery stacks draw twice on each of two Ink Strike plays");
    await PowerCmd.Remove(self.GetPower<MasteryPower>()!);
    EmptyHand();

    await Play(combat.CreateCard<ResonantInk>(player));
    var previewOnly=InHand<Defend>();
    previewOnly.IsEnchantmentPreview=true;
    Imprint<Nimble>(previewOnly,2);
    var detached=combat.CreateCard<Defend>(player);
    Imprint<Nimble>(detached,2);
    Check(state.Energy==initialEnergy, "Resonance ignores previews and detached cards");
    var actual=InHand<Shard>();
    Imprint<Sharp>(actual,2);
    Imprint<Swift>(InHand<Defend>());
    Check(state.Energy==initialEnergy+1,"Resonance grants one energy only on the first real enchantment");
    var resonance=self.GetPower<ResonantInkPower>()!;
    await resonance.AfterSideTurnStart(dummy.Side,[dummy],combat);
    Imprint<Steady>(InHand<Defend>());
    Check(state.Energy==initialEnergy+1,"An enemy turn does not reset Resonance");
    EmptyHand();
    await resonance.AfterSideTurnStart(self.Side,[self],combat);
    await Play(Plus<ResonantInk>());
    var toEngrave=InHand<Shard>();
    await Play(Plus<PrimeScript>(),dummy);
    Check(state.Energy==initialEnergy+3 && toEngrave.Enchantment is Spiral,
          "Stacked Resonance refreshes and sees the special Spiral application");
    await resonance.AfterSideTurnStart(self.Side,[self],combat);
    EmptyHand();
    await Play(Plus<Runesmith>());
    Check(state.Energy==initialEnergy+3, "No valid target spends no Resonance trigger");
    var fromDiscard=combat.CreateCard<Defend>(player);
    grave.AddInternal(fromDiscard,0,silent:true);
    await Play(combat.CreateCard<LostAlphabet>(player));
    Check(state.Energy==initialEnergy+5 && fromDiscard.Pile==hand && fromDiscard.Enchantment!=null,
          "Resonance also triggers once on recovery from discard");
    await PowerCmd.Remove(resonance);
    EmptyHand();
    state.Energy=initialEnergy;
    self.LoseBlockInternal(self.Block-initialBlock);
}
await CheckRarePowers();
EmptyHand();
// Verify modifier ordering against the actual relic and Strength, including
// both the card preview and how the game rounds each separate hit.
var lighter=(MysticLighter)ModelDb.Relic<MysticLighter>().ToMutable();
player.AddRelicInternal(lighter, silent:true);
await PowerCmd.Apply<StrengthPower>(ctx,self,1,self,null);
var heavyTriple=InHand<TripleNeedle>();
Imprint<BurdenRune>(heavyTriple);
var heavyPreview=PreviewValue(heavyTriple,"Damage",dummy);
var heavyStart=dummy.CurrentHp;
await Play(heavyTriple,dummy);
Check((int)heavyPreview == 22 && heavyStart-dummy.CurrentHp==66,
    $"Burden after Strength 1 and Mystic Lighter 9: preview {heavyPreview}, three hits total {heavyStart-dummy.CurrentHp}");
var controlTriple=InHand<TripleNeedle>();
Imprint<Steady>(controlTriple);
heavyStart=dummy.CurrentHp;
await Play(controlTriple,dummy);
Check(heavyStart-dummy.CurrentHp==45, "Burden does not change other enchanted attacks");
player.RemoveRelicInternal(lighter, silent:true);
await PowerCmd.Remove(self.GetPower<StrengthPower>()!);
EmptyHand();
dummyHp=dummy.CurrentHp;
foreach (bool upgraded in new[] {false, true})
{
    var cracks = upgraded ? Plus<SharedCracks>() : combat.CreateCard<SharedCracks>(player);
    Check(cracks.EnergyCost.GetWithModifiers(CostModifiers.None)==0, "Resonant Fracture costs 0");
    await Play(cracks,dummy);
    Check(self.GetPowerAmount<VulnerablePower>() == 1 && dummy.GetPowerAmount<VulnerablePower>() == (upgraded ? 3 : 2),
        $"Resonant Fracture applies 1 to self, {(upgraded ? 3 : 2)} to the enemy");
    await PowerCmd.Remove(self.GetPower<VulnerablePower>()!);
    await PowerCmd.Remove(dummy.GetPower<VulnerablePower>()!);

    var core = upgraded ? Plus<HeartScript>() : combat.CreateCard<HeartScript>(player);
    var coreTarget = InHand<Shard>();
    await Play(core);
    Check(core.EnergyCost.GetWithModifiers(CostModifiers.None) == (upgraded ? 0 : 1) &&
          core.Keywords.Contains(CardKeyword.Exhaust) && coreTarget.Enchantment is HeartRune {Amount:1},
        $"Extract Core keeps Lifeblood 1 and Exhaust (upgraded={upgraded})");
    EmptyHand();

    var wardSkill=upgraded ? Plus<SeedWard>() : combat.CreateCard<SeedWard>(player);
    var sprout=InHand<Defend>();
    var wardStart=self.Block;
    var seedEnergy=player.PlayerCombatState.Energy;
    await Play(wardSkill);
    Check(self.Block-wardStart==(upgraded?15:11) && sprout.Enchantment is Sown {Amount:1} && HasHalo(sprout),
        $"Seed Ward gains Block and enchants with Sown 1 (upgraded={upgraded})");
    await Play(sprout); await Play(sprout);
    Check(player.PlayerCombatState.Energy == seedEnergy+1 && !HasHalo(sprout), "Sown grants energy only on first play");
    self.LoseBlockInternal(self.Block-wardStart);
    EmptyHand();

    var bookmark=upgraded ? Plus<Bookmark>() : combat.CreateCard<Bookmark>(player);
    var marked=InHand<Defend>();
    Imprint<Steady>(marked);
    var fleeting=InHand<Shard>();
    fleeting.AddKeyword(CardKeyword.Ethereal);
    var candidates=new CardModel[]{InHand<Shard>(),InHand<Defend>(),InHand<Linework>()};
    var beforeMark=Offline.Choices;
    var beforeShield=self.Block;
    await Play(bookmark);
    Check(self.Block-beforeShield==7 && Offline.Choices==beforeMark && candidates.All(c=>!c.ShouldRetainThisTurn),
        "Bookmark grants 7 Block now and waits until turn end");
    MegaCrit.Sts2.Core.Context.LocalContext.NetId=player.NetId;
    await Hook.BeforeFlush(combat,player);
    Check(Offline.Choices==beforeMark+1 && candidates.Count(c=>c.ShouldRetainThisTurn)==(upgraded ? 2 : 1) &&
        candidates.All(c=>!c.Keywords.Contains(CardKeyword.Retain)) && marked.ShouldRetainThisTurn && !fleeting.ShouldRetainThisTurn,
        $"Bookmark retains only eligible cards for one turn (upgraded={upgraded})");
    await Hook.AfterSideTurnEnd(combat,self.Side,[self]);
    MegaCrit.Sts2.Core.Context.LocalContext.NetId=null;
    Check(!self.HasPower<BookmarkPower>(),"Bookmark clears at the end of the player's turn");
    self.LoseBlockInternal(self.Block-beforeShield);
    EmptyHand();
}

var savedPrismEnergy=player.PlayerCombatState.Energy;
var rainbow=InHand<PrismaticInk>();
player.PlayerCombatState.Energy=0;
rainbow.EnergyCost.CapturedXValue=0;
var emptyChoice=Offline.Choices;
var plainInkTarget=InHand<Defend>();
await Play(rainbow);
Check(Offline.Choices==emptyChoice && plainInkTarget.Enchantment == null, "zero X does not create an empty enchantment");
player.PlayerCombatState.Energy=2;
CheckDisplay(rainbow, "CalculatedInk",2,"付与量は2","Amount: 2");
rainbow.EnergyCost.CapturedXValue=2;
await Play(rainbow);
Check(Offline.LastPreviews.Select(c=>c.Enchantment!.GetType()).SequenceEqual([typeof(Nimble),typeof(Swift)]) &&
      plainInkTarget.Enchantment is Swift {Amount:2}, "Prismatic Ink offers only Nimble and Swift on a block skill");
EmptyHand();
var mono=InHand<Spatter>();
var singleInk=Plus<PrismaticInk>();
hand.AddInternal(singleInk,silent:true);
player.PlayerCombatState.Energy=0;
singleInk.EnergyCost.CapturedXValue=0;
CheckDisplay(singleInk,"CalculatedInk",1,"付与量は1","Amount: 1");
await Play(singleInk);
Check(mono.Enchantment is Swift {Amount:1}, "Prismatic Ink+ at X=0 applies only Swift on a utility skill");
EmptyHand();
var attackInk=InHand<Shard>();
await Play(rainbow);
Check(Offline.LastPreviews.Select(c=>c.Enchantment!.GetType()).SequenceEqual([typeof(Sharp),typeof(Swift)]) &&
      attackInk.Enchantment is Swift {Amount:2}, "Prismatic Ink offers only Sharp and Swift on a pure attack");
EmptyHand();
var dualInk=InHand<IronWave>();
singleInk.EnergyCost.CapturedXValue=3;
await Play(singleInk);
Check(Offline.LastPreviews.Select(c=>c.Enchantment!.GetType()).SequenceEqual([typeof(Sharp),typeof(Nimble),typeof(Swift)]) &&
      Offline.LastPreviews.All(c=>c.IsEnchantmentPreview && c.Enchantment!.Amount==4) && dualInk.Enchantment is Swift {Amount:4},
      "Prismatic Ink+ gives a real three-way choice at X+1 on Iron Wave");
player.PlayerCombatState.Energy=savedPrismEnergy;
EmptyHand();
dummyHp=dummy.CurrentHp;
var triple=InHand<TripleNeedle>();
Check(Hook.ModifyEnergyCostInCombat(combat,triple,2)==2,"Triple Needle base cost");
Imprint<Steady>(triple);
dummyHp=dummy.CurrentHp;
await Play(triple,dummy);
Check(dummyHp-dummy.CurrentHp==15 && Hook.ModifyEnergyCostInCombat(combat,triple,2)==1,"Triple Needle three hits and discount");
var twice=InHand<DoubleVeil>();
Check(Hook.ModifyCardPlayCount(combat,twice,1,null,out _)==1,"plain veil plays once");
Imprint<Steady>(twice);
Check(Hook.ModifyCardPlayCount(combat,twice,1,null,out _)==2,"enchanted veil replays once");
var baseBlock=self.Block;
await Play(twice);
await Play(twice);
Check(self.Block-baseBlock==12,"both veil effects grant Block");
EmptyHand();
var blankA=InHand<Shard>();
var blankB=InHand<Veil>();
var blankC=combat.CreateCard<TripleNeedle>(player);
var recoveryPile=player.PlayerCombatState.DiscardPile;
recoveryPile.AddInternal(blankC,0,silent:true);
int oldChoices=Offline.Choices;
await Play(Plus<Spatter>());
Check(Offline.Choices==oldChoices+1 && blankA.Enchantment!=null && blankB.Enchantment==null &&
    Offline.LastPreviews.Length==3 && Offline.LastPreviews.All(c=>c is Shard) &&
    Offline.LastPreviews.Select(c=>c.Enchantment!.Id).Distinct().Count()==3 &&
    blankA.Enchantment.Id==Offline.LastPreviews.Last().Enchantment!.Id && blankA.Enchantment.Amount==Offline.LastPreviews.Last().Enchantment!.Amount, "Spatter+ lets the player choose one of three on one card");
await Play(combat.CreateCard<LostAlphabet>(player));
Check(Offline.LastPreviews.Length==3 && Offline.LastPreviews.All(c=>c.IsEnchantmentPreview && c is TripleNeedle && c!=blankC)
    && Offline.LastPreviews.Select(c=>c.Enchantment!.Id).Distinct().Count()==3 && blankC.Pile==hand && blankB.Enchantment==null &&
    blankC.Enchantment?.Id==Offline.LastPreviews.Last().Enchantment?.Id && hand.Cards.Count==3, "Lost Alphabet enchants the selected discard, then returns that exact card to hand");
EmptyHand();
var zero=combat.CreateCard<Spatter>(player);
recoveryPile.AddInternal(zero,0,silent:true);
var recovery=Plus<LostAlphabet>();
await Play(recovery);
Check(Offline.LastPreviews.Length==3 && Offline.LastPreviews.Select(c=>c.Enchantment!.Id).Distinct().Count()==3 &&
    zero.Pile==hand && zero.Enchantment!=null && !recovery.Keywords.Contains(CardKeyword.Exhaust) && recovery.EnergyCost.GetAmountToSpend()==1,
    "Lost Alphabet+ keeps its cost, removes Exhaust and returns a zero-cost skill");
EmptyHand();
var ancientTarget=InHand<Shard>();
var secondAncientTarget=InHand<LiquidForm>();
var spareAncientTarget=InHand<Defend>();
var ancientPlus=Plus<PrimeScript>();
dummyHp=dummy.CurrentHp;
await Play(ancientPlus,dummy);
Check(dummyHp-dummy.CurrentHp==15 && ancientPlus.EnergyCost.GetAmountToSpend()==1 &&
    new CardModel[]{ancientTarget,secondAncientTarget}.All(c=>c.Enchantment is Spiral { Amount:1 } && c.GetEnchantedReplayCount()==1) &&
    spareAncientTarget.Enchantment==null && RenderCard(ancientPlus,true).Contains("カード2枚にらせん") &&
    RenderCard(ancientPlus,true,false).Contains("Enchant 2 cards"), "Primordial Point+ hits for 15, giving two different cards one Spiral each");
EmptyHand();
var upgradedNib=(CelestialNib)ModelDb.Relic<CelestialNib>().ToMutable();
upgradedNib.Owner=player;
var simulated=new CardPlay {Card=ancientTarget, Player=player,Target=dummy,Resources=default,IsAutoPlay=false,ResultPile=PileType.Discard, PlayCount=1, PlayIndex=0};
var nibEnergy = player.PlayerCombatState.Energy;
await upgradedNib.BeforeCombatStart();
await upgradedNib.AfterCardPlayed(ctx,new CardPlay { Card= combat.CreateCard<Defend>(player), Player=player, Target=null, Resources=default, IsAutoPlay=false, ResultPile=PileType.Discard, PlayCount=1, PlayIndex=0 });
Check(upgradedNib.DisplayAmount==3 && upgradedNib.ShowCounter && hand.Cards.Count==0 && player.PlayerCombatState.Energy==nibEnergy,
    "Celestial Nib ignores unenchanted cards");
for (int i=1;i<=4;i++)
{
    if (i==3) await upgradedNib.BeforeHandDraw(player,ctx,combat);
    await upgradedNib.AfterCardPlayed(ctx,simulated);
    int used=Math.Min(i,3);
    Check(hand.Cards.Count==used && player.PlayerCombatState.Energy==nibEnergy+used &&
          upgradedNib.DisplayAmount==3-used && upgradedNib.ShowCounter==(used<3) &&
          upgradedNib.Status==(used<3 ? RelicStatus.Normal : RelicStatus.Disabled),
          $"Celestial Nib after play {i} has drawn {used} cards and granted {used} energy across turns");
}
await upgradedNib.AfterCombatEnd(null!);
Check(!upgradedNib.ShowCounter && upgradedNib.Status==RelicStatus.Normal, "Celestial Nib hides its counter outside combat");
await upgradedNib.BeforeCombatStart();
Check(upgradedNib.ShowCounter && upgradedNib.DisplayAmount==3, "Celestial Nib recharges only for a new combat");
player.PlayerCombatState.Energy=nibEnergy;
EmptyHand();
await Play(Plus<TwinKoi>());
Check(Hook.ModifyCardPlayCount(combat,ancientTarget,1,dummy,out var echoMods)==2,"Binary Star+ first card repeats once");
await Hook.AfterModifyingCardPlayCount(combat,ancientTarget,echoMods);
Check(Hook.ModifyCardPlayCount(combat,combat.CreateCard<Shard>(player),1,dummy,out _)==1 && self.GetPowerAmount<EchoPower>()==1,
    "Binary Star+ ignores plain cards");
Check(Hook.ModifyCardPlayCount(combat,triple,1,dummy,out echoMods)==2,"Binary Star+ second card repeats once");
await Hook.AfterModifyingCardPlayCount(combat,triple,echoMods);
Check(!self.HasPower<EchoPower>(),"Binary Star+ fully consumed");
var otherEnemy = combat.CreateCreature(ModelDb.Monster<MockAttackMonster>().ToMutable(), CombatSide.Enemy, null);
combat.AddCreature(otherEnemy);
otherEnemy.SetMaxHpInternal(1000);
otherEnemy.SetCurrentHpInternal(1000);
foreach (int choice in new[]{0,1})
{
    EmptyHand();
    var defensive = InHand<Defend>();
    var splash = InHand<Shard>();
    Offline.NextPreviewIndex = choice;
    await Play(Plus<RiftScript>(),dummy);
    Check(defensive.Enchantment == null && splash.Enchantment?.Amount == 1 &&
        Offline.LastPreviews.All(c=>c is Shard), "Ink Blot offers both choices for Glass Shard but skips Defend");
    await Play(splash);
    foreach(var enemy in new[]{dummy,otherEnemy})
    {
        Check(enemy.GetPowerAmount<WeakPower>()==(choice==0?1:0) &&
            enemy.GetPowerAmount<VulnerablePower>()==(choice==1?1:0), "Ink Blot applies the selected debuff once to each enemy");
        if (choice==0) await PowerCmd.Remove(enemy.GetPower<WeakPower>()!);
        else await PowerCmd.Remove(enemy.GetPower<VulnerablePower>()!);
    }
}
EmptyHand();
foreach (bool upgraded in new[] { false, true })
{
    var shard = upgraded ? Plus<Shard>() : combat.CreateCard<Shard>(player);
    var star = upgraded ? Plus<BlackStar>() : combat.CreateCard<BlackStar>(player);
    var veil = upgraded ? Plus<Veil>() : combat.CreateCard<Veil>(player);
    int damage = upgraded ? 12 : 10;
    dummyHp = dummy.CurrentHp;
    var otherHp = otherEnemy.CurrentHp;
    await Play(shard);
    Check(shard.TargetType == TargetType.AllEnemies && dummyHp - dummy.CurrentHp == damage &&
          otherHp - otherEnemy.CurrentHp == damage, $"Glass Shard hits both enemies for {damage}");
    damage = upgraded ? 25 : 20;
    dummyHp = dummy.CurrentHp;
    otherHp = otherEnemy.CurrentHp;
    await Play(star);
    Check(star.TargetType == TargetType.AllEnemies && dummyHp - dummy.CurrentHp == damage &&
          otherHp - otherEnemy.CurrentHp == damage && self.GetPowerAmount<FrailPower>() == 2,
          $"Black Star hits both enemies for {damage} and still gives 2 Frail");
    await PowerCmd.Remove(self.GetPower<FrailPower>()!);
    EmptyHand();
    var light = upgraded ? Plus<DuskScript>() : combat.CreateCard<DuskScript>(player);
    var aoe = InHand<Shard>();
    dummyHp = dummy.CurrentHp;
    otherHp = otherEnemy.CurrentHp;
    damage = upgraded ? 10 : 7;
    var beforeLight = self.Block;
    await Play(light,dummy);
    int intensity=upgraded?4:3;
    var collapse=dummy.GetPower<CollapsePower>()!;
    Check(light is { Type: CardType.Attack, TargetType: TargetType.AnyEnemy, GainsBlock:false } &&
        dummyHp-dummy.CurrentHp==damage && otherHp==otherEnemy.CurrentHp && self.Block==beforeLight &&
        collapse.Type==PowerType.Debuff && collapse.Amount==intensity && aoe.Enchantment==null &&
        RenderCard(light,true).Contains($"崩壊{intensity}を付与する。") && RenderCard(light,true,false).Contains($"Apply {intensity} Collapse."),
        $"Fading Light hits only its target for {damage} and applies Collapse {intensity}");
    await PowerCmd.Apply<WeakPower>(ctx,dummy,3,self,null);
    await PowerCmd.Apply<VulnerablePower>(ctx,dummy,2,self,null);
    await PowerCmd.Apply<StrengthPower>(ctx,dummy,4,dummy,null);
    await CreatureCmd.GainBlock(dummy,9,ValueProp.Unpowered,null);
    dummyHp=dummy.CurrentHp;
    foreach (string lang in LocalizationChecks.Cultures.Keys)
    {
        translations["powers"] = new LocTable("powers",LocalizationChecks.Read(lang,"powers"),null);
        var tip=collapse.SmartDescription;
        tip.Add("Amount",intensity);
        Check(tip.GetFormattedText().Contains($"[blue]{intensity+5}[/blue]"),lang+" Collapse displays the current total");
    }
    var forecast=collapse.GetHealthBarForecastSegments(new(dummy)).Single();
    Check(forecast.Amount==intensity+5 && forecast.Direction==HealthBarForecastDirection.FromRight &&
        forecast.AffectsHpLabel && forecast.Color==new Godot.Color(0x526ecbffu) &&
        forecast.OverlaySelfModulate==new Godot.Color(0x203984ffu) &&
        !collapse.GetHealthBarForecastSegments(new(otherEnemy)).Any(),
        "Collapse forecasts just its owner in navy, with a separate lethal HP label color and no Block reduction");
    await collapse.AfterSideTurnStart(self.Side,[self],combat);
    Check(dummy.CurrentHp==dummyHp && collapse.Amount==intensity,"Collapse waits for the affected enemy's turn");
    await collapse.AfterSideTurnStart(dummy.Side,[dummy,otherEnemy],combat);
    Check(dummyHp-dummy.CurrentHp==intensity+5 && collapse.Amount==intensity-1 && dummy.Block==9,
        "Collapse sums every debuff including itself, bypasses Block, ignores buffs and decreases once");
    dummy.LoseBlockInternal(9);
    await PowerCmd.Remove(dummy.GetPower<StrengthPower>()!);
    await PowerCmd.Remove(dummy.GetPower<WeakPower>()!);
    await PowerCmd.Remove(dummy.GetPower<VulnerablePower>()!);
    dummyHp=dummy.CurrentHp;
    for(int tick=1;tick<intensity;tick++)
    {
        Check(collapse.GetHealthBarForecastSegments(new(dummy)).Single().Amount==intensity-tick,
            "Collapse forecast updates when other debuffs and Collapse stacks fall");
        await collapse.AfterSideTurnStart(dummy.Side,[dummy],combat);
    }
    Check(dummyHp-dummy.CurrentHp==intensity*(intensity-1)/2 && !dummy.HasPower<CollapsePower>(),
        "Collapse uses current totals, including the final stack, then expires");
    var orbit = upgraded ? Plus<DexterScript>() : combat.CreateCard<DexterScript>(player);
    var orbitBlock = upgraded ? 10 : 7;
    await Play(orbit);
    Check(orbit.GainsBlock && self.Block-beforeLight==orbitBlock && aoe.Enchantment is GraceRune &&
        aoe.Enchantment.Amount==(upgraded?2:1) && RenderCard(orbit,true).StartsWith($"{orbitBlock}ブロック") &&
        RenderCard(orbit,true,false).StartsWith($"Gain {orbitBlock} Block"), $"Trace Orbit grants {orbitBlock} Block and enchants with Fluidity");
    self.LoseBlockInternal(self.Block-beforeLight);
    EmptyHand();

    var heldAside = recoveryPile.Cards.ToArray();
    foreach (var c in heldAside) recoveryPile.RemoveInternal(c,silent:true);
    var gain = upgraded ? 5 : 3;
    foreach (var mode in new[]{"empty","plain","enchanted"})
    {
        var chosen = combat.CreateCard<Shard>(player);
        if (mode=="enchanted") Imprint<Sharp>(chosen,3);
        if (mode!="empty") recoveryPile.AddInternal(chosen,silent:true);
        var beforeVeil = self.Block;
        var beforeSelect = Offline.Choices;
        await Play(veil);
        Check(veil.GainsBlock && veil.TargetType==TargetType.Self &&
            self.Block-beforeVeil==gain*(mode=="plain"?2:1) && Offline.Choices-beforeSelect==(mode=="empty"?0:1) &&
            (mode=="empty" || (chosen.Pile==drawPile && drawPile.Cards.First()==chosen)) &&
            (mode!="enchanted" || chosen.Enchantment is Sharp {Amount:3}) &&
            RenderCard(veil,true).Contains($"さらに{gain}ブロック") && RenderCard(veil,true,false).Contains($"gain {gain} additional Block"),
            $"Metabolism (upgraded={upgraded}, {mode}) moves the chosen discard to the top and checks its enchantment");
        self.LoseBlockInternal(self.Block-beforeVeil);
    }
    foreach(var c in heldAside) recoveryPile.AddInternal(c,silent:true);

    var blight = upgraded ? Plus<SharedBlight>() : combat.CreateCard<SharedBlight>(player);
    await Play(blight);
    int stacks = upgraded ? 3 : 2;
    Check(blight.TargetType == TargetType.AllEnemies && blight.EnergyCost.GetWithModifiers(CostModifiers.None)==1 &&
          self.GetPowerAmount<WeakPower>()==1 && self.GetPowerAmount<VulnerablePower>()==1 &&
          new[] { dummy, otherEnemy }.All(c => c.GetPowerAmount<WeakPower>()==stacks &&
              c.GetPowerAmount<VulnerablePower>()==stacks),
          $"Shared Blight gives self 1 and both enemies {stacks} of each debuff for 1 energy");
    foreach (var affected in new[] { self, dummy, otherEnemy })
    {
        await PowerCmd.Remove(affected.GetPower<WeakPower>()!);
        await PowerCmd.Remove(affected.GetPower<VulnerablePower>()!);
    }
}
var randomRain=Plus<ThousandNeedles>();
hand.AddInternal(randomRain,silent:true);
int totalNeedles = (int)PreviewValue(randomRain,"CalculatedHits");
var otherBeforeRain=otherEnemy.CurrentHp;
dummyHp=dummy.CurrentHp;
// The offline NullRunState returns a freshly seeded stream on every getter.
// Keep one RunRngSet for this attack as the real RunState does.
var rngGetter=AccessTools.PropertyGetter(combat.RunState.GetType(),"Rng");
var stableRng=AccessTools.Method(typeof(Offline),nameof(Offline.UseStableRng));
harmony.Patch(rngGetter,prefix:new HarmonyMethod(stableRng));
try { await Play(randomRain); }
finally { harmony.Unpatch(rngGetter,stableRng); }
Check(dummyHp>dummy.CurrentHp && otherBeforeRain>otherEnemy.CurrentHp &&
    dummyHp-dummy.CurrentHp + otherBeforeRain-otherEnemy.CurrentHp == 6*totalNeedles,
    $"Needle Storm+ rolls each hit separately ({totalNeedles} hits, {dummyHp-dummy.CurrentHp} + {otherBeforeRain-otherEnemy.CurrentHp} damage)");
EmptyHand();
combat.RemoveCreature(otherEnemy, true);
await CheckCollapseForecast();
await CheckSpearAndStudy();

async Task CheckCollapseForecast()
{
    // Read the same filtered segments as BaseLib's health bar, including
    // discovery through CustomPowerModel and mapping to overlay/label colors.
    var getSegments=AccessTools.Method(patchAssembly.GetType("BaseLib.Patches.UI.HealthBarForecastPatch"), "GetCustomSegments");
    object[] Active() => ((Array)getSegments.Invoke(null,[dummy])!).Cast<object>().ToArray();
    T Read<T>(object segment,string name) => (T)AccessTools.Property(segment.GetType(),name).GetValue(segment)!;
    var hp=dummy.CurrentHp;
    Check(Active().Length==0,"No custom HP overlay without Collapse");
    await PowerCmd.Apply<CollapsePower>(ctx,dummy,3,self,null);
    await PowerCmd.Apply<WeakPower>(ctx,dummy,2,self,null);
    foreach(int health in new[]{6,5,4})
    {
        dummy.SetCurrentHpInternal(health);
        var segment=Active().Single();
        Check((Read<int>(segment,"Amount") >= health)==(health<=5) &&
            Read<bool>(segment,"AffectsHpLabel") &&
            Read<Godot.Color>(segment,"Color")==new Godot.Color(0x526ecbffu) &&
            Read<Godot.Color>(segment,"OverlaySelfModulate")==new Godot.Color(0x203984ffu),
            $"BaseLib navy Collapse forecast for 5 HP loss at {health} HP, lethal={health<=5}");
    }
    dummy.SetCurrentHpInternal(hp);
    await PowerCmd.Apply<SlipperyPower>(ctx,dummy,1,dummy,null);
    Check(Read<int>(Active().Single(),"Amount")==1 && dummy.GetPowerAmount<SlipperyPower>()==1,
        "Slippery reduces forecast to 1 without spending a stack");
    await PowerCmd.Remove(dummy.GetPower<SlipperyPower>()!);
    await PowerCmd.Remove(dummy.GetPower<WeakPower>()!);
    await PowerCmd.Remove(dummy.GetPower<CollapsePower>()!);
    Check(Active().Length==0,"HP overlay clears on removal");
    foreach(bool poisonFirst in new[]{true,false})
    {
        if(poisonFirst) await PowerCmd.Apply<PoisonPower>(ctx,dummy,3,self,null);
        await PowerCmd.Apply<CollapsePower>(ctx,dummy,2,self,null);
        if(!poisonFirst) await PowerCmd.Apply<PoisonPower>(ctx,dummy,3,self,null);
        await PowerCmd.Apply<DoomPower>(ctx,dummy,2,self,null);
        int poison=dummy.GetPower<PoisonPower>()!.CalculateTotalDamageNextTurn();
        int predicted=Read<int>(Active().Single(),"Amount");
        int previous=dummy.CurrentHp;
        foreach(var p in combat.IterateHookListeners().OfType<PowerModel>().Where(p=>p.Owner==dummy && p is PoisonPower or CollapsePower).ToArray())
            await p.AfterSideTurnStart(dummy.Side,[dummy],combat);
        Check(poison==3 && predicted==(poisonFirst?6:7) && previous-dummy.CurrentHp==poison+predicted,
            $"Poison and Collapse previews match both hits including Doom stacks (Poison first={poisonFirst})");
        await PowerCmd.Remove(dummy.GetPower<PoisonPower>()!);
        await PowerCmd.Remove(dummy.GetPower<CollapsePower>()!);
        await PowerCmd.Remove(dummy.GetPower<DoomPower>()!);
    }
    dummy.SetCurrentHpInternal(hp);
}
async Task CheckSpearAndStudy()
{
    foreach(bool upgraded in new[]{false,true})
    {
        var spear=upgraded ? Plus<InkSpear>() : combat.CreateCard<InkSpear>(player);
        hand.AddInternal(spear,silent:true);
        int damage=upgraded ? 31 : 25;
        await PowerCmd.Apply<WeakPower>(ctx,self,2,self,null);
        Check(spear is { Type:CardType.Attack, Rarity:CardRarity.Uncommon } && spear.EnergyCost.Canonical==3 &&
            RenderCard(spear,true).StartsWith($"{damage}ダメージ") && RenderCard(spear,true).Contains("脱力を無視する。"),
            $"Inky Lance is a 3-cost Uncommon Attack for {damage}");
        foreach(bool reversed in new[]{false,true})
        {
            if(reversed) Imprint<ReverseRune>(spear);
            int before=dummy.CurrentHp;
            decimal preview=PreviewValue(spear,"Damage",dummy);
            await Play(spear,dummy);
            Check(before-dummy.CurrentHp==damage && preview==damage,
                $"Inky Lance ignores Weak in combat and preview, damage {damage}, Reverse {reversed}");
        }
        await PowerCmd.Apply<StrengthPower>(ctx,self,2,self,null);
        Check(PreviewValue(spear,"Damage",dummy)==damage+2,"Inky Lance retains Strength under Weak");
        await PowerCmd.Remove(self.GetPower<StrengthPower>()!);
        await PowerCmd.Remove(self.GetPower<WeakPower>()!);
        EmptyHand();
        var blindfold=upgraded ? Plus<Blindfold>() : combat.CreateCard<Blindfold>(player);
        int draws=upgraded ? 4 : 3;
        await Play(blindfold);
        Check(hand.Cards.Count==draws && self.GetPowerAmount<VulnerablePower>()==1 &&
            RenderCard(blindfold,true).Contains($"カードを{draws}枚引く。") &&
            RenderCard(blindfold,true,false).Contains($"Draw {draws} cards."),
            $"Blindfold draws {draws} and gives 1 Vulnerable");
        await PowerCmd.Remove(self.GetPower<VulnerablePower>()!);
        EmptyHand();
        var study=upgraded ? Plus<VeiledStudy>() : combat.CreateCard<VeiledStudy>(player);
        int count=upgraded?2:1;
        await Play(study);
        Check(hand.Cards.Count==count && !self.HasPower<WeakPower>() && self.GetPowerAmount<ForbiddenCursePower>()==1 &&
            RenderCard(study,true).Contains($"カードを{count}枚引く。"), $"Forbidden Reading draws {count} now, delaying Weak");
        await self.GetPower<ForbiddenCursePower>()!.AfterPlayerTurnStart(ctx,player);
        Check(!self.HasPower<ForbiddenCursePower>() && self.GetPowerAmount<WeakPower>()==1,
            "Curse of the Forbidden Book grants 1 Weak on the following turn and is removed");
        await PowerCmd.Remove(self.GetPower<WeakPower>()!);
        EmptyHand();
    }
}
await Play(combat.CreateCard<LiquidForm>(player));
Check(self.GetPowerAmount<SlipperyPower>() == 1, "Reversion grants 1 Slippery");
await PowerCmd.Remove(self.GetPower<SlipperyPower>()!);
await Play(Plus<LiquidForm>());
Check(self.GetPowerAmount<SlipperyPower>()==1, "Reversion+ still grants only 1 Slippery");
var oldHp=self.CurrentHp;
await CreatureCmd.Damage(ctx,self,9,ValueProp.Unblockable|ValueProp.Move|ValueProp.Unpowered,combat.CreateCard<TwoInks>(player),null);
Check(oldHp-self.CurrentHp==1 && !self.HasPower<SlipperyPower>(),"native Slippery reduces one loss to one HP and spends a stack");
await Play(combat.CreateCard<FireEtching>(player));
dummyHp=dummy.CurrentHp;
await Play(triple,dummy);
Check(dummyHp-dummy.CurrentHp==27,"Tempering adds four to every enchanted hit");
await PowerCmd.Remove(self.GetPower<FireEtchingPower>()!);
await Play(combat.CreateCard<SpiteShell>(player));
baseBlock=self.Block;
await PowerCmd.Apply<FrailPower>(ctx,self,4,self,null);
Check(self.Block-baseBlock==3,"Defiance gives 3 Block once for four stacks");
baseBlock=self.Block;
var mend=Plus<Shatterproof>();
hand.AddInternal(mend, silent:true);
CheckDisplay(mend, "CalculatedBlock", 30, "30ブロックを得る", "Gain 30 Block");
await Play(mend);
Check(self.Block-baseBlock==30,"Frail x10 yields forty base Block before Frail");
await PowerCmd.Remove(self.GetPower<FrailPower>()!);
await PowerCmd.Remove(self.GetPower<SpiteShellPower>()!);
await Play(Plus<SpiteShell>());
baseBlock=self.Block;
await Play(combat.CreateCard<SharedBlight>(player));
Check(self.GetPowerAmount<SpiteShellPower>()==3 && self.Block-baseBlock==6,
    "Defiance+ gives 3 Block for each of two different debuffs");
foreach (var affected in new[] { self, dummy })
{
    await PowerCmd.Remove(affected.GetPower<WeakPower>()!);
    await PowerCmd.Remove(affected.GetPower<VulnerablePower>()!);
}
await PowerCmd.Remove(self.GetPower<SpiteShellPower>()!);
Imprint<Nimble>(mend,3);
CheckDisplay(mend, "CalculatedBlock", 0, "0ブロックを得る", "Gain 0 Block");
baseBlock = self.Block;
await Play(mend);
Check(self.Block==baseBlock, "no Frail means no block even with Nimble");
EmptyHand();
dummyHp=dummy.CurrentHp;
void CheckCrown(ThornCrown card, int damage, int block)
{
    CheckDisplay(card, "CalculatedDamage", damage, $"{damage}ダメージを与え、{block}ブロックを得る",
        $"Deal {damage} damage and gain {block} Block", dummy);
    Check(card.GainsBlock && card.DynamicVars.CalculatedBlock.PreviewValue == block, "Crown block matches its own preview");
}
var crown = InHand<ThornCrown>();
CheckCrown(crown,9,9);
Check(!self.HasPower<ConstrictPower>(), "Crown preview does not inflict Constrict");
baseBlock=self.Block;
await Play(crown,dummy);
Check(dummyHp-dummy.CurrentHp==9 && self.Block-baseBlock==9 && self.GetPowerAmount<ConstrictPower>()==3,
    "Crown counts its own Constrict for damage and block");
foreach (var lang in LocalizationChecks.Cultures.Keys)
{
    var powerText = JsonSerializer.Deserialize<Dictionary<string,string>>(File.ReadAllText($"Scar/localization/{lang}/powers.json"))!;
    translations["powers"] = new LocTable("powers", powerText, null);
    var constrict = self.GetPower<ConstrictPower>()!;
    var tooltip = constrict.SmartDescription;
    tooltip.Add("Amount", constrict.Amount);
    Check(tooltip.GetFormattedText() == (lang switch {
        "jpn" => "ターン終了時、[blue]3[/blue]ダメージを受ける。",
        "zhs" => "在你的回合结束时，受到[blue]3[/blue]点伤害。",
        "kor" => "내 턴 종료 시, 피해를 [blue]3[/blue] 받습니다.",
        _ => "At the end of your turn, take [blue]3[/blue] damage." }) &&
        constrict.Description.LocEntryKey == "SCAR-THORN_CROWN.constrict" &&
        ModelDb.Power<ConstrictPower>().Description.LocEntryKey == "CONSTRICT_POWER.description",
        lang + " self Constrict text omits the Strangler, native source keeps its condition");
}
var enhancedCrown = Plus<ThornCrown>();
hand.AddInternal(enhancedCrown, silent:true);
await PowerCmd.Apply<VulnerablePower>(ctx,dummy,1,self,null);
await PowerCmd.Apply<FrailPower>(ctx,self,2,self,null);
CheckCrown(enhancedCrown,36,18);
dummyHp = dummy.CurrentHp;
baseBlock=self.Block;
await Play(enhancedCrown,dummy);
Check(dummyHp-dummy.CurrentHp==36 && self.Block-baseBlock==18 && self.GetPowerAmount<ConstrictPower>()==6,
    "Crown+ shares eight stacks but applies Vulnerable and Frail separately");
await PowerCmd.Remove(dummy.GetPower<VulnerablePower>()!);
await PowerCmd.Remove(self.GetPower<FrailPower>()!);
baseBlock = self.Block;
await self.GetPower<ConstrictPower>()!.AfterSideTurnEnd(ctx,self.Side,[self]);
Check(baseBlock-self.Block==6, "Native self-applied Constrict deals six at turn end without a Strangler");
await PowerCmd.Remove(self.GetPower<ConstrictPower>()!);
await PowerCmd.Apply<ArtifactPower>(ctx,self,1,self,null);
Imprint<Sharp>(crown, 3);
CheckCrown(crown,0,0);
Check(self.GetPowerAmount<ArtifactPower>() == 1, "reading Crown does not consume Artifact");
dummyHp = dummy.CurrentHp;
baseBlock=self.Block;
await Play(crown,dummy);
Check(!self.HasPower<ArtifactPower>() && !self.HasPower<ConstrictPower>() && dummy.CurrentHp==dummyHp && self.Block==baseBlock,
    "blocked Constrict means no damage or block even with Sharp");
Imprint<MirrorRune>(enhancedCrown);
CheckCrown(enhancedCrown,18,18);
await Play(enhancedCrown,dummy);
Check(dummyHp-dummy.CurrentHp==18 && self.Block-baseBlock==18 && self.GetPowerAmount<ConstrictPower>()==6,
    "Aggravation doubles incoming Constrict only once");
await PowerCmd.Remove(self.GetPower<ConstrictPower>()!);
EmptyHand();
baseBlock=self.Block;
await Play(Plus<SharedKnot>(),dummy);
Check(self.Block-baseBlock==5 && self.GetPowerAmount<WeakPower>()==1 && dummy.GetPowerAmount<WeakPower>()==2,"Knot+ gains five and applies Weak");
await PowerCmd.Remove(self.GetPower<WeakPower>()!);
await PowerCmd.Remove(dummy.GetPower<WeakPower>()!);
await Play(Plus<AmberSeal>());
Check(self.GetPowerAmount<ArtifactPower>()==2,"Amber Seal+ grants two Artifact");
await PowerCmd.Remove(self.GetPower<ArtifactPower>()!);
foreach (bool upgraded in new[] {false, true})
{
    EmptyHand();
    var binding = upgraded ? Plus<BindingCut>() : combat.CreateCard<BindingCut>(player);
    var drawCount = upgraded ? 2 : 1;
    dummyHp = dummy.CurrentHp;
    await Play(binding,dummy);
    Check(binding.Type==CardType.Skill && hand.Cards.Count==drawCount && dummy.CurrentHp==dummyHp &&
          self.GetPowerAmount<WeakPower>()==1 && dummy.GetPowerAmount<WeakPower>()==drawCount &&
          !ModelDb.Enchantment<Sharp>().CanEnchant(binding),
          $"Languid Strokes draws {drawCount}, deals no damage and applies 1/{drawCount} Weak");
    await PowerCmd.Remove(self.GetPower<WeakPower>()!);
    await PowerCmd.Remove(dummy.GetPower<WeakPower>()!);
    EmptyHand();
    var craft = upgraded ? Plus<Runesmith>() : combat.CreateCard<Runesmith>(player);
    var inscribed = InHand<Defend>();
    Imprint<Steady>(inscribed);
    var craftTarget = InHand<NeedleStrike>();
    var blockAtStart = self.Block;
    await Play(craft);
    Check(self.Block-blockAtStart==(upgraded ? 9 : 6) && Offline.LastPreviews.Length==(upgraded ? 3 : 2) &&
          Offline.LastPreviews.All(p=>p is NeedleStrike && p.IsEnchantmentPreview && p!=craftTarget) &&
          Offline.LastPreviews.Select(p=>p.Enchantment!.Id).Distinct().Count()==(upgraded ? 3 : 2) &&
          craftTarget.Enchantment?.Id==Offline.LastPreviews[^1].Enchantment?.Id &&
          craftTarget.Enchantment?.Amount==Offline.LastPreviews[^1].Enchantment?.Amount &&
          inscribed.Enchantment is Steady, $"Runecraft offers distinct choices and applies the selected one (upgraded={upgraded})");
    int choicesBefore = Offline.Choices;
    blockAtStart = self.Block;
    await Play(craft);
    Check(Offline.Choices==choicesBefore && self.Block-blockAtStart==(upgraded ? 9 : 6),
          "Runecraft still blocks without an eligible target");
}
EmptyHand();
dummyHp=dummy.CurrentHp;
int playedBeforeNib=InkLedger.Played(player);
var pen = (StarlitNib)ModelDb.Relic<StarlitNib>().ToMutable();
player.AddRelicInternal(pen, silent:true);
await pen.BeforeCombatStart();
var hit = InHand<NeedleStrike>();
await Play(combat.CreateCard<Linework>(player),dummy);
Check(pen.ShowCounter && pen.DisplayAmount==3 && pen.Status==RelicStatus.Normal,"plain card preserves all three nib charges");
Check(dummy.CurrentHp == dummyHp - 8 && hit.Enchantment is Sharp { Amount:3 }, "starter attack and compatible Sharp");
var size = hand.Cards.Count;
await Play(hit,dummy);
await Play(hit,dummy);
Check(hand.Cards.Count == size+2 && InkLedger.Played(player)==playedBeforeNib+2 && pen.DisplayAmount==1 &&
    pen.Status==RelicStatus.Normal, "two enchanted plays draw two and leave one nib charge");
await pen.BeforeHandDraw(player,ctx,combat);
await Play(hit,dummy);
Check(hand.Cards.Count == size+3 && pen.Status==RelicStatus.Disabled && pen.DisplayAmount==0 && !pen.ShowCounter,
    "third play after turn boundary draws the last card and greys the starter");
await Play(hit,dummy);
Check(hand.Cards.Count == size+3 && pen.Status==RelicStatus.Disabled, "fourth play does not draw");
await pen.AfterCombatEnd(null!);
Check(!pen.ShowCounter && pen.Status==RelicStatus.Normal, "starter regains color outside combat");
await pen.BeforeCombatStart();
await Play(hit,dummy);
Check(hand.Cards.Count == size+4 && pen.DisplayAmount==2 && pen.Status==RelicStatus.Normal,"starter resets for next combat");
player.RemoveRelicInternal(pen,silent:true);
Check(player.Deck.Cards.All(c=>c.Enchantment==null), "hand engravings do not touch deck");
EmptyHand();
var block = InHand<Defend>();
await Play(combat.CreateCard<Linework>(player),dummy);
Check(block.Enchantment is Nimble { Amount:3 }, "Linework applies Nimble to Defend");
var wing = InHand<Veil>();
foreach (bool upgraded in new[] {false, true})
{
    var inscription = upgraded ? Plus<GhostBlade>() : combat.CreateCard<GhostBlade>(player);
    var ghost = InHand<Shard>();
    int magnitude = upgraded ? 10 : 8;
    dummyHp = dummy.CurrentHp;
    await Play(inscription,dummy);
    Check(inscription.EnergyCost.GetWithModifiers(CostModifiers.None)==1 &&
          dummyHp-dummy.CurrentHp==magnitude && !inscription.Keywords.Contains(CardKeyword.Exhaust) &&
          ghost.Enchantment is Sharp && ghost.Enchantment.Amount==magnitude && ghost.Keywords.Contains(CardKeyword.Exhaust) &&
          !ghost.Keywords.Contains(CardKeyword.Ethereal) && wing.Enchantment==null,
          $"Improvised Inscription costs 1, deals {magnitude} and gives the chosen attack Sharp {magnitude} and Exhaust");
}
foreach (bool upgraded in new[] {false, true})
{
    var lightWings = upgraded ? Plus<FeatherShield>() : combat.CreateCard<FeatherShield>(player);
    var wingTarget = upgraded ? InHand<Veil>() : wing;
    var beforeWing = self.Block;
    int expectedBlock = upgraded ? 9 : 6;
    await Play(lightWings);
    Check(lightWings.EnergyCost.GetWithModifiers(CostModifiers.None)==1 && self.Block-beforeWing==expectedBlock &&
          wingTarget.Enchantment is Nimble { Amount:5 } && wingTarget.Keywords.Contains(CardKeyword.Ethereal),
          $"Light Wings costs 1, grants {expectedBlock} Block and gives Nimble 5 with Ethereal");
    self.LoseBlockInternal(self.Block-beforeWing);
}
var familiar=InHand<Shard>();
await Play(combat.CreateCard<PaperCrane>(player),dummy);
Check(familiar.Enchantment is Adroit {Amount:3}, "Adroit uses vanilla amount");
var beforeAdroit = self.Block;
await Play(familiar,dummy);
Check(self.Block-beforeAdroit==3, "Adroit grants 3 Block");
EmptyHand();
var plusBlade=InHand<Shard>();
var plusGuard=InHand<Veil>();
var plusCut=combat.CreateCard<Linework>(player);
plusCut.UpgradeInternal(true);
plusCut.FinalizeUpgradeInternal();
dummyHp=dummy.CurrentHp;
await Play(plusCut,dummy);
await Play(plusCut,dummy);
Check(dummyHp-dummy.CurrentHp==20 && plusBlade.Enchantment is Sharp {Amount:4} && plusGuard.Enchantment is Nimble {Amount:4},
    "Linework+ deals 10 and applies Sharp 4 or Nimble 4");
EmptyHand();
var cost = InHand<Shard>();
await Play(combat.CreateCard<BurdenScript>(player),dummy);
Check(cost.Enchantment is BurdenRune && Hook.ModifyEnergyCostInCombat(combat,cost,1)==2, "Burden cost");
dummyHp=dummy.CurrentHp;
await Play(cost,dummy);
Check(dummyHp-dummy.CurrentHp==15, "Burden adds 50 percent damage");
var titan=InHand<Shard>();
await Play(combat.CreateCard<TitanScript>(player));
dummyHp=dummy.CurrentHp;
await Play(titan,dummy);
Check(titan.EnergyCost.GetAmountToSpend()==3 && dummyHp-dummy.CurrentHp==30, "Giant Star cost and attack");
var feather=InHand<Shard>();
await Play(combat.CreateCard<FeatherScript>(player));
Check(Hook.ModifyEnergyCostInCombat(combat,feather,1)==0, "Weightless discount");
EmptyHand();
foreach (bool plus in new[]{false,true})
{
    var retained=InHand<Shard>();
    retained.AddKeyword(CardKeyword.Retain);
    var locked=InHand<Defend>();
    var line=plus ? Plus<MemoryScript>() : combat.CreateCard<MemoryScript>(player);
    await Play(line);
    Check(locked.Enchantment is Steady {Amount:1} && HasHalo(locked) &&
        locked.Keywords.Contains(CardKeyword.Retain) && retained.Enchantment==null &&
        line.Keywords.Contains(CardKeyword.Exhaust) && line.EnergyCost.GetWithModifiers(CostModifiers.None)==(plus ? 0 : 1),
        $"Indelible Line grants native Steady and Retain once, skips existing Retain (upgraded={plus})");
    EmptyHand();
}
EmptyHand();
var upgradedSword=InHand<Shard>();
dummyHp=dummy.CurrentHp;
await Play(Plus<EdgeScript>(),dummy);
Check(dummyHp-dummy.CurrentHp==12 && hand.Cards.Count==1 && upgradedSword.Enchantment is EdgeRune &&
    upgradedSword.Tags.Contains(CardTag.Strike),"Inscribed Strike+ deals 12 and grants Swordname without drawing");
EmptyHand();
var sword=InHand<Shard>();
dummyHp=dummy.CurrentHp;
await Play(combat.CreateCard<EdgeScript>(player),dummy);
Check(dummyHp-dummy.CurrentHp==9 && hand.Cards.Count==1 && sword.Enchantment is EdgeRune,
    "Inscribed Strike deals 9 and grants Swordname without drawing");
Check(sword.Tags.Contains(CardTag.Strike) && !ModelDb.Card<Shard>().Tags.Contains(CardTag.Strike), "Strike tag localized to enchanted copy");
var ward=InHand<Veil>();
await Play(combat.CreateCard<GuardScript>(player));
Check(ward.Tags.Contains(CardTag.Defend) && !ModelDb.Card<Veil>().Tags.Contains(CardTag.Defend), "Defend tag");
await Play(combat.CreateCard<Apprentice>(player));
var oldBlock=self.Block;
dummyHp=dummy.CurrentHp;
await Play(sword,dummy);
var wardDiscard=combat.CreateCard<Defend>(player);
Imprint<Steady>(wardDiscard);
recoveryPile.AddInternal(wardDiscard,0,silent:true);
await Play(ward);
Check(dummyHp-dummy.CurrentHp==12 && self.Block-oldBlock==5 && wardDiscard.Pile==drawPile,
    "First Principles adds 2 to tagged Strike and tagged Metabolism");
EmptyHand();
var might=InHand<Shard>();
await Play(combat.CreateCard<MightScript>(player),dummy);
await Play(might,dummy);
await Play(might,dummy);
Check(self.GetPowerAmount<StrengthPower>()==1, "Might once per combat");
var grace=InHand<Shard>();
await Play(combat.CreateCard<DexterScript>(player));
await Play(grace,dummy);
await Play(grace,dummy);
Check(self.GetPowerAmount<DexterityPower>()==1, "Grace once per combat");
self.SetCurrentHpInternal(64);
EmptyHand();
var pact=InHand<SharedKnot>();
await Play(combat.CreateCard<MirrorScript>(player));
await Play(pact,dummy);
Check(dummy.GetPowerAmount<WeakPower>()==2 && self.GetPowerAmount<WeakPower>()==2, "Aggravation multiplies first debuffs");
await Play(pact,dummy);
Check(dummy.GetPowerAmount<WeakPower>()==3 && self.GetPowerAmount<WeakPower>()==3, "Aggravation spent");
foreach(var spent in new CardModel[]{might,grace,pact})
    Check(spent.Enchantment?.Status==EnchantmentStatus.Disabled && !HasHalo(spent),
        $"{spent.Enchantment?.Id.Entry} grey after first use");
var rift=InHand<NeedleStrike>();
Offline.NextPreviewIndex=0;
await Play(combat.CreateCard<RiftScript>(player),dummy);
await Play(rift,dummy);
Check(dummy.GetPowerAmount<WeakPower>()==4, "Ink Blot applies 1 Weak via native Inky");
var dusk=InHand<NeedleStrike>();
Offline.NextPreviewIndex=1;
await Play(combat.CreateCard<RiftScript>(player),dummy);
await Play(dusk,dummy);
Check(dummy.GetPowerAmount<VulnerablePower>()==1, "Pollution applies 1 Vulnerable");
EmptyHand();
var spark=InHand<Shard>();
var heart=InHand<Shard>();
await Play(combat.CreateCard<SparkScript>(player),dummy);
await Play(combat.CreateCard<HeartScript>(player));
var fatal=new DamageResult(dummy,ValueProp.Move){WasTargetKilled=true};
var energy=player.PlayerCombatState.Energy;
size=hand.Cards.Count;
await spark.Enchantment!.AfterDamageGiven(ctx,self,fatal,ValueProp.Move,dummy,spark);
Check(player.PlayerCombatState.Energy==energy+1 && hand.Cards.Count==size+1,"Fatal energy and draw");
var max=self.MaxHp;
await heart.Enchantment!.AfterDamageGiven(ctx,self,fatal,ValueProp.Move,dummy,heart);
Check(self.MaxHp==max+1,"Fatal max HP");
EmptyHand();
var prismTarget=InHand<Shard>();
Imprint<Steady>(prismTarget);
var prism=(EchoPrism)ModelDb.Relic<EchoPrism>().ToMutable();
player.AddRelicInternal(prism,silent:true);
await prism.BeforeCombatStart();
var enchanted=hand.Cards.First(c=>c.Enchantment!=null);
Check(Hook.ModifyCardPlayCount(combat,enchanted,1,dummy,out var mods)==2,"first play echoes");
await Hook.AfterModifyingCardPlayCount(combat,enchanted,mods);
Check(Hook.ModifyCardPlayCount(combat,enchanted,1,dummy,out _)==1,"prism spent");
EmptyHand();
var potion=ModelDb.Potion<AstralInk>().ToMutable();
potion.Owner=player;
async Task UseInk() => await (Task)AccessTools.Method(typeof(AstralInk),"OnUse").Invoke(potion,[ctx,self])!;
bool InkEnabled() => MegaCrit.Sts2.Core.Nodes.Potions.NPotionPopup.CanEnableUseButton(
    potion.Usage, true, potion.PassesCustomUsabilityCheck);
var savedDiscard=recoveryPile.Cards.ToArray();
foreach(var c in savedDiscard) recoveryPile.RemoveInternal(c,silent:true);
Check(!InkEnabled(), "Nebula Ink is disabled with an empty hand");
var potTarget=Plus<Shard>();
hand.AddInternal(potTarget,silent:true);
var potChoices=Offline.Choices;
Check(InkEnabled() && recoveryPile.Cards.Count==0, "Nebula Ink is usable with an empty discard pile");
Offline.NextPreviewIndex=1;
await UseInk();
Check(potion.Rarity == MegaCrit.Sts2.Core.Entities.Potions.PotionRarity.Rare &&
      Offline.Choices == potChoices + 1 && Offline.LastHandSource==potion && Offline.LastManual &&
      !Offline.PreviewCanSkip && Offline.LastPreviews.Length == 3 &&
      Offline.LastPreviews.All(c=>c is Shard && c.IsUpgraded && c.IsEnchantmentPreview && c!=potTarget &&
          c.Enchantment is SparkRune or HeartRune or MirrorRune or FeatherRune or TitanRune or ReverseRune or Glam or Instinct) &&
      Offline.LastPreviews.Select(c=>c.Enchantment!.Id).Distinct().Count()==3 &&
      potTarget.Enchantment?.Id == Offline.LastPreviews[1].Enchantment?.Id &&
      potTarget.Enchantment?.Amount == Offline.LastPreviews[1].Enchantment?.Amount && HasHalo(potTarget) &&
      hand.Cards.Single()==potTarget && potTarget.IsUpgraded && recoveryPile.Cards.Count==0,
      "Nebula Ink selects one hand target explicitly and applies the middle of three upgraded previews to that exact card");
var previousInk = potTarget.Enchantment;
var discardedInkTarget=combat.CreateCard<Veil>(player);
recoveryPile.AddInternal(discardedInkTarget,silent:true);
var plainZero = InHand<Spatter>();
var otherTarget = InHand<Defend>();
await UseInk();
Check(Offline.LastPreviews.Length == 3 && Offline.LastPreviews.All(c=>c is Spatter && c.IsEnchantmentPreview) &&
      Offline.LastPreviews.Select(c=>c.Enchantment!.Id).Distinct().Count() == 3 &&
      plainZero.Enchantment?.Id == Offline.LastPreviews.Last().Enchantment?.Id && HasHalo(plainZero) &&
      potTarget.Enchantment == previousInk && otherTarget.Enchantment==null && hand.Cards.SequenceEqual([potTarget,plainZero,otherTarget]) &&
      discardedInkTarget.Enchantment==null && recoveryPile.Cards.Single()==discardedInkTarget,
      "Nebula Ink fills three choices on a zero-cost skill without touching other hand cards or a valid discard");
Offline.NextPreviewIndex=0;
await UseInk();
Check(otherTarget.Enchantment?.Id==Offline.LastPreviews[0].Enchantment?.Id && otherTarget.Enchantment!=null &&
      !InkEnabled(),"Nebula Ink applies the first preview and disables use when only the discard pile is eligible");
var priorPreviews=Offline.LastPreviews;
var lastChoices=Offline.Choices;
await UseInk();
Check(Offline.Choices == lastChoices && Offline.LastPreviews == priorPreviews && hand.Cards.Count == 3 &&
      discardedInkTarget.Pile==recoveryPile && discardedInkTarget.Enchantment==null,
      "Nebula Ink never falls back to a discarded card");
await Play(combat.CreateCard<LostAlphabet>(player));
Check(discardedInkTarget.Pile==hand && discardedInkTarget.Enchantment!=null && Offline.LastPreviews.Length==3 &&
      Offline.LastPreviews.All(c=>c is Veil),"Lost Alphabet still enchants and returns the same discarded card ignored by Nebula Ink");
foreach(var c in savedDiscard) recoveryPile.AddInternal(c,silent:true);
AssemblyInfo.Init();
using (var metadata = File.OpenRead("Scar.json"))
    AssemblyInfo.ModMap![typeof(Tattooist).Assembly] = new Mod
    {
        path = Path.GetFullPath("Scar.json"),
        manifest = ModManifest.ReadFromStream(metadata, out _),
        assemblies = [typeof(Tattooist).Assembly]
    };
harmony.Patch(AccessTools.Method(typeof(MegaCrit.Sts2.Core.Multiplayer.Serialization.ModelIdSerializationCache),"Init"),
    transpiler:new HarmonyMethod(typeof(Offline), nameof(Offline.SilenceInfo)));
MegaCrit.Sts2.Core.Multiplayer.Serialization.ModelIdSerializationCache.Init();
foreach(var original in new CardModel[]{ModelDb.Card<Starfall>().ToMutable(),ModelDb.Card<Shard>().ToMutable()})
{
    original.Owner=player;
    Imprint<BurdenRune>(original);
    var loaded=CardModel.FromSerializable(original.ToSerializable());
    int surcharge=original.EnergyCost.CostsX ? 0 : 1;
    Check(loaded.Enchantment is BurdenRune rune && loaded.EnergyCost.CostsX==original.EnergyCost.CostsX &&
        rune.TryModifyEnergyCostInCombat(loaded,2,out var quoted)==(surcharge==1) && quoted==2+surcharge,
        $"Permanent Burden keeps the correct surcharge after save/load on {loaded.Id.Entry}");
}
var legacyCard=ModelDb.Card<Defend>().ToMutable();
legacyCard.Owner=player;
Imprint<Steady>(legacyCard);
var legacySave=legacyCard.ToSerializable();
legacySave.Enchantment!.Id=new ModelId(ModelDb.Enchantment<Steady>().Id.Category,"SCAR-MEMORY_RUNE");
var migrated=CardModel.FromSerializable(legacySave);
Check(migrated.Enchantment is Steady && migrated.Keywords.Contains(CardKeyword.Retain) &&
    migrated.ToSerializable().Enchantment!.Id==ModelDb.Enchantment<Steady>().Id &&
    legacySave.Enchantment.Id.Entry=="SCAR-MEMORY_RUNE","Old Memory save loads as native Steady with Retain without mutating the save");
var oldReflux=ModelDb.Card<InkSpear>().ToMutable();
oldReflux.Owner=player;
var oldRefluxSave=oldReflux.ToSerializable();
oldRefluxSave.Id=new ModelId(oldReflux.Id.Category,"SCAR-SPRING_SCRIPT");
var oldMendingSave=legacyCard.ToSerializable();
oldMendingSave.Enchantment!.Id=new ModelId(ModelDb.Enchantment<Steady>().Id.Category,"SCAR-SPRING_RUNE");
Check(CardModel.FromSerializable(oldRefluxSave) is DeprecatedCard &&
      oldRefluxSave.Id.Entry=="SCAR-SPRING_SCRIPT","An old Reflux uses the game's retired card fallback");
Check(CardModel.FromSerializable(oldMendingSave).Enchantment is DeprecatedEnchantment &&
      oldMendingSave.Enchantment.Id.Entry=="SCAR-SPRING_RUNE","Old Mending uses the game's retired enchantment fallback");
var prismId=ModelDb.Relic<EchoPrism>().Id;
var retiredId=new ModelId(prismId.Category,"SCAR-INK_HOURGLASS");
var retiredSave=new RunSaves.SerializableRelic
{
    Id=retiredId, Props=new RunSaves.SavedProperties { ints=[new("Victories",1)] }
};
Check(RelicModel.FromSerializable(retiredSave) is DeprecatedRelic && retiredSave.Id==retiredId,
    "Old Settling Hourglass uses the game's inert retired relic fallback even with a stored victory");
var oldBag=RelicGrabBag.FromSerializable(new RunSaves.SerializableRelicGrabBag
{
    RelicIdLists=new() { [RelicRarity.Shop]=[retiredId,prismId] }
});
Check(oldBag.ToSerializable().RelicIdLists[RelicRarity.Shop].SequenceEqual([prismId]),
      "An old shop bag skips the retired hourglass and retains Echo Prism");
var workshop=(PocketAtelier)ModelDb.Relic<PocketAtelier>().ToMutable();
player.AddRelicInternal(workshop,silent:true);
var options = new List<RestSiteOption>();
Check(workshop.TryModifyRestSiteOptions(player,options) && !workshop.TryModifyRestSiteOptions(player,options),"single rest option");
Offline.CancelDeck = true;
var previewsBeforeCancel = Offline.LastPreviews;
Check(!await options.Single().OnSelect() && previewsBeforeCancel==Offline.LastPreviews &&
    player.Deck.Cards.All(c=>c.Enchantment==null),"Cancel before choosing a deck card leaves the workshop and deck untouched");
Offline.NextPreviewIndex=1;
Check(player.Deck.Cards.All(c=>c.Enchantment==null) && await options.Single().OnSelect() &&
    player.Deck.Cards.Count(c=>c.Enchantment!=null)==1,"rest site enchants deck");
var workshopPreviews = Offline.LastPreviews;
Check(workshopPreviews.Length==3 && workshopPreviews.Select(c=>c.Enchantment!.Id).Distinct().Count()==3 &&
    workshopPreviews.All(c=>c.IsEnchantmentPreview && !player.Deck.Cards.Contains(c)) && !Offline.PreviewCanSkip,
    "Etch offers three different enchantment types on detached previews");
var etchedOriginal=player.Deck.Cards.Single(c=>c.Enchantment!=null);
Check(etchedOriginal.Enchantment!.Id==workshopPreviews[1].Enchantment!.Id &&
    etchedOriginal.Enchantment.Amount==workshopPreviews[1].Enchantment!.Amount &&
    etchedOriginal.Enchantment!=workshopPreviews[1].Enchantment,"Etch applies only the second preview to the original deck card");
foreach (var permanent in player.Deck.Cards.Where(c=>c.Enchantment!=null))
{
    var restored=CardModel.FromSerializable(permanent.ToSerializable());
    Check(restored.Enchantment?.Id==permanent.Enchantment!.Id && restored.Enchantment!.Amount==permanent.Enchantment.Amount,
        "permanent enchantment save round trip: " + permanent.Enchantment.Id);
}
await CheckWorkshopPersistence();

async Task CheckWorkshopPersistence()
{
    var camper=(Player)ctor.Invoke([scar, 2UL, 74, 74, 3, 99, 3, 0, new RelicGrabBag(),
        new UnlockState([], [], 0), null, null, null, null, null]);
    camper.InitializeSeed("scar-etch");
    var atelier=(PocketAtelier)ModelDb.Relic<PocketAtelier>().ToMutable();
    camper.AddRelicInternal(atelier,silent:true);
    var rest=new List<RestSiteOption>();
    atelier.TryModifyRestSiteOptions(camper,rest);
    var etch=rest.Single();
    Check(!etch.IsEnabled && !await etch.OnSelect(),"Etch is disabled without an eligible card");
    Offline.CombatActive=false;
    try
    {
        CardModel[] deck=[ModelDb.Card<NeedleStrike>().ToMutable(),ModelDb.Card<Defend>().ToMutable(),ModelDb.Card<Linework>().ToMutable()];
        foreach(var c in deck)
        {
            c.Owner=camper;
            c.UpgradeInternal(true);
            c.FinalizeUpgradeInternal();
            camper.Deck.AddInternal(c,silent:true);
        }
        for(int index=0;index<3;index++)
        {
            var target=deck[index];
            Offline.NextPreviewIndex=index;
            Offline.BeforePreview=cards=>Check(target.Enchantment==null && cards.Count==3 &&
                cards.All(c=>c.Id==target.Id && c!=target && c.IsUpgraded && c.IsEnchantmentPreview &&
                    c.Enchantment is Rune or Sharp or Nimble or Adroit or Swift or Steady) &&
                cards.Select(c=>c.Enchantment!.Id).Distinct().Count()==3, "Etch previews preserve upgrades and leave the target blank until confirmation");
            Check(etch.IsEnabled && await etch.OnSelect(),"Etch accepts an unenchanted deck card outside combat");
            var choice=Offline.LastPreviews[index];
            Check(target.Enchantment?.Id==choice.Enchantment!.Id && target.Enchantment!.Amount==choice.Enchantment.Amount &&
                camper.Deck.Cards.SequenceEqual(deck) && target.IsUpgraded && !target.IsEnchantmentPreview &&
                deck.Count(c=>c.Enchantment!=null)==index+1, $"Etch choice {index+1} matches its preview and preserves the original card");
        }
        Check(!etch.IsEnabled && !await etch.OnSelect(),"Etch never overwrites an existing permanent enchantment");
    }
    finally { Offline.CombatActive=true; Offline.BeforePreview=null; }

    // Exercise every permanently eligible type and value, independently of
    // which three random choices the workshop UI happened to offer above.
    var engraving=typeof(Entry).Assembly.GetType("Scar.Engraving")!;
    var getOptions=AccessTools.Method(engraving,"Options");
    var apply=AccessTools.Method(engraving,"Apply");
    var tested=new HashSet<(ModelId,int)>();
    foreach(var template in new CardModel[]{ModelDb.Card<NeedleStrike>(),ModelDb.Card<Defend>(),ModelDb.Card<Linework>(),ModelDb.Card<IronWave>()})
    {
        var blank=template.ToMutable();
        blank.Owner=camper;
        var candidates=(List<(EnchantmentModel model,int amount)>)getOptions.Invoke(null,[blank,false,true])!;
        foreach(var (model,amount) in candidates)
        {
            if(!tested.Add((model.Id,amount))) continue;
            var target=template.ToMutable();
            target.Owner=camper;
            camper.Deck.AddInternal(target,silent:true);
            Check((bool)apply.Invoke(null,[target,model,amount,null,PileType.Deck])! &&
                target.Enchantment?.Id==model.Id && target.Enchantment.Amount==amount,
                $"Permanent deck application of {model.Id.Entry} {amount}");
        }
    }
    Check(tested.Count==23 && tested.Select(x=>x.Item1).Distinct().Count()==18,
        "All 18 workshop enchantments and all 23 value variants covered before saving");
    static (ModelId, int, ModelId, int, int) Snapshot(CardModel c) =>
        (c.Id,c.CurrentUpgradeLevel,c.Enchantment!.Id,c.Enchantment.Amount,c.EnergyCost.GetWithModifiers(CostModifiers.None));
    var beforeSave=camper.Deck.Cards.Select(Snapshot).ToArray();
    var json=JsonSerializationUtility.ToJson(new SerializableRun { Players=[camper.ToSerializable()] });
    var saved=JsonSerializationUtility.FromJson<SerializableRun>(json);
    Check(saved.Success,"Game run save JSON round trip includes the etched deck");
    var loaded=Player.FromSerializable(saved.SaveData!.Players.Single());
    foreach(var card in loaded.Deck.Cards) card.Owner ??= loaded;
    Check(loaded.Deck.Cards.Select(Snapshot).SequenceEqual(beforeSave),
        "Reload restores exact card IDs, upgrades, enchantment IDs and amounts");
    for(int fight=1;fight<=2;fight++)
    {
        loaded.ResetCombatState();
        var state=new CombatState();
        state.AddPlayer(loaded);
        loaded.PopulateCombatState(new MegaCrit.Sts2.Core.Random.Rng(1337),state);
        var drawn=loaded.PlayerCombatState!.DrawPile.Cards;
        Check(drawn.Count==beforeSave.Length && drawn.All(c=>c.DeckVersion?.Enchantment is { } e && c.Enchantment!=e &&
            c.Enchantment?.Id==e.Id && c.Enchantment.Amount==e.Amount && !HasHalo(c)),
            $"Battle {fight} uses independent permanent deck enchantments without a temporary halo");
        CardCmd.ClearEnchantment(drawn[0]);
        loaded.AfterCombatEnd();
        state.RemoveCreature(loaded.Creature,true);
        Check(loaded.Deck.Cards.Select(Snapshot).SequenceEqual(beforeSave),
            $"Clearing combat ink and ending battle {fight} leave every original enchantment intact");
    }
}
EmptyHand();
await Play(combat.CreateCard<ThunderDrum>(player));
await Play(combat.CreateCard<PainJournal>(player));
MegaCrit.Sts2.Core.Context.LocalContext.NetId=player.NetId;
await Hook.AfterSideTurnEnd(combat,self.Side,[self]);
MegaCrit.Sts2.Core.Context.LocalContext.NetId=null;
Check(!InkLedger.Debuffed(player),"turn reset");
await Play(combat.CreateCard<AmberSeal>(player));
dummyHp=dummy.CurrentHp;
await PowerCmd.Apply<FrailPower>(ctx,self,2,self,null);
Check(!InkLedger.Debuffed(player) && dummyHp==dummy.CurrentHp && hand.Cards.Count==0,"Artifact blocks triggers");
await PowerCmd.Apply<FrailPower>(ctx,self,2,self,null);
Check(InkLedger.Debuffed(player) && dummyHp-dummy.CurrentHp==7 && hand.Cards.Count==1,"one trigger per debuff application");
await Play(combat.CreateCard<FrailWard>(player));
oldBlock=self.Block;
await Play(Plus<Defend>());
Check(self.Block-oldBlock==9,$"Frail mitigation on Defend+ with First Principles expected 9, received {self.Block-oldBlock}, Dex={self.GetPowerAmount<DexterityPower>()}, Frail={self.GetPowerAmount<FrailPower>()}");
var hp=self.CurrentHp;
var str=self.GetPowerAmount<StrengthPower>();
await Play(combat.CreateCard<BloodPact>(player),self);
Check(self.CurrentHp==hp-3 && self.GetPowerAmount<StrengthPower>()==str+3,"self target");
hp=dummy.CurrentHp;
await Play(combat.CreateCard<BloodPact>(player),dummy);
Check(dummy.CurrentHp==hp-3 && dummy.GetPowerAmount<StrengthPower>()==3,"enemy target");
await Play(combat.CreateCard<TwinKoi>(player));
await prism.BeforeCombatStart();
Check(Hook.ModifyCardPlayCount(combat,hit,1,dummy,out mods)==3,"Binary Star and Echo Prism add one replay each");
await Hook.AfterModifyingCardPlayCount(combat,hit,mods);
Check(Hook.ModifyCardPlayCount(combat,hit,1,dummy,out _)==1,"both replay bonuses spent");
EmptyHand();
var momentum=InHand<Shard>();
Imprint<Momentum>(momentum,2);
await Play(combat.CreateCard<Overpaint>(player));
await Play(momentum,dummy);
Check(momentum.Enchantment!.EnchantDamageAdditive(10,ValueProp.Move)==4 && momentum.Enchantment.Amount==2,
    "Mirror Form doubles Momentum increments without changing the source");
Check(self.GetPower<OverpaintPower>()!.DynamicVars["Factor"].IntValue==2,"first mirror displays 2x");
Check(ancientTarget.GetEnchantedReplayCount()==2,"Spiral provides two replays under Mirror Form");
await Play(combat.CreateCard<Overpaint>(player));
await Play(momentum,dummy);
Check(momentum.Enchantment!.EnchantDamageAdditive(10,ValueProp.Move)==10,"two mirrors add six to the previous Momentum bonus");
var nativeReplay=InHand<NeedleStrike>();
Imprint<Spiral>(nativeReplay);
Check(nativeReplay.GetEnchantedReplayCount()==3,"triple native Spiral replay");
var nativeSwift=InHand<Shard>();
Imprint<Swift>(nativeSwift);
size=hand.Cards.Count;
await Play(nativeSwift,dummy);
await Play(nativeSwift,dummy);
Check(hand.Cards.Count==size+3,"Swift draws the amplified amount on the first play only");
EmptyHand();
var nativeSown=InHand<Shard>();
Imprint<Sown>(nativeSown);
energy=player.PlayerCombatState.Energy;
await Play(nativeSown,dummy);
await Play(nativeSown,dummy);
Check(player.PlayerCombatState.Energy==energy+3,"Sown grants triple energy once");
var nativeInky=InHand<NeedleStrike>();
Imprint<Inky>(nativeInky,1);
var weakBefore=dummy.GetPowerAmount<WeakPower>();
var firstWeak=nativeInky.Enchantment!.DynamicVars.Weak.IntValue;
await Play(nativeInky,dummy);
Check(dummy.GetPowerAmount<WeakPower>()-weakBefore==3*firstWeak,"Inky triples Weak in one application");
var mirroredPollution=InHand<NeedleStrike>();
Imprint<PollutionRune>(mirroredPollution);
var vulnerabilityBefore=dummy.GetPowerAmount<VulnerablePower>();
await Play(mirroredPollution,dummy);
Check(dummy.GetPowerAmount<VulnerablePower>()-vulnerabilityBefore==3,"Pollution mirrors the native Inky multiplier");
await PowerCmd.Remove(dummy.GetPower<VulnerablePower>()!);
var nativeAdroit=InHand<Shard>();
Imprint<Adroit>(nativeAdroit,3);
var mirroredBlock=self.Block;
await Play(nativeAdroit,dummy);
Check(self.Block-mirroredBlock==8, $"Adroit scales before Dexterity and Frail ({self.Block-mirroredBlock})");
var mirroredInstinct=InHand<Shard>();
Imprint<Instinct>(mirroredInstinct);
Check(mirroredInstinct.Enchantment!.EnchantDamageMultiplicative(10,ValueProp.Move)==6,"Instinct scales with Mirror Form");

EmptyHand();
var newMight=InHand<Shard>();
await Play(combat.CreateCard<MightScript>(player),dummy);
str=self.GetPowerAmount<StrengthPower>();
await Play(newMight,dummy);
await Play(newMight,dummy);
Check(self.GetPowerAmount<StrengthPower>()==str+3, "Mirror Form x2 triples the first-use reward exactly once");
Check(Hook.ModifyEnergyCostInCombat(combat,feather,2)==0 && titan.EnergyCost.GetAmountToSpend()==3 &&
    Hook.ModifyEnergyCostInCombat(combat,cost,1)==2, "Mirror Form preserves fixed and increased costs");
Check(titan.Enchantment!.EnchantDamageMultiplicative(10,ValueProp.Move)==9 &&
    cost.Enchantment!.ModifyDamageMultiplicative(dummy,10,ValueProp.Move,self,cost,null)==2.5m, "Mirror Form triples the Burden bonus and Giant Star multiplier");
EmptyHand();
var eligible=InHand<Veil>();
await Play(combat.CreateCard<Spatter>(player));
var applied=eligible.Enchantment;
await Play(combat.CreateCard<Spatter>(player));
Check(applied!=null && eligible.Enchantment==applied, "random effects never overwrite");
await Play(combat.CreateCard<Overpaint>(player));
await Play(momentum,dummy);
Check(self.GetPower<OverpaintPower>()!.DynamicVars["Factor"].IntValue==4,"three mirrors display 4x");
Check(momentum.Enchantment!.EnchantDamageAdditive(10,ValueProp.Move)==18,"three mirrors give four times the next Momentum increase");
var discard=player.PlayerCombatState.DiscardPile;
var discardedAttack=combat.CreateCard<Shard>(player);
var discardedDefense=combat.CreateCard<Veil>(player);
var discardedPlain=combat.CreateCard<Shard>(player);
foreach (var c in new CardModel[]{discardedAttack, discardedPlain, discardedDefense}) discard.AddInternal(c,silent:true);
Imprint<Steady>(discardedAttack);
Imprint<Steady>(discardedDefense);
// Substitute only the game's auto-play presentation and target-selection boundary.
harmony.Patch(AccessTools.Method(typeof(CardCmd),nameof(CardCmd.AutoPlay)),prefix:new HarmonyMethod(typeof(Offline),nameof(Offline.AutoPlay)));
Offline.PlayCard = c => Play(c, c.TargetType==TargetType.AnyEnemy ? dummy : null);
var pages=InHand<LostPages>();
CheckDisplay(pages, "CalculatedCards", 2, "カードを2枚プレイする。", "Plays 2 cards");
discardedAttack.AddKeyword(CardKeyword.Unplayable);
CheckDisplay(pages, "CalculatedCards", 1, "カードを1枚プレイする。", "Plays 1 card");
discardedAttack.RemoveKeyword(CardKeyword.Unplayable);
await Play(pages);
Check(Offline.AutoPlayed.Count==2 && Offline.AutoPlayed.Contains(discardedAttack) && Offline.AutoPlayed.Contains(discardedDefense)
      && !Offline.AutoPlayed.Contains(discardedPlain),"Scattered Pages plays both enchanted discard cards exactly once");
var isTemporary=AccessTools.Method(typeof(Entry).Assembly.GetType("Scar.TemporaryInkVisuals"),"Temporary");
Check((bool)isTemporary.Invoke(null,[discardedAttack])! && !(bool)isTemporary.Invoke(null,[discardedPlain])! &&
      !(bool)isTemporary.Invoke(null,[player.Deck.Cards.First(c=>c.Enchantment!=null)])!,
      "combat-only ink is distinguished from plain and permanent deck cards");
foreach(var original in cards.Where(c=>!played.Contains(c.GetType())).ToArray())
{
    EmptyHand();
    InHand<Shard>(); InHand<Veil>();
    var live=combat.CreateCard(original,player);
    await Play(live, live.TargetType == TargetType.AnyEnemy ? dummy : null);
}
Check(played.Count==82,"all 82 card effects executed");
Check(player.Deck.Cards.Count(c=>c.Enchantment!=null)==1,"only Pocket Atelier affects the original deck");

// Use live models, the actual combat RNG and the same candidate selection as
// single rolls and previews. Keep the sampling after the gameplay scenarios.
async Task CheckCombatPool()
{
    var engraving = typeof(Entry).Assembly.GetType("Scar.Engraving")!;
    var options = AccessTools.Method(engraving, "Options");
    var drawOne = AccessTools.Method(engraving, "Draw");
    var rollWeight = AccessTools.Method(engraving, "CombatWeight");
    var applyInk = AccessTools.Method(engraving, "Apply");
    List<(EnchantmentModel model, int amount)> PoolFor(CardModel c, bool deck = false) =>
        (List<(EnchantmentModel, int)>)options.Invoke(null, [c, false, deck])!;
    EmptyHand();
    var strike = InHand<NeedleStrike>();
    var blank = InHand<Defend>();
    var multi = InHand<ThornCrown>();
    var oath = InHand<TwinOath>();
    var x = InHand<Starfall>();
    var basic = InHand<Shard>();
    var power = InHand<LiquidForm>();
    var examples = new CardModel[]{strike,blank,multi,oath,x,basic,power};
    var candidates = examples.SelectMany(target => PoolFor(target).Select(p => (target,p.model,p.amount))).ToList();
    var distinct = candidates.DistinctBy(row => row.model.Id).ToList();
    Check(distinct.Count == 32 && distinct.Count(row => row.model is Rune) == 13 &&
        candidates.All(row => row.model.CanEnchant(row.target)) &&
        candidates.All(row => row.model is not (Goopy or Imbued or MegaCrit.Sts2.Core.Models.Enchantments.Clone)),
        $"32 combat enchantments, 13 Scar and 19 vanilla, found {distinct.Count} eligible types");
    Check(examples.SelectMany(c => PoolFor(c,true)).Select(p => p.model).DistinctBy(m => m.Id).Count()==18 &&
        examples.SelectMany(c => PoolFor(c,true)).All(p => p.model is Rune or Adroit or Sharp or Nimble or Swift or Steady) &&
        PoolFor(strike).Count(p=>p.model is Steady)==1 && PoolFor(strike,true).Count(p=>p.model is Steady)==1,
        "Workshop rolls offer 18 candidates, including Steady exactly once in each pool");
    Check(PoolFor(x).Count(p=>p.model is BurdenRune)==1 && PoolFor(x,true).Count(p=>p.model is BurdenRune)==1 &&
        PoolFor(blank).All(p=>p.model is not BurdenRune), "Burden enters combat and deck rolls for X attacks only among X cards");
    Check(PoolFor(strike).Any(p=>p.model is TezcatarasEmber) && PoolFor(strike).Any(p=>p.model is Spiral) &&
        PoolFor(multi).All(p=>p.model is not (TezcatarasEmber or Spiral)) &&
        PoolFor(x).All(p=>p.model is not (Slither or SlumberingEssence or TezcatarasEmber)) &&
        PoolFor(blank).All(p=>p.model is not (Inky or Instinct or Corrupted or Vigorous or Momentum)) &&
        PoolFor(oath).Any(p=>p.model is SoulsPower) && PoolFor(oath).All(p=>p.model is not SlumberingEssence),
        "Native random filters respect targeting, Exhaust, tags, X and zero costs");
    static int[] Strengths(EnchantmentModel model) => model switch {
        Sharp or Nimble => [3,6], Swift or GraceRune or MightRune => [1,2],
        Momentum => [5], Vigorous => [8], Adroit => [3], _ => [1] };
    foreach (bool deckRoll in new[]{false,true})
    {
        var pools = examples.Select(c=>PoolFor(c,deckRoll)).ToList();
        Check(pools.SelectMany(p=>p).DistinctBy(p=>(p.model.Id,p.amount)).Count()==(deckRoll?23:37) &&
            pools.All(pool=>pool.GroupBy(p=>p.model.Id).All(g=>g.Select(p=>p.amount).Order().SequenceEqual(Strengths(g.First().model)))),
            $"All five enchantments roll both exact amounts, one entry per strength (deck={deckRoll})");
    }
    Check(distinct.All(p => (int)rollWeight.Invoke(null,[p.model])! == (p.model switch {
            Rune => 4, Glam or Instinct or TezcatarasEmber => 1, _ => 2 })),
        "Every combat enchantment has 4:2:1 weight per strength");
    var sample = new List<(EnchantmentModel model, int amount)> {
        (ModelDb.Enchantment<GraceRune>(),1), (ModelDb.Enchantment<Sown>(),1), (ModelDb.Enchantment<Glam>(),1) };
    // NullRunState creates a fresh generator on each access. Use a single
    // seeded combat stream just as a real RunState does.
    var combatRng = new RunRngSet("SCAR-ENCHANTMENT-TEST").CombatCardGeneration;
    var variants = PoolFor(multi).Where(p => Strengths(p.model).Length==2).ToList();
    var seen = new HashSet<(EnchantmentModel,int)>();
    for(int trial=0;trial<500;trial++)
    {
        var pool = variants.ToList();
        while(pool.Count>0)
        {
            var choice=((EnchantmentModel model,int amount))drawOne.Invoke(null,[combatRng,pool])!;
            if(pool.Any(p=>p.model.Id==choice.model.Id)) throw new Exception("Duplicate strength option");
            seen.Add(choice);
        }
    }
    Check(seen.Count==10 && seen.SetEquals(variants),"All 10 strengths drawn without duplicate types in one offer");
    int[] counts = new int[3];
    for(int trial=0;trial<70000;trial++)
    {
        var pool = sample.ToList();
        var chosen = ((EnchantmentModel model,int amount))drawOne.Invoke(null,[combatRng,pool])!;
        if(pool.Count!=2 || pool.Contains(chosen)) throw new Exception("Repeated weighted choice");
        counts[sample.IndexOf(chosen)]++;
    }
    Check(Math.Abs(counts[0]-40000)<800 && Math.Abs(counts[1]-20000)<800 && Math.Abs(counts[2]-10000)<800,
        $"70000 three-way combat rolls (Scar / event / Ancient) = {counts[0]} / {counts[1]} / {counts[2]}");
    EmptyHand();
    var siphon = combat.CreateCard<ManaSiphon>(player);
    foreach(var (target,model,amount) in candidates.DistinctBy(p=>(p.model.Id,p.amount))
        .Where(p=>p.model is not Rune || Strengths(p.model).Length==2))
    {
        var live = combat.CreateCard(target.CanonicalInstance!,player);
        hand.AddInternal(live,silent:true);
        var originalCost = live.EnergyCost.GetWithModifiers(CostModifiers.None);
        var originalKeywords = live.Keywords.ToHashSet();
        var preview = (CardModel)live.MutableClone();
        preview.IsEnchantmentPreview = true;
        preview.EnchantInternal(model.ToMutable(),amount);
        preview.Enchantment!.ModifyCard();
        bool ok = (bool)applyInk.Invoke(null,[live,model,amount,null,PileType.Hand])!;
        if(!ok || !HasHalo(live) || live.Enchantment?.Id!=preview.Enchantment.Id ||
            live.Enchantment.Amount!=amount || live.Enchantment.Amount!=preview.Enchantment.Amount || !live.Keywords.SetEquals(preview.Keywords) ||
            live.EnergyCost.GetWithModifiers(CostModifiers.None)!=preview.EnergyCost.GetWithModifiers(CostModifiers.None) ||
            PoolFor(live).Count!=0) throw new Exception($"Combat preview or application mismatch for {model.Id}");
        await Play(siphon);
        Check(live.Enchantment==null && originalKeywords.SetEquals(live.Keywords) &&
            live.EnergyCost.GetWithModifiers(CostModifiers.None)==originalCost, $"Combat preview, application and removal of {model.Id} ({amount})");
        EmptyHand();
    }
}
await CheckCombatPool();

void CheckLocalizedCards()
{
    foreach (var (lang, name, enchant, keyword, inkStrike, form) in new[]
    {
        ("jpn", "スカー", "エンチャント", "ストライク", "インクのストライク", "鏡像化"),
        ("eng", "Scar", "Enchantments", "Strike", "Ink Strike", "Mirror Form"),
        ("zhs", "墨痕", "附魔", "打击", "墨水打击", "镜像形态"),
        ("kor", "스카", "인챈트", "타격", "잉크 타격", "거울의 형상")
    })
    {
        SetCardLanguage(lang);
        translations["characters"] = new LocTable("characters", LocalizationChecks.Read(lang,"characters"), null);
        translations["powers"] = new LocTable("powers", LocalizationChecks.Read(lang,"powers"), null);
        var standardName = new LocString("characters", scar.CharacterSelectTitle).GetFormattedText();
        var intro = new LocString("characters", scar.CharacterSelectDesc).GetFormattedText();
        // NDreadNameText.SetNameText uppercases the formatted short title in the current culture.
        var dreadName = scar.ShortTitle.GetFormattedText().ToUpper(locManager.CultureInfo);
        Check(standardName == name && intro.Split('\n') is [var first, var second] && first.Length > 0 &&
              second.Contains($"[gold]{enchant}[/gold]") && !intro.Contains("[red]") && dreadName == "SCAR",
            $"{lang} Standard {standardName} / {enchant}, Dread {dreadName}");
        if (lang == "jpn")
            Check(intro == "知性を得たインクレットの突然変異体。\nインクで刻んだ[gold]エンチャント[/gold]の力で邪魔者を排除する。",
                "Standard Japanese description preserves the requested wording and line break");
        Check(ModelDb.Card<NeedleStrike>().TitleLocString.GetFormattedText() == keyword &&
              ModelDb.Card<PaleStrike>().TitleLocString.GetFormattedText() == inkStrike &&
              ModelDb.Card<PaleStrike>().Rarity == CardRarity.Common,
            $"{lang} basic {keyword} and common {inkStrike} stay distinct");
        Check(ModelDb.Card<Overpaint>() is { Type: CardType.Power, Rarity: CardRarity.Rare } &&
              ModelDb.Card<Overpaint>().TitleLocString.GetFormattedText() == form &&
              ModelDb.Power<OverpaintPower>().Title.GetFormattedText() == form,
            $"{lang} {form} names both the rare card and its Power");
        foreach (var original in cards)
        {
            string id = original.Id.Entry;
            if (cardTables[lang][id+".title"].Contains(keyword) != original.Tags.Contains(CardTag.Strike))
                throw new Exception($"{lang} {id}: Strike name does not match its tag");
            var copy = combat.CreateCard(original,player);
            foreach (bool upgraded in new[]{false,true})
            {
                if (upgraded)
                {
                    copy.UpgradeInternal(true);
                    copy.FinalizeUpgradeInternal();
                }
                string collection = RenderLocalized(copy,false,lang);
                string inCombat = RenderLocalized(copy,true,lang);
                if (copy is RiftScript or Linework or DuskScript)
                {
                    var damage = copy.DynamicVars.Damage.IntValue;
                    var amount = upgraded ? 4 : 3;
                    if (!collection.Contains(damage.ToString()) || (copy is not RiftScript &&
                        (!collection.Contains(amount.ToString()) || copy.DynamicVars["Ink"].IntValue != amount)))
                        throw new Exception($"{lang} {id} upgraded={upgraded}: damage or enchantment amount missing in {collection}");
                }
                if (string.IsNullOrWhiteSpace(collection) || inCombat.IndexOfAny(['{','}','|']) >= 0 ||
                    !inCombat.StartsWith(collection, StringComparison.Ordinal) ||
                    (inCombat != collection) != cardTables[lang][id+".description"].Contains("{InCombat:"))
                    throw new Exception($"{lang} {id} upgraded={upgraded}: {collection} / {inCombat}");
                if (lang is "zhs" or "kor")
                {
                    string expected = copy switch {
                        GhostBlade => lang=="zhs" ? $"锋利{(upgraded ? 10 : 8)}" : $"예리를 {(upgraded ? 10 : 8)}",
                        Runesmith => lang=="zhs" ? $"{(upgraded ? 3 : 2)}种随机" : $"인챈트 {(upgraded ? 3 : 2)}개",
                        PrimeScript => lang=="zhs" ? $"{(upgraded ? 2 : 1)}张手牌" : $"카드 {(upgraded ? 2 : 1)}장",
                        FinalVerse => (lang=="zhs" ? "究极打击" : "궁극의 타격") + (upgraded ? "+" : ""),
                        _ => ""
                    };
                    if (!collection.Contains(expected) ||
                        (copy is FlourishingStrike && collection.Contains(lang=="zhs" ? "随机" : "무작위") == upgraded) ||
                        (copy is FinalVerse && collection.Contains('+') != upgraded) ||
                        (copy is PrismaticInk && Regex.Matches(collection, @"X\+1").Count != (upgraded ? 3 : 0)))
                        throw new Exception($"{lang} {id} upgraded={upgraded}: {collection}");
                }
            }
        }
        Check(true, $"{lang} all 82 cards formatted in and out of combat, normal and upgraded, Strike tags agree");
    }
}

// Exercise actual formatted tips with placeholder texture and pool lookups.
// No base-game translation tables are loaded into the offline harness.
async Task CheckTemporaryTips()
{
    var visuals = typeof(Entry).Assembly.GetType("Scar.TemporaryInkVisuals")!;
    var hoverGetter = AccessTools.PropertyGetter(typeof(EnchantmentModel), "HoverTip");
    var iconGetter = AccessTools.PropertyGetter(typeof(EnchantmentModel), "Icon");
    var duration = new Harmony("scar.test-duration");
    duration.Patch(hoverGetter, postfix:new HarmonyMethod(visuals,"ShowDuration"));
    duration.Patch(iconGetter, prefix:new HarmonyMethod(typeof(Offline),nameof(Offline.SkipIcon)));
    duration.Patch(AccessTools.Method(typeof(MegaCrit.Sts2.Core.Helpers.EnergyIconHelper),"GetPrefix"),
        prefix:new HarmonyMethod(typeof(Offline),nameof(Offline.InkPrefix)));
    CheckLocalizedCards();
    EmptyHand();
    var temp = InHand<NeedleStrike>();
    Imprint<GraceRune>(temp,2);
    var original = ModelDb.Card<Defend>().ToMutable();
    original.Owner=player;
    Imprint<Steady>(original);
    var permanent = combat.CloneCard(original);
    permanent.DeckVersion=original;
    hand.AddInternal(permanent,silent:true);
    var native = InHand<NeedleStrike>();
    Imprint<Sharp>(native,3);
    var fresh = InHand<Defend>();
    await Play(Plus<Runesmith>());
    var preview = Offline.LastPreviews.First();
    var xBurden = InHand<Starfall>();
    Imprint<BurdenRune>(xBurden);
    var fixedBurden = InHand<Shard>();
    Imprint<BurdenRune>(fixedBurden);
    foreach (var lang in LocalizationChecks.Cultures.Keys)
    {
        _=RenderLocalized(temp,true,lang);
        var table = LocalizationChecks.Read(lang,"enchantments");
        translations["enchantments"]=new LocTable("enchantments",table,null);
        foreach (CardModel target in new CardModel[]{InHand<NeedleStrike>(),InHand<Shard>()})
        {
            Imprint<PollutionRune>(target,1);
            var rune=target.Enchantment!;
            var appended=rune.DynamicExtraCardText!.GetFormattedText();
            var all=lang switch { "jpn"=>"すべての敵に","zhs"=>"所有敌人","kor"=>"모든 적",_=>"ALL enemies" };
            Check(rune.DynamicDescription.GetFormattedText().Contains("[blue]1[/blue]") &&
                appended.Contains("[blue]1[/blue]") && appended.Contains(all)==(target.TargetType==TargetType.AllEnemies) &&
                !appended.Contains('{'), $"{lang} Pollution shows 1 Vulnerable and the correct target");
            hand.RemoveInternal(target,silent:true);
        }
        table["STEADY.title"]="Sample";
        table["STEADY.description"]="Sample";
        foreach (var e in new[]{native.Enchantment!,preview.Enchantment!}.Concat(workshopPreviews.Select(c=>c.Enchantment!)))
        {
            table.TryAdd(e.Id.Entry+".title","Sample");
            table.TryAdd(e.Id.Entry+".description","Sample [blue]{Amount}[/blue]");
        }
        translations["enchantments"]=new LocTable("enchantments",table,null);
        string suffix = "\n" + table["SCAR-TEMPORARY_INK.duration"];
        string burdenText = lang switch {
            "jpn" => "コストが[blue]1[/blue]増加し、ダメージが[blue]50%[/blue]増加する。",
            "zhs" => "耗能增加[blue]1[/blue]点，伤害增加[blue]50%[/blue]。",
            "kor" => "비용이 [blue]1[/blue] 증가하고 피해량이 [blue]50%[/blue] 증가합니다.",
            _ => "Costs 1 more. Deals [blue]50%[/blue] more damage."
        };
        Check(temp.Enchantment!.DynamicExtraCardText!.GetFormattedText() == table["SCAR-GRACE_RUNE.extraCardText"].Replace("{Amount}","2") &&
              temp.Enchantment.DynamicDescription.GetFormattedText() == table["SCAR-GRACE_RUNE.description"].Replace("{Amount}","2"),
              lang+" Fluidity 2 matches the applied amount in the tooltip and on the card");
        Check(new CardModel[]{xBurden,fixedBurden}.All(card =>
                card.Enchantment!.HoverTip.Description==burdenText+suffix &&
                card.Enchantment.DynamicExtraCardText!.GetFormattedText()==burdenText) &&
            ModelDb.Enchantment<BurdenRune>().DynamicDescription.GetFormattedText()==burdenText,
            lang+" Burden keeps the same original wording on fixed and X-cost attacks");
        Check(temp.Enchantment!.HoverTip.Description == temp.Enchantment.DynamicDescription.GetFormattedText()+suffix &&
            native.Enchantment!.HoverTip.Description == "Sample [blue]3[/blue]"+suffix,
            lang+" duration appends once after the original formatted Scar and native effects");
        Check(permanent.Enchantment!.HoverTip.Description==permanent.Enchantment.DynamicDescription.GetFormattedText() &&
            original.Enchantment!.HoverTip.Description==original.Enchantment.DynamicDescription.GetFormattedText(),
            lang+" permanent enchantments do not show combat expiry");
        Check(workshopPreviews.Append(etchedOriginal).All(c=>!c.Enchantment!.HoverTip.Description!.EndsWith(suffix) && !HasHalo(c)),
            lang+" Etch previews and the deck card never say the enchantment expires");
        Check(preview.IsEnchantmentPreview && preview.Enchantment!.HoverTip.Description!.EndsWith(suffix) &&
            !HasHalo(preview) && fresh.Enchantment!=null, lang+" combat choice previews show expiry without a halo");
    }
    await Play(temp,dummy);
    Check(!HasHalo(temp) && temp.Enchantment!.HoverTip.Description!.EndsWith("Disappears at the end of combat."),
        "Spent combat enchantments retain the expiry note after losing the halo");
    EmptyHand();
    drawPile.RemoveInternal(permanent,silent:true);
    hand.AddInternal(permanent,silent:true);
    await Play(combat.CreateCard<ManaSiphon>(player));
    Imprint<Steady>(permanent);
    Check(permanent.Enchantment!.HoverTip.Description!.EndsWith("Disappears at the end of combat.") &&
          !original.Enchantment!.HoverTip.Description!.Contains("Disappears"),
          "Re-engraving the same rune after Siphon expires only on the combat copy");
    duration.UnpatchAll(duration.Id);
    EmptyHand();
}
await CheckTemporaryTips();

// Record requests at the UI boundary. The model factory still clones the
// enchantment, sets its amount, recalculates it and collects nested tips.
harmony.Patch(AccessTools.Method(typeof(HoverTipFactory), "Static"),
    prefix: new HarmonyMethod(typeof(Offline), nameof(Offline.StaticTip)));
harmony.Patch(AccessTools.Method(typeof(HoverTipFactory), "FromKeyword"),
    prefix: new HarmonyMethod(typeof(Offline), nameof(Offline.KeywordTip)));
harmony.Patch(AccessTools.PropertyGetter(typeof(EnchantmentModel), "HoverTip"),
    prefix: new HarmonyMethod(typeof(Offline), nameof(Offline.EnchantmentTip)));
harmony.Patch(AccessTools.Method(typeof(PowerModel), "GetDumbHoverTip", [typeof(int?)]),
    prefix: new HarmonyMethod(typeof(Offline), nameof(Offline.PowerTip)));
IHoverTip[] ExtraTips(AbstractModel model)
{
    Offline.Tips.Clear();
    var property = AccessTools.PropertyGetter(model.GetType(), "ExtraHoverTips");
    return ((IEnumerable<IHoverTip>)property.Invoke(model, null)!).ToArray();
}
foreach (var model in new AbstractModel[] { ModelDb.Card<Apprentice>(), ModelDb.Power<ApprenticePower>(), ModelDb.Card<Mastery>(), ModelDb.Power<MasteryPower>() })
{
    var tips = ExtraTips(model);
    Check(tips.OfType<CardHoverTip>().Any(t => t.Card is NeedleStrike) &&
        tips.OfType<CardHoverTip>().Any(t => t.Card is Defend) && Offline.Tips.Contains("Block"),
        model.Id.Entry + " previews Strike, Defend and Block");
}
foreach (var verse in new[]{ModelDb.Card<FinalVerse>(),Plus<FinalVerse>()})
{
    var tips = ExtraTips(verse);
    Check(tips.OfType<CardHoverTip>().Any(t=>t.Card is UltimateStrike && t.Card.IsUpgraded==verse.IsUpgraded) &&
        Offline.Tips.Contains("StrengthPower"),"Final Verse previews Strength and the corresponding Ultimate Strike");
}
ExtraTips(ModelDb.Relic<CelestialNib>());
Check(Offline.Tips.Contains("Energy"), "Celestial Nib previews Energy");
ExtraTips(ModelDb.Power<ResonantInkPower>());
Check(Offline.Tips.Contains("Energy"), "Runic Resonance power previews Energy");
ExtraTips(ModelDb.Power<UnfinishedWillPower>());
Check(Offline.Tips.Contains("Retain"), "Unfinished Will power previews Retain");
ExtraTips(ModelDb.Card<UnfinishedWill>());
Check(Offline.Tips.Contains("Retain"), "Unfinished Will previews Retain");
ExtraTips(ModelDb.Card<ResonantInk>());
Check(Offline.Tips.Contains("Energy"), "Runic Resonance previews Energy");
ExtraTips(ModelDb.Card<Bookmark>());
Check(Offline.Tips.Contains("Retain"),"Bookmark previews Retain");
ExtraTips(ModelDb.Card<SeedWard>());
Check(Offline.Tips.Contains("Sown:1"),"Seed Ward previews Sown 1");
foreach (var line in new[]{ModelDb.Card<MemoryScript>(),Plus<MemoryScript>()})
{
    ExtraTips(line);
    Check(Offline.Tips.IsSupersetOf(["Steady:1","Retain"]), "Indelible Line previews native Steady and Retain");
}
ExtraTips(ModelDb.Card<EdgeScript>());
Check(Offline.Tips.Contains("EdgeRune:1"),"Inscribed Strike previews Swordname");
ExtraTips(ModelDb.Card<PrimeScript>());
Check(Offline.Tips.Contains("Spiral:1"),"Primordial Point previews native Spiral");
ExtraTips(ModelDb.Card<PrismaticInk>());
Check(Offline.Tips.IsSupersetOf(["Sharp:1","Nimble:1","Swift:1"]),"Prismatic Ink has all three keyword previews");
ExtraTips(ModelDb.Card<Veil>());
Check(!Offline.Tips.Contains("WeakPower"),"Metabolism no longer previews Weak");
ExtraTips(ModelDb.Card<DuskScript>());
Check(Offline.Tips.Contains("CollapsePower"), "Fading Light previews Collapse");
ExtraTips(Plus<RiftScript>());
Check(Offline.Tips.IsSupersetOf(["Inky:1","PollutionRune:1","WeakPower","VulnerablePower"]), "Ink Blot+ previews both enchantments and their debuffs");
ExtraTips(ModelDb.Card<VeiledStudy>());
Check(Offline.Tips.IsSupersetOf(["ForbiddenCursePower","WeakPower"]), "Forbidden study previews the delayed curse and Weak");
ExtraTips(ModelDb.Card<InkSpear>());
Check(Offline.Tips.Contains("WeakPower"), "Inky Lance previews Weak");
ExtraTips(ModelDb.Card<LiquidForm>());
Check(Offline.Tips.Contains("SlipperyPower"),"Reversion previews Slippery");
ExtraTips(ModelDb.Card<PaperCrane>());
Check(Offline.Tips.Contains("Adroit:3"), "Paper Crane previews Adroit for 3 Block");
ExtraTips(plusCut);
Check(Offline.Tips.Contains("Sharp:4") && Offline.Tips.Contains("Nimble:4"), "upgraded Linework previews both actual amounts");
ExtraTips(ModelDb.Card<DexterScript>());
Check(Offline.Tips.Contains("GraceRune:1") && Offline.Tips.Contains("DexterityPower"), "Grace Rune previews Dexterity");
ExtraTips(ModelDb.Card<GhostBlade>());
Check(Offline.Tips.Contains("Exhaust") && !Offline.Tips.Contains("Ethereal") && Offline.Tips.Contains("Sharp:8"),
    "Improvised Inscription previews Exhaust and Sharp 8");
ExtraTips(Plus<GhostBlade>());
Check(Offline.Tips.Contains("Exhaust") && Offline.Tips.Contains("Sharp:10"), "Improvised Inscription+ previews Sharp 10");
ExtraTips(Plus<FeatherShield>());
Check(Offline.Tips.IsSupersetOf(["Nimble:5","Ethereal"]), "Light Wings+ previews Nimble 5 and Ethereal");
ExtraTips(ModelDb.Card<SharedBlight>());
Check(Offline.Tips.IsSupersetOf(["WeakPower","VulnerablePower"]), "Shared Blight previews both debuffs");
foreach (var order in new[] { ModelDb.Card<BurningCharm>(), Plus<BurningCharm>() })
{
    ExtraTips(order);
    Check(!Offline.Tips.Contains("Exhaust") && Offline.Tips.Contains(order.IsUpgraded ? "Swift:3" : "Swift:2") &&
        order.Keywords.Contains(CardKeyword.Exhaust), "Burn Order previews Swift and uses native Exhaust without a duplicate tip");
}
ExtraTips(ModelDb.Card<SparkScript>());
Check(Offline.Tips.IsSupersetOf(["WeakPower","VulnerablePower","SparkRune:1","Fatal","Energy"]),
    "Old Gremlinish previews both debuffs, Muster, Fatal and Energy");
ExtraTips(ModelDb.Card<HeartScript>());
Check(Offline.Tips.Contains("Fatal"), "Heart Rune previews Fatal");
ExtraTips(Plus<VantomBlood>());
Check(Offline.Tips.IsSupersetOf(["SlipperyPower","StrengthPower"]),"Vantom Blood previews Slippery and Strength");
ExtraTips(ModelDb.Card<Unfazed>());
Check(Offline.Tips.Contains("VulnerablePower"), "Unfazed previews native Vulnerable");
ExtraTips(ModelDb.Card<ThornCrown>());
Check(Offline.Tips.Contains("ConstrictPower"), "Crown previews native Constrict");
ExtraTips(ModelDb.Card<Backstroke>());
Check(Offline.Tips.IsSupersetOf(["ReverseRune:1","WeakPower"]),"Backstroke previews Reversal and Weak");
ExtraTips(ModelDb.Card<GildedGuard>());
Check(Offline.Tips.IsSupersetOf(["KintsugiRune:1","FrailPower","Block"]),"Gilded Guard previews Kintsugi, Frail and Block");
ModelDb.Inject(typeof(DustyTome));
var tomePatch=patchAssembly.GetType("BaseLib.Patches.Content.DustyTomePatch")!;
// Only the logger needs the live Godot platform. Preserve the complete
// character lookup, registration, reward roll and native AncientCard setter.
harmony.Patch(AccessTools.PropertyGetter(tomePatch,"CustomTome"),
    transpiler:new HarmonyMethod(typeof(Offline),nameof(Offline.SilenceTomeLog)));
harmony.CreateClassProcessor(tomePatch).Patch();
var tome=(DustyTome)ModelDb.Relic<DustyTome>().ToMutable();
try
{
    cache.SetValue(null,cards);
    tome.SetupForPlayer(player);
}
finally { cache.SetValue(null,oldCache); }
Check(tome.AncientCard==ModelDb.Card<VantomBlood>().Id && ModelDb.Card<VantomBlood>().TomeCharacter==scar,
    "Darv's Dusty Tome selects Vantom Blood through BaseLib, independently of Archaic Tooth");

// Exercise the real Proceed callback, including its async dialogue reads.
AccessTools.Method(typeof(Entry).Assembly.GetType("Scar.ArchitectEnding"),"Install").Invoke(null,null);
ModelDb.Inject(typeof(TheArchitect));
translations["characters"]=new LocTable("characters",JsonSerializer.Deserialize<Dictionary<string,string>>(File.ReadAllText("Scar/localization/jpn/characters.json"))!,null);
translations["ancients"]=new LocTable("ancients",new Dictionary<string,string>{{"PROCEED.title","進む"},{"PROCEED.description"," "}},null);
harmony.Patch(AccessTools.Method(typeof(RunManager),nameof(RunManager.WinRun)),
    prefix:new HarmonyMethod(typeof(Offline),nameof(Offline.Win)));
MegaCrit.Sts2.Core.Context.LocalContext.NetId=player.NetId;
var dialogueField=AccessTools.Field(typeof(TheArchitect),"_dialogue");
foreach (bool existing in new[]{false,true})
{
    var ending=(TheArchitect)ModelDb.Event<TheArchitect>().ToMutable();
    AccessTools.PropertySetter(typeof(EventModel),"Owner").Invoke(ending,[player]);
    AncientDialogue? prior=existing ? new AncientDialogue("") {EndAttackers=ArchitectAttackers.None} : null;
    dialogueField.SetValue(ending,prior);
    var proceed=(MegaCrit.Sts2.Core.Events.EventOption)AccessTools.Method(typeof(TheArchitect),"CreateProceedOption").Invoke(ending,null)!;
    int before=Offline.Wins;
    await proceed.Chosen();
    Check(Offline.Wins==before+1 && ending.IsFinished && dialogueField.GetValue(ending) is AncientDialogue actual &&
        (!existing || ReferenceEquals(actual,prior)), $"Architect Proceed reaches WinRun exactly once and finishes (existing dialogue={existing})");
}
MegaCrit.Sts2.Core.Context.LocalContext.NetId=null;

static class Offline
{
    public static int Wins;
    public static bool Win(ref Task __result) { Wins++; __result=Task.CompletedTask; return false; }
    public static IEnumerable<CodeInstruction> SilenceTomeLog(IEnumerable<CodeInstruction> body)
    {
        foreach (var op in body)
        {
            if (op.operand is System.Reflection.MethodInfo m && m.DeclaringType?.Name=="BaseLibMain" && m.Name=="get_Logger")
            {
                op.opcode=System.Reflection.Emit.OpCodes.Ldnull;
                op.operand=null;
            }
            else if (op.operand is System.Reflection.MethodInfo log && log.DeclaringType?.Name=="Logger" && log.Name=="Info")
            {
                op.opcode=System.Reflection.Emit.OpCodes.Call;
                op.operand=AccessTools.Method(typeof(Offline),nameof(TomeInfo));
            }
            yield return op;
        }
    }
    public static void TomeInfo(object? logger,string text,int level) => Console.WriteLine(text);
    public static readonly HashSet<string> Tips = [];
    public static bool StaticTip(StaticHoverTip tip, ref IHoverTip __result)
    {
        Tips.Add(tip.ToString());
        __result = default(HoverTip);
        return false;
    }
    public static bool KeywordTip(CardKeyword keyword, ref IHoverTip __result)
    {
        Tips.Add(keyword.ToString());
        __result = default(HoverTip);
        return false;
    }
    public static bool SkipIcon() => false;
    public static bool InkPrefix(ref string __result) { __result="scar"; return false; }
    public static bool EnchantmentTip(EnchantmentModel __instance, ref HoverTip __result)
    {
        Tips.Add($"{__instance.GetType().Name}:{__instance.Amount}");
        __result = default;
        return false;
    }
    public static bool PowerTip(PowerModel __instance, ref HoverTip __result)
    {
        Tips.Add(__instance.GetType().Name);
        __result = default;
        return false;
    }
    // Skip only the native-engine informational log after the cache has been built.
    public static void PrintInfo(string text,int level) => Console.WriteLine(text);
    public static IEnumerable<CodeInstruction> SilenceInfo(IEnumerable<CodeInstruction> body)
    {
        foreach (var op in body)
        {
            if (op.operand is System.Reflection.MethodInfo m && m.DeclaringType?.Name=="Log" && m.Name=="Info")
                op.operand=AccessTools.Method(typeof(Offline),nameof(PrintInfo));
            yield return op;
        }
    }
    // The game's debug audio singleton requires native Godot even in TestMode.
    public static IEnumerable<CodeInstruction> SilenceDraw(IEnumerable<CodeInstruction> body)
    {
        foreach (var op in body)
        {
            if (op.operand is System.Reflection.MethodInfo method && method.Name == "get_Instance" &&
                method.DeclaringType?.Name == "NDebugAudioManager")
            {
                op.opcode = System.Reflection.Emit.OpCodes.Ldnull;
                op.operand = null;
            }
            yield return op;
        }
    }
    public static bool CancelDeck;
    public static bool Deck(Player player, Func<CardModel, bool> filter, ref Task<IEnumerable<CardModel>> __result)
    {
        __result = Task.FromResult(player.Deck.Cards.Where(filter).Take(CancelDeck ? 0 : 1));
        CancelDeck=false;
        return false;
    }
    public static List<CardModel> AutoPlayed = [];
    public static Func<CardModel,Task> PlayCard = null!;
    public static bool AutoPlay(CardModel card, ref Task __result)
    {
        AutoPlayed.Add(card);
        __result=PlayCard(card);
        return false;
    }
    public static CardModel[] LastPreviews = [];
    public static int? NextPreviewIndex;
    public static bool PreviewCanSkip;
    public static Action<IReadOnlyList<CardModel>>? BeforePreview;
    public static bool Preview(IReadOnlyList<CardModel> cards, bool canSkip, ref Task<CardModel> __result)
    {
        BeforePreview?.Invoke(cards);
        LastPreviews = cards.ToArray();
        PreviewCanSkip=canSkip;
        __result = Task.FromResult(cards[NextPreviewIndex ?? (cards.Count-1)]);
        NextPreviewIndex=null;
        return false;
    }
    public static bool CombatPile(CardPile pile, CardSelectorPrefs prefs, ref Task<IEnumerable<CardModel>> __result) =>
        Grid(pile.Cards, ref __result, prefs);
    public static CardModel? PreferredDiscard;
    public static bool Grid(IReadOnlyList<CardModel> cardsIn, ref Task<IEnumerable<CardModel>> __result, CardSelectorPrefs prefs)
    {
        Choices++;
        var pick=PreferredDiscard;
        PreferredDiscard=null;
        __result=Task.FromResult(cardsIn.OrderByDescending(c=>c==pick).Take(prefs.MaxSelect));
        return false;
    }
    private static readonly RunRngSet StableRng=new("SCAR-NEEDLE-STORM");
    public static bool UseStableRng(ref RunRngSet __result) { __result=StableRng; return false; }
    public static int Choices;
    public static bool CombatActive=true;
    public static bool InCombat(ref bool __result) { __result = CombatActive; return false; }
    public static AbstractModel? LastHandSource;
    public static bool LastManual;
    public static bool Choose(Player player, CardSelectorPrefs prefs, Func<CardModel, bool> filter,
        AbstractModel? source, ref Task<IEnumerable<CardModel>> __result)
    {
        Choices++;
        LastHandSource=source;
        LastManual=prefs.RequireManualConfirmation;
        __result = Task.FromResult(player.PlayerCombatState!.Hand.Cards.Where(filter).Take(prefs.MaxSelect));
        return false;
    }
}
