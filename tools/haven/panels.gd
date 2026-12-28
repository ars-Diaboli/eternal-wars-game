# Bake the material samples under the same lighting-neutral convention on every rig.
extends SceneTree

const SIDE := 128
const COLUMNS := 16
const ROWS := 14
const ART := "res://shared/textures/ui/creatures/icon_creature_"
const DEST := "res://shared/textures/creature_panels.png"

func _initialize():
    var source := FileAccess.open(get_script().resource_path.get_base_dir().path_join("panels.csv"), FileAccess.READ)
    var atlas := Image.create_empty(SIDE * COLUMNS, SIDE * ROWS, false, Image.FORMAT_RGBA8)
    source.get_csv_line()
    var valid := true
    for cell in COLUMNS * ROWS:
        var row := source.get_csv_line()
        if row.size() != 6 or int(row[0]) != cell:
            push_error("Missing or misplaced material in slot %d" % cell)
            quit(1)
            return
        var src := Image.load_from_file(ProjectSettings.globalize_path(ART + row[1] + ".png"))
        var crop := src.get_region(Rect2i(int(row[2]), int(row[3]), int(row[4]), int(row[5])))
        var mean := Color.BLACK
        var holes := 0
        for y in crop.get_height():
            for x in crop.get_width():
                var c := crop.get_pixel(x, y)
                mean += c
                if c.a < .85:
                    holes += 1
        if holes:
            push_error("Transparent pixels in %s, slot %d, count %d" % [row[1], cell, holes])
            valid = false
        mean /= float(crop.get_height() * crop.get_width())
        crop.resize(SIDE, SIDE, Image.INTERPOLATE_CUBIC)
        # Keep the original direction of the brush strokes. A high-pass residual
        # in alpha is the surface height, independent of the pigment in RGB.
        var wash := crop.duplicate() as Image
        wash.resize(9, 9, Image.INTERPOLATE_BILINEAR)
        wash.resize(SIDE, SIDE, Image.INTERPOLATE_CUBIC)
        var corner := Vector2i(cell % COLUMNS, cell / COLUMNS) * SIDE
        for y in SIDE:
            for x in SIDE:
                var c := crop.get_pixel(x, y)
                var low := wash.get_pixel(x, y)
                var h := c.get_luminance() - low.get_luminance()
                var value := .5 + (low.get_luminance() - mean.get_luminance()) * .52 + h * .91
                var tint := (c - mean) - Color.WHITE * (c.get_luminance() - mean.get_luminance())
                var texel := Color(value, value, value) + tint * .6
                texel.a = clampf(.5 + h * 1.24, .04, .96)
                atlas.set_pixelv(corner + Vector2i(x, y), texel)
    if not valid:
        quit(1)
        return
    quit(atlas.save_png(DEST))
