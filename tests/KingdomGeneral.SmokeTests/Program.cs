using System.Collections;
using System.Reflection;
using System.Runtime.Loader;
using System.Runtime.CompilerServices;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Text.Json;

try
{
if (args.Length is not (3 or 4))
    throw new ArgumentException("Arguments: prototype DLL, game's assembly directory, BaseLib directory, optional compatibility dependency directory.");

var directories = args.Select(Path.GetFullPath).ToArray();
AssemblyLoadContext.Default.Resolving += (_, name) =>
{
    foreach (var directory in directories.Skip(1))
    {
        var path = Path.Combine(directory, name.Name + ".dll");
        if (File.Exists(path)) return AssemblyLoadContext.Default.LoadFromAssemblyPath(path);
    }
    return null;
};

var mod = AssemblyLoadContext.Default.LoadFromAssemblyPath(directories[0]);
var game = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.Combine(directories[1], "sts2.dll"));
var baseLib = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.Combine(directories[2], "BaseLib.dll"));
game.GetType("MegaCrit.Sts2.Core.TestSupport.TestMode", true)!.GetProperty("IsOn")!.SetValue(null, true);
var character = mod.GetType("KingdomGeneral.Characters.General", throwOnError: true)!;
var placeholder = baseLib.GetType("BaseLib.Abstracts.PlaceholderCharacterModel", throwOnError: true)!;
Require(!character.IsAbstract && placeholder.IsAssignableFrom(character), "The character must be discoverable as a concrete BaseLib model.");
var entry = mod.GetType("KingdomGeneral.Entry", throwOnError: true)!;
Require(entry.CustomAttributes.Any(attribute => attribute.AttributeType.FullName == "MegaCrit.Sts2.Core.Modding.ModInitializerAttribute"), "The mod must expose a game initializer.");

// Exercise actual game constructors and lookup methods in a separate process.
// No native rendering, game launch, save files, or user settings are involved.
var database = game.GetType("MegaCrit.Sts2.Core.Models.ModelDb", throwOnError: true)!;
var names = new[]
{
    "Characters.Ironclad", "Cards.StrikeIronclad", "Cards.DefendIronclad", "Cards.Bash", "Cards.Decay", "Cards.Burn", "Cards.DodgeAndRoll", "Powers.BlockNextTurnPower",
    "Cards.Break", "Cards.Neutralize", "Cards.Suppress", "Cards.Unleash", "Cards.Protector", "Cards.FallingStar", "Cards.MeteorShower", "Cards.Dualcast", "Cards.Quadcast", "Cards.Doubt",
    "Relics.BurningBlood", "Relics.StrikeDummy", "Relics.TouchOfOrobas", "Powers.FastenPower",
    "Characters.Fool", "Characters.Silent", "Characters.Defect", "Characters.Necrobinder", "Characters.Regent",
    "Events.Neow", "Events.Darv", "Events.Tezcatara", "Events.Orobas", "Events.Pael", "Events.Nonupeipe", "Events.Tanx", "Events.Vakuu", "Events.TheArchitect",
    "CardPools.IroncladCardPool", "CardPools.ColorlessCardPool", "RelicPools.IroncladRelicPool", "PotionPools.IroncladPotionPool",
    "Powers.VulnerablePower", "Powers.StrengthPower", "Powers.WeakPower", "Powers.ArtifactPower", "Powers.DexterityPower", "Powers.PoisonPower", "Powers.VigorPower", "Powers.AccelerantPower", "Powers.MinionPower", "Powers.ThornsPower", "Powers.PersonalHivePower", "Powers.BackAttackLeftPower", "Powers.BackAttackRightPower", "Powers.SurroundedPower", "Powers.FrailPower", "Powers.ShadowmeldPower", "Powers.UnmovablePower", "Monsters.TwigSlimeS", "Monsters.Osty", "Powers.DieForYouPower", "Enchantments.Instinct", "Enchantments.Nimble",
    "Acts.Overgrowth", "Acts.Hive", "Acts.Glory", "MultiplayerScalingModel"
};
var abstractModel = game.GetType("MegaCrit.Sts2.Core.Models.AbstractModel", throwOnError: true)!;
var customModels = mod.GetTypes().Where(type => !type.IsAbstract && abstractModel.IsAssignableFrom(type)).ToArray();
var nativeRelicModels = game.GetTypes().Where(type => !type.IsAbstract && abstractModel.IsAssignableFrom(type)
    && type.Namespace is "MegaCrit.Sts2.Core.Models.Relics" or "MegaCrit.Sts2.Core.Models.RelicPools");
var nativePotionModels = game.GetTypes().Where(type => !type.IsAbstract && abstractModel.IsAssignableFrom(type)
    && (type.Namespace?.StartsWith("MegaCrit.Sts2.Core.Models.Potions", StringComparison.Ordinal) == true
        || type.Namespace == "MegaCrit.Sts2.Core.Models.PotionPools"));
var nativeCardModels = game.GetTypes().Where(type => !type.IsAbstract && abstractModel.IsAssignableFrom(type)
    && type.Namespace is "MegaCrit.Sts2.Core.Models.Cards" or "MegaCrit.Sts2.Core.Models.CardPools");
