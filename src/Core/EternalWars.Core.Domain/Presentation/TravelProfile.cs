namespace EternalWars.Core.Domain.Presentation;

// Travel direction is local +X. Bank is signed and picks the leading side.
// Keep these independent of idle habits, attack forms and movement rules.
internal enum WingForm
{
    Griffin, Angel, Pixie, Pegasus, Firebird, Gargoyle, Dragon, Imp, Familiar, Devil,
    Manticore, Harpy, Roc, Insect, Wyvern, FaerieDragon,
}

internal enum DriftForm
{
    Djinn, Weaver, Vampire, Shroud, Eye, Orb, Wind, Water, Earth, Fire,
    Veil, Elemental, Specter, Efreet,
}

internal enum CoilForm { Naga, Medusa, Haspid }

// Rate in strokes or pulses per second. Angles are in radians. A glide
// reduces the middle strokes, leaving room for a full launch and braking flare.
internal sealed record WingProfile(WingForm Form, float Rate, float Stroke, float Glide, float Bank, float Tuck) : TravelProfile;
internal sealed record DriftProfile(DriftForm Form, float Rate, float Lean, float Bank, float Trail) : TravelProfile;
internal sealed record CoilProfile(CoilForm Form, float Wavelength, float Sway, float Bend, float Lag) : TravelProfile;

