# One mipmapped atlas. Each pair of rows holds sixteen related finishes.
extends SceneTree

const SIDE := 128
const ART := "res://shared/textures/ui/creatures/icon_creature_"
const DEST := "res://shared/textures/creature_livery.png"

# Cloth, steel, fire, facing, guard hairs, links, wood, hide, shields, skin,
# feather, filigree, chased plate, boot, homespun. Sample only opaque interiors.
const FIELDS := [
    ["pikeman", Rect2i(218, 234, 28, 73)],
    ["footman", Rect2i(244, 51, 24, 12)],
    ["archer", Rect2i(189, 154, 41, 46)],
    ["champion", Rect2i(309, 331, 13, 30)],
    ["sacred-warrior", Rect2i(119, 96, 20, 33)],
    ["pikeman", Rect2i(208, 137, 19, 34)],
    ["footman", Rect2i(301, 188, 12, 57)],
    ["archer", Rect2i(145, 355, 23, 39)],
    ["footman"], ["crusader"],
    ["footman", Rect2i(252, 92, 12, 10)],
    ["royal-griffin", Rect2i(104, 170, 35, 25)],
    ["sacred-warrior", Rect2i(191, 119, 26, 13)],
    ["sacred-warrior", Rect2i(188, 242, 36, 20)],
    ["pikeman", Rect2i(177, 449, 21, 14)],
    ["monk", Rect2i(212, 277, 21, 43)],
    # Velvet, iron, fire, facing, fur, mail, oak, leather, scales, wing,
    # skin, feather, foliage, embossed armour, stone and ice.
    ["academy.sorcerer", Rect2i(210, 260, 37, 89)],
    ["academy.iron-golem", Rect2i(156, 117, 48, 34)],
    ["sylvan.fire-bird", Rect2i(301, 149, 18, 30)],
    ["sylvan.arcane-archer", Rect2i(188, 280, 24, 49)],
    ["sylvan.satyr", Rect2i(240, 277, 30, 43)],
    ["academy.dwarf-defender", Rect2i(205, 200, 39, 43)],
    ["sylvan.ancient-treant", Rect2i(231, 228, 37, 68)],
    ["academy.dwarf", Rect2i(222, 299, 40, 35)],
    ["academy.naga", Rect2i(242, 255, 35, 38)],
    ["sylvan.sprite", Rect2i(217, 153, 22, 38)],
    ["sylvan.satyr", Rect2i(251, 157, 26, 46)],
    ["sylvan.silver-pegasus", Rect2i(333, 95, 29, 45)],
    ["sylvan.pixie", Rect2i(265, 280, 24, 21)],
    ["academy.animated-armor", Rect2i(159, 123, 51, 40)],
    ["academy.gargoyle", Rect2i(212, 177, 42, 52)],
    ["academy.enchantress", Rect2i(253, 229, 39, 91)],
    # Funeral velvet, blackened iron, cinders, facing, mane, old mail, wood,
    # wrappings, obsidian scales, wing, skin, gauze, bone, gold, basalt, vapour.
    ["necropolis.vampire-lord", Rect2i(213, 229, 45, 133)],
    ["necropolis.death-knight", Rect2i(189, 193, 56, 64)],
    ["inferno.hell-charger", Rect2i(245, 205, 83, 51)],
    ["dungeon.shadow-matriarch", Rect2i(264, 205, 37, 83)],
    ["stronghold.behemoth", Rect2i(197, 80, 83, 61)],
    ["necropolis.skeleton-warrior", Rect2i(216, 264, 51, 45)],
    ["stronghold.ogre", Rect2i(219, 187, 51, 59)],
    ["neutral.mummy", Rect2i(248, 261, 40, 75)],
    ["dragon-utopia.black-dragon", Rect2i(309, 189, 48, 59)],
    ["inferno.arch-devil", Rect2i(133, 173, 27, 69)],
    ["dungeon.minotaur-guard", Rect2i(139, 173, 48, 45)],
    ["neutral.specter", Rect2i(245, 243, 40, 83)],
    ["necropolis.bone-dragon", Rect2i(277, 200, 29, 59)],
    ["neutral.golden-golem", Rect2i(149, 115, 64, 45)],
    ["inferno.ravager", Rect2i(224, 183, 64, 43)],
    ["necropolis.ghost-dragon", Rect2i(331, 189, 67, 83)],
    # Homespun, scutes, flame, facing, wool, links, wood, hide, green scales,
    # wing, skin, pinion, crest, worn plate, stone, ice.
    ["neutral.bandit", Rect2i(229, 261, 40, 72)],
    ["swamp-bestiary.mighty-gorgon", Rect2i(269, 181, 61, 77)],
    ["conflux.fire-elemental", Rect2i(224, 103, 56, 53)],
    ["dungeon.scout", Rect2i(235, 147, 45, 59)],
    ["neutral.mammoth", Rect2i(85, 189, 77, 104)],
    ["stronghold.centaur-warchief", Rect2i(272, 149, 37, 48)],
    ["stronghold.goblin", Rect2i(207, 288, 24, 43)],
    ["stronghold.wolf-raider", Rect2i(261, 193, 45, 51)],
    ["dragon-utopia.green-dragon", Rect2i(285, 208, 35, 43)],
    ["dragon-utopia.red-dragon", Rect2i(139, 120, 35, 53)],
    ["stronghold.orc", Rect2i(189, 153, 29, 48)],
    ["stronghold.roc", Rect2i(131, 144, 67, 83)],
    ["swamp-bestiary.hydra", Rect2i(278, 240, 32, 107)],
    ["stronghold.cyclops-king", Rect2i(235, 189, 40, 48)],
    ["conflux.earth-elemental", Rect2i(157, 259, 61, 67)],
    ["conflux.ice-elemental", Rect2i(264, 139, 75, 56)]
]