var nativeDreadModels = game.GetTypes().Where(type => !type.IsAbstract && abstractModel.IsAssignableFrom(type)
    && (type.Namespace is "MegaCrit.Sts2.Core.Models.Dread" or "MegaCrit.Sts2.Core.Models.Dread.Dominions"
        || type.Namespace == "MegaCrit.Sts2.Core.Models.Powers" && new[] { "AeonglassDominionPower", "InsatiableDominionPower",
            "LagavulinMatriarchDominionPower", "YouAreMinePower", "RitualPower", "PlatingPower", "SlipperyPower", "ExplosivePower", "SlothPower" }.Contains(type.Name)));
var models = names.Select(name => game.GetType("MegaCrit.Sts2.Core.Models." + name, throwOnError: true)!)
    .Concat(nativeRelicModels).Concat(nativePotionModels).Concat(nativeCardModels).Concat(nativeDreadModels).Concat(customModels).Distinct().ToArray();
// Match BaseLib's runtime namespace. The old fixture skipped this patch and
// therefore could not detect hardcoded, unprefixed localization keys.
var prefixPatch = baseLib.GetType("BaseLib.Patches.Content.PrefixIdPatch", true)!;
var prefixCache = prefixPatch.GetField("IdCache", BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null)!;
var customInterface = baseLib.GetType("BaseLib.Abstracts.ICustomModel", true)!;
foreach (var type in customModels.Where(customInterface.IsAssignableFrom))
{
    var slug = (string)database.GetMethod("GetEntry", BindingFlags.Public | BindingFlags.Static)!.Invoke(null, new object[] { type })!;
    prefixCache.GetType().GetProperty("Item")!.SetValue(prefixCache, "KINGDOMGENERAL-" + slug, new object[] { type });
}
typeof(SpellCombatChecks).GetMethod(nameof(SpellCombatChecks.EnableRuntimeIds))!.Invoke(null, new object[] { prefixPatch });
// A startup consumer can cache the global potion catalog before General's constructor
// registers its character. Exercise that order through the real ModelDb lifecycle.
var potionCatalogCases = GeneralPotionCatalogChecks.Initialize(models, character, baseLib);
var characterGetter = database.GetMethod("Character", BindingFlags.Public | BindingFlags.Static)!;
var model = characterGetter.MakeGenericMethod(character).Invoke(null, null)!;
Require((bool)Get("IsPlayable"), "The prototype is playable.");
Require((int)Get("StartingHp") == 75 && (int)Get("StartingGold") == 99, "Prototype starting values.");
var deck = ((IEnumerable)Get("StartingDeck")).Cast<object>().ToArray();
Require(deck.Length == 10, "A complete temporary starting deck is available.");
Require(deck.Count(card => card.GetType().Name == "GeneralStrike") == 4 && deck.Count(card => card.GetType().Name == "GeneralDefend") == 4 && deck.Count(card => card.GetType().Name == "GeneralEstablishLine") == 1 && deck.Count(card => card.GetType().Name == "GeneralGerald") == 1, "General starting deck contents.");
Require(((IEnumerable)Get("StartingRelics")).Cast<object>().Single().GetType().Name == "GeneralElynieTear", "General starts with the Tear of Elynie.");
foreach (var property in new[] { "CardPool", "RelicPool", "PotionPool" }) Require(Get(property) is not null, "Pool lookup: " + property);
var loc = ((IEnumerable)Get("Localization")).Cast<object>().ToArray();
Require(loc.Length == 15, "Embedded localization loads from the actual assembly, including the Dread shortTitle.");
var customCharacters = (IEnumerable)baseLib.GetType("BaseLib.Patches.Content.CustomContentDictionary", throwOnError: true)!.GetField("CustomCharacters")!.GetValue(null)!;
Require(customCharacters.Cast<object>().Contains(model), "The actual BaseLib constructor registers the character.");
var pool = Get("CardPool");
var cards = ((IEnumerable)Read(pool, "AllCards")).Cast<object>().ToArray();
Require(cards.Length == 98 && cards.Select(card => Read(card, "DesignId")).Distinct().Count() == 98, "98 unique cards in the actual pool.");
Require(cards.All(card => (bool)Read(card, "ShouldShowInCardLibrary")), "Every General card is eligible for the compendium.");
Require((bool)Read(pool, "SeenByDefault"), "BaseLib reveals the catalog when opening the compendium.");
Require(cards.Count(card => Read(card, "MultiplayerConstraint").ToString() == "MultiplayerOnly") == 5, "Five cards remain multiplayer-only.");
Require(cards.Count(card => (bool)Read(card, "IsEffectImplemented")) == 98, "All 98 cards, including five multiplayer cards, implement designed effects.");

using var catalogStream = mod.GetManifestResourceStream("KingdomGeneral.Localization.zhs.cards.json")!;
using var catalogDocument = JsonDocument.Parse(catalogStream);
var catalog = catalogDocument.RootElement.EnumerateArray().ToDictionary(item => item.GetProperty("id").GetString()!, item => item.Clone());
Require(cards.Count(card => Read(card, "Rarity").ToString() == "Basic") == 4 && cards.Count(card => Read(card, "Rarity").ToString() == "Ancient") == 2, "Basic and Ancient rarity counts.");
var solo = cards.Where(card => catalog[(string)Read(card, "DesignId")].GetProperty("pool").GetString() == "Solo").ToArray();
Require(solo.Length == 87, "87 solo reward designs.");
foreach (var expected in new[] { ("Common", "Attack", 13), ("Common", "Skill", 7), ("Uncommon", "Attack", 11), ("Uncommon", "Skill", 16), ("Uncommon", "Power", 12), ("Rare", "Attack", 8), ("Rare", "Skill", 9), ("Rare", "Power", 11) })
    Require(solo.Count(card => Read(card, "Rarity").ToString() == expected.Item1 && Read(card, "Type").ToString() == expected.Item2) == expected.Item3, "Rarity/type cross count: " + expected);

