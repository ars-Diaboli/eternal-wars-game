namespace EternalWars.Tools.Maps;

/// <summary>The pieces of the scenes the recipes set out: villages, fields, graveyards and works, by scenery id without its <c>scenery.</c>.</summary>
internal static class Scenes
{
    public static string[] Village { get; } =
        ["hamlet.hearth-cottage", "hamlet.bell-chapel", "hamlet.weaver-house", "hamlet.village-oven", "hamlet.dyer-cottage", "hamlet.raised-granary", "farmyard.straw-rick", "farmyard.hoop-wagon", "farmyard.apple-press", "farmyard.warp-loom"];

    public static string[] Farm { get; } =
        ["hamlet.hay-barn", "hamlet.hearth-cottage", "farmyard.harvest-kitchen-garden", "farmyard.straw-rick", "farmyard.harvest-plough", "farmyard.authored-verge-trough", "farmyard.harvest-hay-tools", "farmyard.apple-press", "farmyard.skep-shelter"];

    public static string[] Orchard { get; } = ["farmyard.harvest-apple-tree", "farmyard.harvest-cherry-tree", "farmyard.harvest-apple-tree"];

    public static string[] Fields { get; } = ["farmyard.harvest-wheat", "farmyard.harvest-stubble", "farmyard.harvest-wheat", "farmyard.authored-verge-thresh"];

    public static string[] Gardens { get; } = ["farmyard.authored-verge-furrows", "farmyard.authored-verge-onions", "farmyard.authored-verge-flax", "farmyard.harvest-kitchen-garden"];

    public static string[] Sheaves { get; } = ["farmyard.harvest-stooks", "farmyard.harvest-sunflowers", "farmyard.hay-hurdle"];

    public static string[] Woodcutters { get; } =
        ["hamlet.woodcutter-lodge", "relic.timber-stack", "relic.chopping-block", "farmyard.timber-wagon", "hamlet.charcoal-hut", "relic.timber-stack", "relic.leaf-fence", "deadwood.authored-woodlot-split"];

    public static string[] SylvanGrove { get; } =
        ["hamlet.faction-sylvan", "hamlet.authored-workshop-sylvan", "relic.authored-stag", "relic.ivy-dolmen", "relic.ivy-column", "relic.authored-ancestors", "flowers.bed", "relic.authored-owl"];

    public static string[] FishingVillage { get; } =
        ["hamlet.fisher-stilts", "farmyard.net-boat", "hamlet.reed-farmstead", "farmyard.authored-tidal-house", "relic.willow-creels", "relic.broken-jetty", "relic.grounded-skiff", "farmyard.authored-tidal-rice"];

    public static string[] BeachVillage { get; } =
        ["hamlet.fisher-stilts", "farmyard.net-boat", "farmyard.authored-tidal-house", "relic.willow-creels", "shore.lobster-creels", "relic.broken-jetty", "relic.grounded-skiff", "ruins.authored-tidal-kiln"];

    public static string[] Wrecks { get; } = ["shore.clinker-wreck", "relic.authored-tidal-keel", "shore.log-jam", "relic.grounded-skiff", "shore.split-groyne", "shore.lobster-creels", "shore.tide-stump"];

    public static string[] Graves { get; } =
        ["graveyard.riven-tomb", "graveyard.leaning-graves", "graveyard.eclipse-grave", "graveyard.cross-barrow", "graveyard.briar-tablets", "graveyard.urn-pedestal", "graveyard.lancet-pair", "graveyard.mourning-cage"];

    public static string[] Mausoleum { get; } =
        ["graveyard.hillside-vault", "graveyard.chapel-fall", "graveyard.niche-wall", "graveyard.graveyard-gate", "graveyard.lost-stair", "graveyard.soul-font", "graveyard.chain-spire", "graveyard.watch-fire"];

    public static string[] DeadVillage { get; } =
        ["hamlet.burned-byre", "hamlet.fire-damaged-inn", "hamlet.ivy-shell", "hamlet.ruined-dovecote", "farmyard.broken-cart", "graveyard.wattle-fold", "graveyard.bier-cart", "farmyard.kiln-ruin"];

    public static string[] NecropolisOutpost { get; } =
        ["hamlet.faction-necropolis", "hamlet.authored-workshop-necropolis", "graveyard.hart-pyre", "graveyard.dusk-dial", "graveyard.bound-menhir", "graveyard.watch-fire"];

    public static string[] DesertCamp { get; } =
        ["hamlet.clay-house", "relic.striped-shelter", "relic.caravan-cart", "relic.dry-well", "relic.striped-shelter", "farmyard.hoop-wagon", "relic.buried-amphorae", "farmyard.well-sweep"];

    public static string[] DesertRuins { get; } =
        ["ruins.authored-gatehouse", "relic.sun-pylon", "relic.cliff-tomb", "ruins.small", "relic.buried-amphorae", "relic.sun-pylon", "wall.authored-breach", "relic.bleached-ribs"];

