using System.Reflection;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Objects;

namespace EternalWars.Core.Network;

/// <summary>Explicit field order and logical wire names for adventure pieces. New fields stay local until listed.
/// An entry may use wireName:member to preserve a wire name after a storage rename.</summary>
internal static class ViewFields
{
    private static readonly Dictionary<string, string> Members = new(StringComparer.Ordinal)
    {
        ["ArtifactMerchant"] = "_stock",
        ["ArtifactPickup"] = "Artifact",
        ["AstrologersTower"] = "",
        ["BorderPost"] = "",
        ["BuffSite"] = "",
        ["Cartographer"] = "_buyers",
        ["CombatPlace"] = "",
        ["CreatureBank"] = "Guard Reward RewardArtifact MoreArtifacts PlunderedOn HiddenGuard",
        ["CreatureDwelling"] = "Creature Owner Available Guard",
        ["DenOfThieves"] = "",
        ["Deposit"] = "",
        ["Hero"] = "Id Name Owner _position Army Attack Defense SpellPower Knowledge _mana _spells HasSpellBook WarcriesLearned Morale Luck _warMachines Skills Artifacts _game _statuses _definition IsPlaceholder Biography Portrait Class _preferredCreature Specialty Level Formation WitchHutLevel MaxMovementPoints MovementPoints MovementBonusPercent MovementBonusFlat _baseScoutingRadius Experience",
        ["HillFort"] = "",
        ["KeymasterTent"] = "",
        ["LootSite"] = "",
        ["MagiEye"] = "",
        ["MagiWindow"] = "",
        ["MapGarrison"] = "Owner Troops",
        ["MapObject"] = "Id Definition _name Position Visits",
        ["MapTavern"] = "",
        ["Marketplace"] = "",
        ["Mine"] = "Owner Guard",
        ["MonsterGuard"] = "Creature Count Disposition NeverFlees Mode RandomTier",
        ["Obelisk"] = "_visitedBy",
        ["Observatory"] = "",
        ["OneWayGateEntrance"] = "Exit",
        ["OneWayGateExit"] = "",
        ["PandorasBox"] = "Event Contents Guard Message HiddenGuard",
        ["Prison"] = "Hero Level",
        ["QuestSite"] = "Quest Stage",
        ["RefugeeCamp"] = "Creature Available",
        ["ResourcePile"] = "Amount",
        ["ResourceProvider"] = "Owner Stored WasClaimed",
        ["SacrificialAltar"] = "",
        ["Sanctuary"] = "",
        ["Scenery"] = "Orientation",
        ["Shrine"] = "Spell",
        ["SignPost"] = "Message",
        ["SkillSchool"] = "_lessons",
        ["Sphinx"] = "Riddle",
        ["Town"] = "_buildings _dwellings _available Owner IsRandom _name Garrison GarrisonHero Governor LastBuilt LastBuiltName LastBuiltPlot GuildSpells FixedGuildSpells SchoolSpells",
        ["TownGate"] = "",
        ["TrainingSite"] = "",
        ["TreasureChest"] = "FixedValues",
        ["TwoWayGate"] = "LinkedGate",
        ["VisitLog"] = "_lastDay CollectedWeek",
        ["WarMachineFactory"] = "",
        ["WitchHut"] = "Skills",
    };

    internal static bool Projected(Type type) => type == typeof(Hero) || type == typeof(VisitLog) || typeof(MapObject).IsAssignableFrom(type);

    internal static IEnumerable<(FieldInfo Field, string Key)> Of(Type type)
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        foreach (var entry in Members[type.Name].Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var names = entry.Split(':');
            var member = names[^1];
            var field = type.GetField($"<{member}>k__BackingField", flags) ?? type.GetField(member, flags)
                ?? throw new InvalidOperationException($"Missing view field {type.Name}.{member}.");
            yield return (field, names[0].TrimStart('_'));
        }
    }
}