// Test-only localization fixture: populate memory without initializing Godot or reading/writing saves.
// Exercise the real game formatters and card description method, including automatic keyword text.
var translations = new Dictionary<string, string>();
foreach (var card in cards)
{
    var id = (string)Read(Read(card, "Id"), "Entry");
    foreach (var value in ((IEnumerable)Read(card, "Localization")).Cast<object>())
    {
        var tuple = (ITuple)value;
        translations.Add(id + "." + tuple[0], (string)tuple[1]!);
    }
}
InitializeTestLocalization(translations);
SpellCombatChecks.Setup();
var generalUICases = GeneralUIChecks.Setup(baseLib);
MechanismPowerIconChecks.Setup();
if (Environment.GetEnvironmentVariable("KG_INSPECT_PORTRAIT_ONLY") == "1")
{
    Console.WriteLine("Inspect portrait checks: " + InspectPortraitChecks.Run());
    return;
}
if (Environment.GetEnvironmentVariable("KG_BETA114_ONLY") == "1")
{
    Console.WriteLine("Beta 0.114 checks: " + await (Task<int>)Assembly.GetExecutingAssembly()
        .GetType("Beta114Checks", true)!.GetMethod("Run")!.Invoke(null, null)!);
    return;
}
if (Environment.GetEnvironmentVariable("KG_DREAD_EVENTS_ONLY") == "1")
{
    Console.WriteLine("Existing event checks: " + await (Task<int>)Assembly.GetExecutingAssembly()
        .GetType("GeneralEventChecks", true)!.GetMethod("Run")!.Invoke(null, null)!);
    Console.WriteLine("Dread event checks: " + await (Task<int>)Assembly.GetExecutingAssembly()
        .GetType("DreadEventChecks", true)!.GetMethod("Run")!.Invoke(null, null)!);
    return;
}
if (Environment.GetEnvironmentVariable("KG_SCOPE_ONLY") == "1")
{
    Console.WriteLine("Power scope checks: " + await (Task<int>)Assembly.GetExecutingAssembly()
        .GetType("PowerScopeChecks", true)!.GetMethod("Run")!.Invoke(null, null)!);
    return;
}
if (Environment.GetEnvironmentVariable("KG_POWER_ONLY") == "1")
{
    Console.WriteLine("Power description checks: " + await (Task<int>)Assembly.GetExecutingAssembly()
        .GetType("PowerDescriptionChecks", true)!.GetMethod("Run")!.Invoke(null, null)!);
    return;
}
if (Environment.GetEnvironmentVariable("KG_ANCIENT_ONLY") == "1")
{
    Console.WriteLine("Ancient checks: " + await (Task<int>)Assembly.GetExecutingAssembly()
        .GetType("AncientCardChecks", true)!.GetMethod("Run")!.Invoke(null, null)!);
    return;
}
if (Environment.GetEnvironmentVariable("KG_PRESENTATION_ONLY") == "1")
{
    Console.WriteLine("Presentation checks: " + await (Task<int>)Assembly.GetExecutingAssembly()
        .GetType("CardPresentationChecks", true)!.GetMethod("Run")!.Invoke(null, null)!);
    return;
}
if (Environment.GetEnvironmentVariable("KG_STANCE_ONLY") == "1")
{
    Console.WriteLine("Defensive stance checks: " + await (Task<int>)Assembly.GetExecutingAssembly()
        .GetType("DefensiveStanceChecks", true)!.GetMethod("Run")!.Invoke(null, null)!);
    return;
}
if (Environment.GetEnvironmentVariable("KG_MODE_SELECTION_ONLY") == "1")
{
    Console.WriteLine("Mode selection checks: " + Assembly.GetExecutingAssembly().GetType("ModeSelectionChecks", true)!
        .GetMethod("Run")!.Invoke(null, null));
    return;
}
if (Environment.GetEnvironmentVariable("KG_HOVER_ONLY") == "1")
{
    GeneralHoverTipChecks.SetupCaches();
    Console.WriteLine("Hover checks: " + await GeneralHoverTipChecks.Run());
    return;
}
var towerIconCases = await (Task<int>)Assembly.GetExecutingAssembly().GetType("TowerIconChecks", true)!
    .GetMethod("Run", BindingFlags.Public | BindingFlags.Static)!.Invoke(null, null)!;