internal abstract record TravelProfile
{
    private static readonly Dictionary<string, TravelProfile> Profiles = new(StringComparer.Ordinal)
    {
        ["haven.griffin"] = new WingProfile(WingForm.Griffin, 3.40f, .66f, .32f, .12f, .66f),
        ["haven.royal-griffin"] = new WingProfile(WingForm.Griffin, 2.92f, .59f, .65f, -.08f, .81f),
        ["haven.radiant-spirit"] = new WingProfile(WingForm.Angel, 2.83f, .43f, .18f, -.06f, .39f),
        ["haven.seraph"] = new WingProfile(WingForm.Angel, 2.24f, .54f, .69f, .09f, .52f),
        ["sylvan.pixie"] = new WingProfile(WingForm.Pixie, 7.30f, .49f, .04f, .21f, .63f),
        ["sylvan.sprite"] = new WingProfile(WingForm.Pixie, 8.15f, .42f, .24f, -.26f, .78f),
        ["sylvan.pegasus"] = new WingProfile(WingForm.Pegasus, 3.13f, .56f, .37f, -.11f, .74f),
        ["sylvan.silver-pegasus"] = new WingProfile(WingForm.Pegasus, 2.70f, .51f, .71f, .08f, .88f),
        ["sylvan.fire-bird"] = new WingProfile(WingForm.Firebird, 4.12f, .69f, .27f, .17f, .73f),
        ["sylvan.phoenix"] = new WingProfile(WingForm.Firebird, 3.46f, .76f, .64f, -.19f, .87f),
        ["academy.gargoyle"] = new WingProfile(WingForm.Gargoyle, 3.08f, .52f, .19f, .10f, .35f),
        ["academy.obsidian-gargoyle"] = new WingProfile(WingForm.Gargoyle, 2.64f, .61f, .41f, -.07f, .46f),
        ["academy.djinn"] = new DriftProfile(DriftForm.Djinn, 2.32f, .24f, -.16f, .39f),
        ["academy.djinn-sultan"] = new DriftProfile(DriftForm.Djinn, 1.65f, .17f, .13f, .52f),
        ["academy.naga"] = new CoilProfile(CoilForm.Naga, 1.03f, .066f, .29f, 1.31f),
        ["academy.naga-queen"] = new CoilProfile(CoilForm.Naga, 1.32f, -.076f, .24f, 1.55f),
        ["necropolis.death-weaver"] = new DriftProfile(DriftForm.Weaver, 2.98f, .15f, .085f, .35f),
        ["necropolis.fate-weaver"] = new DriftProfile(DriftForm.Weaver, 2.14f, .21f, -.12f, .45f),
        ["necropolis.vampire"] = new DriftProfile(DriftForm.Vampire, 1.95f, .39f, -.14f, .48f),
        ["necropolis.vampire-lord"] = new DriftProfile(DriftForm.Vampire, 1.32f, .22f, .09f, .38f),
        ["necropolis.wight"] = new DriftProfile(DriftForm.Shroud, 1.63f, .19f, .13f, .31f),
        ["necropolis.wraith"] = new DriftProfile(DriftForm.Shroud, 2.09f, .31f, -.18f, .47f),
        ["necropolis.bone-dragon"] = new WingProfile(WingForm.Dragon, 2.75f, .51f, .27f, -.10f, .47f),
        ["necropolis.ghost-dragon"] = new WingProfile(WingForm.Dragon, 2.09f, .46f, .84f, .15f, .64f),
        ["inferno.imp"] = new WingProfile(WingForm.Imp, 6.84f, .49f, .06f, -.26f, .79f),
        ["inferno.familiar"] = new WingProfile(WingForm.Familiar, 5.79f, .53f, .19f, .19f, .66f),
        ["inferno.devil"] = new WingProfile(WingForm.Devil, 3.26f, .55f, .38f, .11f, .49f),
        ["inferno.arch-devil"] = new WingProfile(WingForm.Devil, 2.71f, .63f, .62f, -.14f, .62f),
        ["dungeon.medusa"] = new CoilProfile(CoilForm.Medusa, .96f, -.059f, .26f, 1.52f),
        ["dungeon.putrid-medusa"] = new CoilProfile(CoilForm.Medusa, .79f, .073f, .35f, 1.24f),
        ["dungeon.manticore"] = new WingProfile(WingForm.Manticore, 3.40f, .57f, .28f, -.14f, .73f),
        ["dungeon.scorpicore"] = new WingProfile(WingForm.Manticore, 2.94f, .61f, .43f, .17f, .83f),
        ["dungeon.spectator"] = new DriftProfile(DriftForm.Eye, 2.38f, .16f, -.15f, .43f),
        ["dungeon.beholder"] = new DriftProfile(DriftForm.Eye, 1.83f, .11f, .18f, .52f),
        ["stronghold.harpy"] = new WingProfile(WingForm.Harpy, 4.60f, .58f, .21f, .22f, .68f),
        ["stronghold.fury"] = new WingProfile(WingForm.Harpy, 5.35f, .64f, .38f, -.25f, .81f),
        ["stronghold.roc"] = new WingProfile(WingForm.Roc, 2.46f, .67f, .72f, -.12f, .61f),
        ["stronghold.thunderbird"] = new WingProfile(WingForm.Roc, 3.54f, .75f, .36f, .19f, .77f),
        ["swamp-bestiary.serpent-fly"] = new WingProfile(WingForm.Insect, 8.34f, .48f, .09f, -.29f, .60f),
        ["swamp-bestiary.wyvern"] = new WingProfile(WingForm.Wyvern, 3.31f, .49f, .35f, .17f, .62f),
        ["swamp-bestiary.wyvern-monarch"] = new WingProfile(WingForm.Wyvern, 2.69f, .57f, .62f, -.13f, .73f),
        ["conflux.wisp"] = new DriftProfile(DriftForm.Orb, 3.54f, .24f, .26f, .46f),
        ["conflux.worldwatcher"] = new DriftProfile(DriftForm.Orb, 1.44f, .12f, -.14f, .24f),
        ["conflux.air-spirit"] = new DriftProfile(DriftForm.Wind, 2.83f, .26f, -.24f, .46f),
        ["conflux.storm-elemental"] = new DriftProfile(DriftForm.Wind, 3.65f, .35f, .19f, .57f),
        ["conflux.water-spirit"] = new DriftProfile(DriftForm.Water, 1.83f, .18f, .19f, .32f),
        ["conflux.earth-spirit"] = new DriftProfile(DriftForm.Earth, 1.32f, .13f, -.07f, .12f),
        ["conflux.fire-spirit"] = new DriftProfile(DriftForm.Fire, 3.72f, .27f, -.16f, .39f),
        ["conflux.psychic-elemental"] = new DriftProfile(DriftForm.Veil, 1.21f, .12f, .11f, .32f),
        ["conflux.magic-elemental"] = new DriftProfile(DriftForm.Veil, 1.80f, .20f, -.18f, .41f),
        ["conflux.void-elemental"] = new DriftProfile(DriftForm.Elemental, 1.43f, .18f, -.12f, .28f),
        ["conflux.energy-elemental"] = new DriftProfile(DriftForm.Elemental, 3.21f, .32f, .24f, .44f),
        ["dragon-utopia.haspid"] = new CoilProfile(CoilForm.Haspid, 1.21f, .081f, .33f, 1.60f),
        ["dragon-utopia.royal-haspid"] = new CoilProfile(CoilForm.Haspid, 1.49f, -.086f, .41f, 1.82f),
        ["dragon-utopia.red-dragon"] = new WingProfile(WingForm.Dragon, 2.91f, .64f, .26f, .16f, .74f),
        ["dragon-utopia.faerie-dragon"] = new WingProfile(WingForm.FaerieDragon, 6.84f, .48f, .20f, -.23f, .71f),
        ["dragon-utopia.green-dragon"] = new WingProfile(WingForm.Dragon, 2.56f, .55f, .53f, -.14f, .61f),
        ["dragon-utopia.azure-dragon"] = new WingProfile(WingForm.Dragon, 1.88f, .52f, .77f, .07f, .52f),
        ["dragon-utopia.gold-dragon"] = new WingProfile(WingForm.Dragon, 2.23f, .57f, .66f, -.09f, .66f),
        ["dragon-utopia.black-dragon"] = new WingProfile(WingForm.Dragon, 1.79f, .65f, .57f, -.08f, .79f),
        ["neutral.specter"] = new DriftProfile(DriftForm.Specter, 1.52f, .18f, -.17f, .34f),
        ["neutral.banshee"] = new DriftProfile(DriftForm.Specter, 2.67f, .34f, .21f, .53f),
        ["neutral.lich-dragon"] = new WingProfile(WingForm.Dragon, 2.32f, .51f, .43f, .13f, .57f),
        ["neutral.efreet"] = new DriftProfile(DriftForm.Efreet, 2.76f, .29f, .16f, .45f),
    };

    internal static TravelProfile? For(string id) => Profiles.GetValueOrDefault(id);
}