func source_point(field: int, uv: Vector2) -> Vector2:
    var x := uv.x - .5
    var y := uv.y
    if field == 8:
        return Vector2(322 + 74*x + 7*(y-.5), 152 + 134*y - 8*x)
    if field == 9:
        return Vector2(327 + 90*x + 44*y*y*y - 32*x*y + 11*sin(PI*y), 143 + 227*y + 7*x)
    if field == 10:
        return Vector2(251 + 31*uv.x, 70 + 31*y)
    if field == 2:
        return Vector2(186 + 39*uv.x, 155 + 45*y)
    # Mirrored repeats avoid a hard join. Inset the end points half a texel.
    var rect: Rect2i = FIELDS[field][1]
    var t := (2.0 * uv - Vector2.ONE).abs()
    return Vector2(rect.position) + Vector2(rect.size - Vector2i.ONE) * t

func _initialize():
    var atlas := Image.create_empty(SIDE*8, SIDE*8, false, Image.FORMAT_RGB8)
    for i in FIELDS.size():
        var id: String = FIELDS[i][0] if i >= 16 else "haven." + FIELDS[i][0]
        var src := Image.load_from_file(ProjectSettings.globalize_path(ART + id + ".png"))
        if src == null or src.get_size() != Vector2i(512, 512):
            quit(1)
            return
        var offset := Vector2i(i%8, floori(i/8.0))*SIDE
        var mean := 0.0
        for y in SIDE:
            for x in SIDE:
                var uv := (Vector2(x,y)+Vector2(.5,.5))/float(SIDE)
                var p := source_point(i, uv)
                var s := Vector2i(p)
                var t := p - Vector2(s)
                var a := src.get_pixelv(s).lerp(src.get_pixelv(s+Vector2i.RIGHT), t.x)
                var b := src.get_pixelv(s+Vector2i.DOWN).lerp(src.get_pixelv(s+Vector2i.ONE), t.x)
                var paint := a.lerp(b, t.y)
                if i >= 16 and paint.a < .86:
                    push_error("Material swatch outside " + id + " at " + str(s))
                    quit(1)
                    return
                atlas.set_pixelv(offset+Vector2i(x,y), paint)
                mean += paint.get_luminance()
        if i in [8, 9]:
            continue
        mean /= SIDE*SIDE
        # The skin supplies dye and occlusion. Preserve relative value and
        # warm/cool variation around a neutral mid-grey.
        for y in SIDE:
            for x in SIDE:
                var p := offset + Vector2i(x,y)
                var c := atlas.get_pixelv(p)
                var tone := c.get_luminance()
                var value := clampf(.5 + (tone-mean) * .78, .15, .87)
                var base := Color(value,value,value)
                atlas.set_pixelv(p, base + (c - Color(tone,tone,tone))*.32)
    quit(atlas.save_png(DEST))