var pileType = game.GetType("MegaCrit.Sts2.Core.Entities.Cards.PileType", throwOnError: true)!;
var noPile = Enum.Parse(pileType, "None");
var cardModel = game.GetType("MegaCrit.Sts2.Core.Models.CardModel", throwOnError: true)!;
var descriptionMethod = cardModel.GetMethod("GetDescriptionForPile", new[] { pileType, game.GetType("MegaCrit.Sts2.Core.Entities.Creatures.Creature", true)! })!;
var costModifiers = game.GetType("MegaCrit.Sts2.Core.Entities.Cards.CostModifiers", true)!;
int renderedDescriptions = 0;
var renderedCardAudit = new List<object>();
foreach (var card in cards)
{
    var definition = catalog[(string)Read(card, "DesignId")];
    Require((string)Read(card, "Title") == definition.GetProperty("name").GetString(), "Localized title: " + Read(card, "DesignId"));
    var mutable = cardModel.GetMethod("ToMutable")!.Invoke(card, null)!;
    CheckDescription(mutable, definition, false);
    cardModel.GetMethod("UpgradeInternal")!.Invoke(mutable, new object[] { false });
    cardModel.GetMethod("FinalizeUpgradeInternal")!.Invoke(mutable, null);
    CheckDescription(mutable, definition, true);
    // Cloning/upgrading must not mutate canonical prototypes or sibling card copies.
    Require(!(bool)Read(card, "IsUpgraded"), "Canonical model remains unupgraded.");
    var cost = Read(mutable, "EnergyCost");
    var amount = (int)cost.GetType().GetMethod("GetWithModifiers")!.Invoke(cost, new[] { Enum.Parse(costModifiers, "None") })!;
    Require(amount == definition.GetProperty("upgradedCost").GetInt32(), "Upgraded cost: " + Read(card, "DesignId"));
}
Directory.CreateDirectory(".work");
File.WriteAllText(".work/card-runtime-0150.json", JsonSerializer.Serialize(renderedCardAudit, new JsonSerializerOptions { WriteIndented = true }));
CheckUpgradeHighlight();
CheckVanillaTagBonuses();
var bleedCombatCases = await BleedCombatChecks.Run();
var spellCombatCases = await SpellCombatChecks.Run();
var crabFacingCases = await CrabFacingChecks.Run();
var towerPresentationCases = await TowerPresentationChecks.Run();
var soldierAnimationCases = await SoldierAnimationChecks.Run();
var eventMonsterAnimationCases = EventMonsterAnimationChecks.Run();
var combatEffectCases = await CombatEffectChecks.Run();
var overseerPresentationCases = OverseerPresentationChecks.Run();
var towerAudioCases = await (Task<int>)Assembly.GetExecutingAssembly().GetType("TowerAudioChecks", true)!
    .GetMethod("Run", BindingFlags.Public | BindingFlags.Static)!.Invoke(null, null)!;
var towerCombatCases = await TowerCombatChecks.Run();
var soldierRetaliationCases = await (Task<int>)Assembly.GetExecutingAssembly().GetType("SoldierRetaliationChecks", true)!
    .GetMethod("Run", BindingFlags.Public | BindingFlags.Static)!.Invoke(null, null)!;
var soldierHiveCases = await (Task<int>)Assembly.GetExecutingAssembly().GetType("SoldierHiveChecks", true)!
    .GetMethod("Run", BindingFlags.Public | BindingFlags.Static)!.Invoke(null, null)!;
// Install the audio request spy before hero resolution is JIT-compiled by other fixtures.
var heroAudioCases = await (Task<int>)Assembly.GetExecutingAssembly().GetType("HeroAudioChecks", true)!
    .GetMethod("Run", BindingFlags.Public | BindingFlags.Static)!.Invoke(null, null)!;
var balance0160Cases = await (Task<int>)Assembly.GetExecutingAssembly().GetType("Balance0160Checks", true)!
    .GetMethod("Run", BindingFlags.Public | BindingFlags.Static)!.Invoke(null, null)!;
var fix0163Cases = await (Task<int>)Assembly.GetExecutingAssembly().GetType("Fix0163Checks", true)!
    .GetMethod("Run", BindingFlags.Public | BindingFlags.Static)!.Invoke(null, null)!;
var fix0161Cases = await (Task<int>)Assembly.GetExecutingAssembly().GetType("Fix0161Checks", true)!
    .GetMethod("Run", BindingFlags.Public | BindingFlags.Static)!.Invoke(null, null)!;
var fix0162Cases = await (Task<int>)Assembly.GetExecutingAssembly().GetType("Fix0162Checks", true)!
    .GetMethod("Run", BindingFlags.Public | BindingFlags.Static)!.Invoke(null, null)!;
var heroCombatCases = await HeroCombatChecks.Run();
var balanceCombatCases = await BalanceCombatChecks.Run();
var heroPortraitCases = HeroPortraitChecks.Run();
var technologyPortraitCases = TechnologyPortraitChecks.Run();
var towerSkillPortraitCases = TowerSkillPortraitChecks.Run();
var towerSkillIconCases = await TowerSkillIconChecks.Run();
var heroSpellPortraitCases = HeroSpellPortraitChecks.Run();
var cardPowerIconCases = await CardPowerIconChecks.Run();
var towerPortraitCases = TowerPortraitChecks.Run();
var basicTowerPortraitCases = await BasicTowerPortraitChecks.Run();
var supplementalPortraitCases = SupplementalPortraitChecks.Run();
var basicTowerAudioCases = await BasicTowerAudioChecks.Run();
var spellAudioCases = await SpellAudioChecks.Run();
var towerSkillAudioCases = await TowerSkillAudioChecks.Run();
var heroSkillAudioCases = await HeroSkillAudioChecks.Run();
var portraitBackdropCases = (int)Assembly.GetExecutingAssembly().GetType("PortraitBackdropChecks", true)!
    .GetMethod("Run", BindingFlags.Public | BindingFlags.Static)!.Invoke(null, null)!;