    public static string[] OrcCamp { get; } =
        ["hamlet.faction-stronghold", "hamlet.authored-workshop-stronghold", "bones.large", "relic.caravan-cart", "farmyard.kiln-ruin", "bones.small", "farmyard.broken-cart"];

    public static string[] WinterVillage { get; } =
        ["hamlet.alpine-home", "hamlet.bell-chapel", "hamlet.woodcutter-lodge", "relic.authored-winter-sledge", "farmyard.timber-wagon", "relic.authored-winter-fence", "hamlet.alpine-home"];

    public static string[] AcademyOutpost { get; } =
        ["hamlet.faction-academy", "hamlet.authored-workshop-academy", "ruins.authored-winter-tower", "relic.authored-ancestors", "relic.authored-winter-fence"];

    public static string[] IceWorks { get; } = ["farmyard.authored-winter-cutters", "relic.authored-winter-sledge", "hamlet.authored-workshop-academy", "relic.authored-winter-sledge"];

    public static string[] TundraCamp { get; } =
        ["hamlet.turf-longhouse", "hamlet.corbel-huts", "farmyard.hay-hurdle", "hamlet.oak-longhall", "relic.authored-winter-fence", "farmyard.timber-wagon", "farmyard.straw-rick"];

    public static string[] StoneCouncil { get; } =
        ["ruins.art-landmark-old-council", "rock.art-landmark-tall-watch", "ruins.art-landmark-crown-of-stones", "relic.ivy-dolmen", "graveyard.bound-menhir", "ruins.art-landmark-tumbled-henge", "graveyard.dusk-dial"];

    public static string[] InfernoWorks { get; } =
        ["hamlet.faction-inferno", "farmyard.authored-cinder-casting", "hamlet.authored-workshop-inferno", "ruins.authored-cinder-dome", "farmyard.authored-cinder-dryer", "ruins.authored-cinder-wall", "relic.authored-cinder-teeth"];

    public static string[] MineWorks { get; } =
        ["ruins.authored-delve-windlass", "relic.authored-delve-rail", "ruins.authored-delve-ovens", "relic.authored-delve-grading", "relic.authored-delve-funnel", "relic.authored-delve-settling", "relic.authored-delve-harness", "relic.authored-delve-jig",
         "ruins.authored-delve-vent", "relic.authored-delve-rail"];

    public static string[] DelveWorks { get; } =
        ["ruins.authored-delve-windlass", "relic.authored-delve-rail", "ruins.authored-delve-vault", "relic.authored-delve-settling", "relic.authored-delve-funnel", "ruins.authored-delve-vent", "relic.authored-delve-harness", "relic.authored-delve-grading"];

    public static string[] DungeonOutpost { get; } =
        ["hamlet.faction-dungeon", "hamlet.authored-workshop-dungeon", "ruins.authored-delve-vault", "pillars.medium", "hamlet.authored-workshop-dungeon"];

    public static string[] FallenCity { get; } =
        ["ruins.authored-donjon", "ruins.authored-gatehouse", "ruins.authored-hall", "ruins.authored-corner", "ruins.medium", "wall.authored-breach", "ruins.small", "wall.authored-leaning", "ruins.authored-corner", "wall.h3", "relic.ivy-stairs", "relic.ivy-column"];

    public static string[] DrownedCity { get; } =
        ["ruins.authored-tidal-pier", "backwater.sunken-arcade", "ruins.authored-tidal-kiln", "relic.flooded-arch", "relic.authored-tidal-kerb", "backwater.flood-weir", "relic.authored-tidal-weir", "backwater.lost-landing", "relic.flooded-arch"];

    public static string[] DragonBones { get; } =
        ["skeleton.elder-dragon", "skeleton.wyrm-fall", "skeleton.coilwyrm", "skeleton.rib-wash", "bones.large", "skeleton.shed-carapace", "bones.small", "skeleton.tyrannosaur"];

    public static string[] Behemoths { get; } =
        ["skeleton.leviathan", "skeleton.stegosaurus", "skeleton.triceratops", "skeleton.rib-wash", "skeleton.tyrannosaur", "relic.bleached-ribs", "bones.large"];

    public static string[] MammothFall { get; } = ["skeleton.mammoth-fall", "skeleton.ivory-bed", "skeleton.mammoth-fall", "skeleton.ivory-bed"];

    public static string[] Dungeonside { get; } = ["farmyard.authored-delve-threadcap", "mushrooms.ring", "blight.brood-nest", "blight.silk-crags", "blight.funnel-den"];

    public static string[] Battlefield { get; } = ["farmyard.broken-cart", "bones.large", "bones.small", "wall.authored-breach", "farmyard.broken-cart", "bones.small", "wall.d2"];
}