var inspectPortraitCases = InspectPortraitChecks.Run();
var generalHoverTipCases = await GeneralHoverTipChecks.Run();
var towerFeedbackCases = await TowerFeedbackChecks.Run();
var fourthTierTowerCases = await FourthTierTowerCombatChecks.Run();
var soloCardCombatCases = await SoloCardCombatChecks.Run();
var powerDescriptionCases = await (Task<int>)Assembly.GetExecutingAssembly().GetType("PowerDescriptionChecks", true)!
    .GetMethod("Run")!.Invoke(null, null)!;
var powerScopeCases = await (Task<int>)Assembly.GetExecutingAssembly().GetType("PowerScopeChecks", true)!
    .GetMethod("Run")!.Invoke(null, null)!;
var cardPresentationCases = await (Task<int>)Assembly.GetExecutingAssembly().GetType("CardPresentationChecks", true)!
    .GetMethod("Run")!.Invoke(null, null)!;
Console.WriteLine("Defensive stance checks: " + await (Task<int>)Assembly.GetExecutingAssembly()
    .GetType("DefensiveStanceChecks", true)!.GetMethod("Run")!.Invoke(null, null)!);
var dialogueCases = GeneralDialogueChecks.Run();
var relicCases = await GeneralRelicChecks.Run();
var relicFeedbackCases = GeneralFeedbackChecks.Run();
var potionCases = await GeneralPotionChecks.Run();
var exclusivityCases = GeneralExclusivityChecks.Run();
var eventCases = await GeneralEventChecks.Run();
var beta114Cases = await (Task<int>)Assembly.GetExecutingAssembly().GetType("Beta114Checks", true)!
    .GetMethod("Run")!.Invoke(null, null)!;
var dreadEventCases = await (Task<int>)Assembly.GetExecutingAssembly().GetType("DreadEventChecks", true)!
    .GetMethod("Run")!.Invoke(null, null)!;
var turnStartDamageCases = await TurnStartDamageChecks.Run();
// Resolve this generic-helper fixture after the native dependency resolver is installed.
var ancientCardCases = await (Task<int>)Assembly.GetExecutingAssembly().GetType("AncientCardChecks", true)!
    .GetMethod("Run", BindingFlags.Public | BindingFlags.Static)!.Invoke(null, null)!;
var handAssetCases = HandAssetChecks.Run();
var architectChoiceCases = await ArchitectChoiceChecks.Run();
var multiplayerCardCases = await (Task<int>)Assembly.GetExecutingAssembly().GetType("MultiplayerCardChecks", true)!
    .GetMethod("Run", BindingFlags.Public | BindingFlags.Static)!.Invoke(null, null)!;
var selectionPosterCases = (int)Assembly.GetExecutingAssembly().GetType("SelectionPosterChecks", true)!
    .GetMethod("Run", BindingFlags.Public | BindingFlags.Static)!.Invoke(null, null)!;
var modeSelectionCases = (int)Assembly.GetExecutingAssembly().GetType("ModeSelectionChecks", true)!
    .GetMethod("Run", BindingFlags.Public | BindingFlags.Static)!.Invoke(null, null)!;
var characterAnimationCases = (int)Assembly.GetExecutingAssembly().GetType("CharacterAnimationChecks", true)!
    .GetMethod("Run", BindingFlags.Public | BindingFlags.Static)!.Invoke(null, null)!;
var cardUpdate0150Cases = await CardUpdate0150Checks.Run();
var traditionalChineseCases = TraditionalChineseChecks.Run(ReadPckTranslations);
var englishLocalizationCases = await EnglishLocalizationChecks.Run(ReadPckTranslations);
Console.WriteLine(JsonSerializer.Serialize(new { englishLocalizationCases, traditionalChineseCases, cardUpdate0150Cases, cardPresentationCases, powerDescriptionCases, powerScopeCases, generalHoverTipCases, architectChoiceCases, handAssetCases, balance0160Cases, fix0161Cases, fix0162Cases, fix0163Cases, eventArtCases = EventArtChecks.Run(), itemArtCases = ItemArtChecks.Run(), nonCombatAnimationCases = NonCombatAnimationChecks.Run(), mechanismPowerIconCases = MechanismPowerIconChecks.Run(), generalUICases, characterAnimationCases, modelConstruction = true, baselibRegistration = true, embeddedLocalization = true, startingDeck = deck.Length, cards = cards.Length, renderedDescriptions, upgradeHighlightCases = cards.Length, vanillaTagBonusCases = 8, bleedCombatCases, pools = 3, nativeRenderingTested = false,
    modeSelectionCases, selectionPosterCases, eventCases, dreadEventCases, beta114Cases, turnStartDamageCases, ancientCardCases, multiplayerCardCases, relicCases, relicFeedbackCases, potionCases, potionCatalogCases, exclusivityCases, dialogueCases, soloCardCombatCases, spellCombatCases, crabFacingCases, heroCombatCases, balanceCombatCases, heroPortraitCases, technologyPortraitCases, towerSkillPortraitCases, heroSpellPortraitCases, towerPortraitCases, basicTowerPortraitCases, supplementalPortraitCases, basicTowerAudioCases, spellAudioCases, towerSkillAudioCases, towerSkillIconCases, heroSkillAudioCases, cardPowerIconCases, towerIconCases, portraitBackdropCases, inspectPortraitCases, heroAudioCases, towerAudioCases, towerCombatCases, soldierRetaliationCases, soldierHiveCases, towerPresentationCases, soldierAnimationCases, eventMonsterAnimationCases, combatEffectCases, overseerPresentationCases, fourthTierTowerCases, towerFeedbackCases,
    testCardId = Read(Read(cards.Single(card => (string)Read(card, "DesignId") == "GENERAL_RAIN_OF_FIRE"), "Id"), "Entry"),
    bleedPowerId = Read(Read(database.GetMethod("Power", BindingFlags.Public | BindingFlags.Static)!
        .MakeGenericMethod(mod.GetType("KingdomGeneral.Powers.GeneralBleedPower", true)!).Invoke(null, null)!, "Id"), "Entry") }));
TowerIconChecks.Cleanup();

void CheckVanillaTagBonuses()
{
    // Minimal identity fixtures for the real vanilla modifier methods; no combat, saves or native UI.
    var playerType = game.GetType("MegaCrit.Sts2.Core.Entities.Players.Player", true)!;
    var creatureType = game.GetType("MegaCrit.Sts2.Core.Entities.Creatures.Creature", true)!;
    var player = RuntimeHelpers.GetUninitializedObject(playerType);
    var creature = RuntimeHelpers.GetUninitializedObject(creatureType);
    playerType.GetField("<Creature>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(player, creature);
    var dummyType = game.GetType("MegaCrit.Sts2.Core.Models.Relics.StrikeDummy", true)!;
    var canonicalDummy = database.GetMethod("Relic", BindingFlags.Public | BindingFlags.Static)!.MakeGenericMethod(dummyType).Invoke(null, null)!;
    var dummy = dummyType.GetMethod("ToMutable")!.Invoke(canonicalDummy, null)!;
    dummyType.GetProperty("Owner")!.SetValue(dummy, player);
    var powerType = game.GetType("MegaCrit.Sts2.Core.Models.Powers.FastenPower", true)!;
    var canonicalPower = database.GetMethod("Power", BindingFlags.Public | BindingFlags.Static)!.MakeGenericMethod(powerType).Invoke(null, null)!;
    var power = powerType.GetMethod("ToMutable")!.Invoke(canonicalPower, new object[] { 0 })!;
    game.GetType("MegaCrit.Sts2.Core.Models.PowerModel", true)!.GetField("_owner", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(power, creature);
    // Populate the fixture counter directly; SetAmount(2) requires a running combat lifecycle.
    game.GetType("MegaCrit.Sts2.Core.Models.PowerModel", true)!.GetField("_amount", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(power, 2);
    var move = Enum.Parse(game.GetType("MegaCrit.Sts2.Core.ValueProps.ValueProp", true)!, "Move");
    foreach (var upgraded in new[] { false, true })
    {
        foreach (var cardName in new[] { "GeneralStrike", "GeneralDefend" })
        {
            var canonical = cards.Single(card => card.GetType().Name == cardName);
            var card = cardModel.GetMethod("ToMutable")!.Invoke(canonical, null)!;
            if (upgraded) cardModel.GetMethod("UpgradeInternal")!.Invoke(card, new object[] { false });
            cardModel.GetProperty("Owner")!.SetValue(card, player);
            var damageBonus = (decimal)dummyType.GetMethod("ModifyDamageAdditive")!.Invoke(dummy, new[] { null, (object)6m, move, creature, card, null })!;
            var blockBonus = (decimal)powerType.GetMethod("ModifyBlockAdditive")!.Invoke(power, new[] { creature, (object)5m, move, card, null })!;
            Require(damageBonus == (cardName == "GeneralStrike" ? 3m : 0m), "Strike Dummy recognizes only Strike, including upgrades.");
            Require(blockBonus == (cardName == "GeneralDefend" ? 2m : 0m), "Fasten recognizes only Defend, including upgrades.");
        }
    }
}

void CheckUpgradeHighlight()
{
    foreach (var canonical in cards)
    {
        var id = (string)Read(canonical, "DesignId");
        var definition = catalog[id];
        var preview = cardModel.GetMethod("ToMutable")!.Invoke(canonical, null)!;
        cardModel.GetMethod("UpgradeInternal")!.Invoke(preview, new object[] { false });
        var rendered = (string)cardModel.GetMethod("GetDescriptionForUpgradePreview")!.Invoke(preview, null)!;
        var greenParts = Regex.Matches(rendered, @"\[green\](.*?)\[/green\]", RegexOptions.Singleline)
            .Cast<Match>().Select(match => StripTags(match.Groups[1].Value)).Where(value => value.Length > 0).ToArray();
        // Independent oracle: numeric changes plus explicit newly added upgrade text.
        var before = Regex.Matches(StripTags(definition.GetProperty("baseText").GetString()!), @"\d+")
            .Cast<Match>().Select(match => match.Value).ToArray();
        var after = Regex.Matches(StripTags(definition.GetProperty("upgradedText").GetString()!), @"\d+")
            .Cast<Match>().Select(match => match.Value).ToArray();
        Require(before.Length == after.Length || id == "GENERAL_QUICK_CAST", "Numeric upgrade fixture shape: " + id);
        var expected = before.Zip(after).Where(pair => pair.First != pair.Second).Select(pair => pair.Second).ToArray();
        if (id == "GENERAL_STRIKE") expected = new[] { "9" };
        if (id == "GENERAL_DEFEND") expected = new[] { "8" };
        if (id == "GENERAL_SWORD_THRUST") expected = new[] { "11", "4" };
        if (id == "GENERAL_RAIN_OF_FIRE") expected = new[] { "20", "6" };
        if (id == "GENERAL_REINFORCEMENTS") expected = new[] { "2" };
        if (id == "GENERAL_BRAVE_CHARGE") expected = new[] { "3" };
        if (id == "GENERAL_REPEATING_CROSSBOW") expected = new[] { "6" };
        if (id == "GENERAL_THUNDER_STRIKE") expected = new[] { "9", "4" };
        if (id == "GENERAL_REBUILD_LINE") expected = new[] { "步" };
        if (id == "GENERAL_QUICK_CAST") expected = new[] { "\n抽1张牌。" };
        Require(greenParts.SequenceEqual(expected),
            "Only changed effect fields may be green: " + id + " => " + rendered);
        var expectedText = definition.GetProperty("upgradedText").GetString()!;
        if (id == "GENERAL_STRIKE") expectedText = "造成9点伤害。";
        if (id == "GENERAL_DEFEND") expectedText = "获得8点格挡。";
        if (id == "GENERAL_SWORD_THRUST") expectedText = "造成11点伤害。\n给予4层流血。";
        if (id == "GENERAL_ESTABLISH_LINE") expectedText = "获得4点格挡。\n选择一个塔系，建造或升级其防御塔。";
        if (id == "GENERAL_RAIN_OF_FIRE") expectedText = "对所有敌人造成20点伤害。\n给予所有敌人6层灼伤。";
        Require(StripTags(rendered).Contains(StripTags(expectedText)), "Preview keeps full upgraded effect: " + id);
        cardModel.GetMethod("FinalizeUpgradeInternal")!.Invoke(preview, null);
        var normal = (string)descriptionMethod.Invoke(preview, new[] { noPile, null })!;
        Require(!normal.Contains("[green]"), "Normal upgraded description restores normal colors: " + id);
    }
}

void CheckDescription(object card, JsonElement definition, bool upgraded)
{
    var rendered = (string)descriptionMethod.Invoke(card, new[] { noPile, null })!;
    Require(!rendered.Contains('{') && !rendered.Contains("费用降至") && !rendered.Contains("效果不变"), "No unformatted placeholders or upgrade notes.");
    var expected = definition.GetProperty(upgraded ? "upgradedText" : "baseText").GetString()!;
    if (definition.GetProperty("id").GetString() == "GENERAL_STRIKE") expected = "造成" + (upgraded ? "9" : "6") + "点伤害。";
    if (definition.GetProperty("id").GetString() == "GENERAL_DEFEND") expected = "获得" + (upgraded ? "8" : "5") + "点[gold]格挡[/gold]。";
    if (definition.GetProperty("id").GetString() == "GENERAL_ESTABLISH_LINE") expected = "获得4点格挡。\n选择一个塔系，建造或升级其防御塔。";
    if (definition.GetProperty("id").GetString() == "GENERAL_SWORD_THRUST") expected = "造成" + (upgraded ? "11" : "8") + "点伤害。\n给予" + (upgraded ? "4" : "3") + "层流血。";
    if (definition.GetProperty("id").GetString() == "GENERAL_RAIN_OF_FIRE")
    {
        expected = "对所有敌人造成" + (upgraded ? "20" : "16") + "点伤害。\n给予所有敌人" + (upgraded ? "6" : "4") + "层灼伤。";
        Require(Regex.Matches(StripTags(rendered), "法术").Count == 1 && Regex.Matches(StripTags(rendered), "冷却3").Count == 1,
            "Spell and Cooldown3 append exactly once through keyword attributes.");
    }
    Require(StripTags(rendered).Contains(StripTags(expected)), "Displayed current effect: " + Read(card, "DesignId") + " expected=" + expected + " actual=" + rendered);
    foreach (var keyword in definition.GetProperty("standardKeywords").EnumerateArray())
    {
        var word = keyword.GetString() == "Exhaust" ? "消耗" : "保留";
        Require(Regex.Matches(StripTags(rendered), word).Count == 1, "One automatic keyword: " + Read(card, "DesignId"));
    }
    renderedCardAudit.Add(new { id = (string)Read(card, "DesignId"), upgraded, name = (string)Read(card, "Title"),
        type = Read(card, "Type").ToString(), rarity = Read(card, "Rarity").ToString(), target = Read(card, "TargetType").ToString(),
        cost = (int)Read(card, "EnergyCost").GetType().GetMethod("GetWithModifiers")!.Invoke(Read(card, "EnergyCost"), new[] { Enum.Parse(costModifiers, "None") })!,
        text = rendered, plainText = StripTags(rendered) });
    renderedDescriptions++;
}

void InitializeTestLocalization(Dictionary<string, string> cardTranslations)
{
    var locManager = game.GetType("MegaCrit.Sts2.Core.Localization.LocManager", true)!;
    var instance = RuntimeHelpers.GetUninitializedObject(locManager);
    locManager.GetProperty("Instance")!.SetValue(null, instance);
    locManager.GetProperty("CultureInfo")!.SetValue(instance, CultureInfo.GetCultureInfo("zh-Hans"));
    locManager.GetProperty("Language")!.SetValue(instance, "zhs");
    var locTable = game.GetType("MegaCrit.Sts2.Core.Localization.LocTable", true)!;
    var tables = (IDictionary)Activator.CreateInstance(typeof(Dictionary<,>).MakeGenericType(typeof(string), locTable))!;
    tables.Add("cards", Activator.CreateInstance(locTable, new object?[] { "cards", cardTranslations, null })!);
    var keywords = ReadPckTranslations("localization/zhs/card_keywords.json");
    tables.Add("card_keywords", Activator.CreateInstance(locTable, new object?[] { "card_keywords", keywords, null })!);
    var powers = ReadPckTranslations("localization/zhs/powers.json");
    foreach (var powerType in customModels.Where(type => typeof(MegaCrit.Sts2.Core.Models.PowerModel).IsAssignableFrom(type)))
    {
        var power = database.GetMethod("Power", BindingFlags.Public | BindingFlags.Static)!.MakeGenericMethod(powerType).Invoke(null, null)!;
        var powerId = (string)Read(Read(power, "Id"), "Entry");
        foreach (var entry in ((IEnumerable)Read(power, "Localization")).Cast<object>())
        {
            var tuple = (ITuple)entry;
            powers[powerId + "." + tuple[0]] = (string)tuple[1]!;
        }
    }
    tables.Add("powers", Activator.CreateInstance(locTable, new object?[] { "powers", powers, null })!);
    tables.Add("monsters", Activator.CreateInstance(locTable, new object?[] { "monsters", ReadPckTranslations("localization/zhs/monsters.json"), null })!);
    tables.Add("static_hover_tips", Activator.CreateInstance(locTable, new object?[] { "static_hover_tips", ReadPckTranslations("localization/zhs/static_hover_tips.json"), null })!);
    tables.Add("intents", Activator.CreateInstance(locTable, new object?[] { "intents", ReadPckTranslations("localization/zhs/intents.json"), null })!);
    // Native language loading supplies English fallback. The beta's Chinese
    // ancient table omits common PROCEED keys required by the ending option.
    tables.Add("relics", Activator.CreateInstance(locTable, new object?[] { "relics", ReadPckTranslations("localization/zhs/relics.json"), null })!);
    tables.Add("potions", Activator.CreateInstance(locTable, new object?[] { "potions", ReadPckTranslations("localization/zhs/potions.json"), null })!);
    var characters = ReadPckTranslations("localization/zhs/characters.json");
    foreach (var value in loc.Cast<ITuple>())
        characters[(string)Read(Read(model, "Id"), "Entry") + "." + value[0]] = (string)value[1]!;
    tables.Add("characters", Activator.CreateInstance(locTable, new object?[] { "characters", characters, null })!);
    foreach (var table in new[] { "events", "encounters", "card_selection", "gameplay_ui", "enchantments" })
        tables.Add(table, Activator.CreateInstance(locTable, new object?[] { table, ReadPckTranslations("localization/zhs/" + table + ".json"), null })!);
    var ancientFallback = Activator.CreateInstance(locTable, new object?[] { "ancients", ReadPckTranslations("localization/eng/ancients.json"), null })!;
    tables.Add("ancients", Activator.CreateInstance(locTable, new object?[] { "ancients", ReadPckTranslations("localization/zhs/ancients.json"), ancientFallback })!);
    locManager.GetField("_tables", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(instance, tables);
    locManager.GetMethod("LoadLocFormatters", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(instance, null);
}

Dictionary<string, string> ReadPckTranslations(string path)
{
    using var stream = File.OpenRead(Path.Combine(Path.GetDirectoryName(directories[1])!, "SlayTheSpire2.pck"));
    using var reader = new BinaryReader(stream);
    Require(reader.ReadUInt32() == 0x43504447 && reader.ReadUInt32() == 3, "Installed PCK v3 fixture.");
    stream.Position = 24;
    var fileBase = reader.ReadUInt64();
    var directory = reader.ReadUInt64();
    stream.Position = checked((long)directory);
    var count = reader.ReadUInt32();
    for (var index = 0; index < count; index++)
    {
        var name = System.Text.Encoding.UTF8.GetString(reader.ReadBytes(checked((int)reader.ReadUInt32()))).TrimEnd('\0');
        var offset = reader.ReadUInt64();
        var size = reader.ReadUInt64();
        reader.ReadBytes(16);
        var flags = reader.ReadUInt32();
        if (name != path) continue;
        Require(flags == 0, "Unencrypted localization fixture.");
        stream.Position = checked((long)(fileBase + offset));
        return JsonSerializer.Deserialize<Dictionary<string, string>>(reader.ReadBytes(checked((int)size)))!;
    }
    throw new InvalidOperationException("Missing PCK localization fixture: " + path);
}

static string StripTags(string text)
{
    text = Regex.Replace(text, @"\{energyPrefix:energyIcons\((\d+)\)\}", m => int.Parse(m.Groups[1].Value) >= 5 ? m.Groups[1].Value : "");
    text = Regex.Replace(text, @"\[img[^\]]*\].*?\[/img\]", "");
    return Regex.Replace(text, "\\[.*?\\]", "");
}
static object Read(object instance, string name) => instance.GetType().GetProperty(name)!.GetValue(instance)!;

object Get(string name) => character.GetProperty(name)!.GetValue(model)!;
static void Require(bool condition, string reason)
{
    if (!condition) throw new InvalidOperationException(reason);
}
}
catch (Exception error)
{
    Console.Error.WriteLine(error);
    Environment.Exit(1);
}
