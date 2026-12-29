# Isolated comparison plates. Capture the three in-game views with the town smoke scenarios.
extends SceneTree

const TOWNS := {
    "haven": "mage-guild", "sylvan": "elder-grove", "academy": "observatory",
    "necropolis": "necromancy-amplifier", "inferno": "altar-of-brimstone",
    "dungeon": "mana-spring", "stronghold": "proving-ring", "swamp-bestiary": "war-lodge",
}

var studio := SubViewport.new()
var camera := Camera3D.new()
var labels := {}
var views := {}
var hall_scales := {}

func _initialize():
    run.call_deferred()

func light(direction: Vector3, tint: Color, strength: float, key := false):
    var sun := DirectionalLight3D.new()
    studio.add_child(sun)
    sun.look_at(direction)
    sun.light_color = tint
    sun.light_energy = strength
    sun.shadow_enabled = key
    sun.directional_shadow_max_distance = 145
    sun.light_angular_distance = 2.2
    sun.shadow_blur = 1.6

func setup():
    studio.own_world_3d = true
    studio.size = Vector2i(2400, 1440)
    studio.msaa_3d = Viewport.MSAA_4X
    studio.mesh_lod_threshold = 0.0
    studio.render_target_update_mode = SubViewport.UPDATE_ALWAYS
    root.add_child(studio)
    studio.add_child(camera)
    camera.fov = 18
    var env := Environment.new()
    env.background_mode = Environment.BG_COLOR
    env.background_color = Color("34404b")
    env.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
    env.ambient_light_color = Color("d4e4ff")
    env.ambient_light_energy = .44
    env.tonemap_mode = Environment.TONE_MAPPER_FILMIC
    env.tonemap_exposure = .79
    env.ssao_enabled = true
    env.ssao_radius = 1.7
    env.ssao_intensity = 2.2
    env.glow_enabled = true
    env.glow_intensity = .45
    env.fog_enabled = true
    env.fog_mode = Environment.FOG_MODE_DEPTH
    env.fog_depth_begin = 110
    env.fog_depth_end = 210
    env.fog_density = 1
    env.fog_light_color = Color("293642")
    camera.environment = env
    var floor_mesh := PlaneMesh.new()
    floor_mesh.size = Vector2(700, 700)
    var mat := StandardMaterial3D.new()
    mat.albedo_color = Color("20262d")
    mat.roughness = .89
    floor_mesh.material = mat
    var ground := MeshInstance3D.new()
    ground.mesh = floor_mesh
    ground.position.y = -.01
    studio.add_child(ground)
    light(Vector3(1, -1.3, -.75), Color("ffedcc"), 1.8, true)
    light(Vector3(-.4, -.4, 1), Color("bddcfa"), 1.48)
    light(Vector3(-1, -.2, -.5), Color("dbe4ff"), .26)

func model(parent: Node, town: String, plot: String, level := 1) -> Node3D:
    var path := "res://shared/models/towns/%s/%s_%d.glb" % [town, plot, level]
    var instance: Node3D = load(path).instantiate()
    parent.add_child(instance)
    return instance

# Read the same level names and creature upgrades as the game, including local building overrides.
func read_labels():
    var folder := ProjectSettings.globalize_path("res://").path_join("../../Core/data").simplify_path()
    var buildings := FileAccess.open(folder.path_join("buildings.csv"), FileAccess.READ)
    buildings.get_csv_line()
    while buildings.get_position() < buildings.get_length():
        var row := buildings.get_csv_line()
        if row.size() >= 4:
            labels[row[1] + "/" + row[0] + "_" + row[2]] = row[3]
    buildings.close()
    var creatures := FileAccess.open(folder.path_join("creatures.csv"), FileAccess.READ)
    creatures.get_csv_line()
    var upgrades := {}
    while creatures.get_position() < creatures.get_length():
        var row := creatures.get_csv_line()
        if row.size() >= 6:
            labels["/dwelling-" + row[0] + "_1"] = row[1]
            if not row[5].is_empty():
                upgrades[row[0]] = row[5]
    creatures.close()
    for line in upgrades:
        labels["/dwelling-" + line + "_2"] = labels["/dwelling-" + upgrades[line] + "_1"]

func run():
    var args := OS.get_cmdline_user_args()
    if args.size() != 1 or DisplayServer.get_name() == "headless":
        push_error("Use a renderer and pass -- <absolute output directory>")
        quit(1)
        return
    DirAccess.make_dir_recursive_absolute(args[0])
    setup()
    for town in TOWNS.keys() + ["conflux", "dragon-utopia"]:
        var fort := Node3D.new()
        var beacon := Node3D.new()
        var capitol := Node3D.new()
        studio.add_child(fort)
        studio.add_child(beacon)
        studio.add_child(capitol)
        if town in TOWNS:
            # Compare the three silhouettes at their relative in-game sizes, on one baseline.
            var layout: Node3D = load("res://shared/scenes/towns/%s.tscn" % town).instantiate()
            var ward: Node3D = layout.get_node("Town/plot_fort")
            var hall: Node3D = layout.get_node("Town/plot_town-hall")
            var shot: Camera3D = layout.get_node("Camera")
            var a: Vector3 = layout.get_node("Town/ReserveA").position
            var b: Vector3 = layout.get_node("Town/ReserveB").position
            var plots: Node3D = layout.get_node("Town")
            var view := shot.transform.affine_inverse() * plots.transform
            var rows := []
            for i in 3:
                rows.append([view.basis.x[i], view.basis.y[i], view.basis.z[i]])
            views[town] = {
                "sites": [a.x, a.z, b.x, b.z], "fov": shot.fov,
                "rows": rows,
                "offset": [view.origin.x, view.origin.y, view.origin.z],
            }
            model(fort, town, "fort", 3)
            model(capitol, town, "town-hall", 4).scale = hall.scale / ward.scale
            hall_scales[town] = hall.scale / hall.scale.x
            var landmark: Node3D = plots.get_node("plot_" + TOWNS[town])
            beacon.scale = landmark.scale / ward.scale
            layout.free()
            var level := int({"haven": 4, "swamp-bestiary": 3}.get(town, 1))
            model(beacon, town, TOWNS[town], level)
        else:
            # Firstborn have only their adventure models. Keep them out of the playable layouts.
            var exterior: Node3D = load("res://shared/models/objects/object_town_%s.glb" % town).instantiate()
            fort.add_child(exterior)
            exterior.scale = Vector3.ONE * 4.5
        var wide: bool = town in ["sylvan", "stronghold", "inferno"]
        var high: bool = town in ["sylvan", "dungeon", "inferno"]
        var center := Vector3(0, 11.0 if high else 8.3, 0)
        var distance := 143.0 if wide else 132.0
        camera.position = center + Vector3(0, .28, 1).normalized() * distance
        camera.look_at(center)
        beacon.position.x = -23 if wide else -21
        capitol.position.x = 22
        if town not in TOWNS:
            fort.position.x = 0
            camera.position = center + Vector3(0, .56, 1).normalized() * 105
            camera.look_at(center)
        for angle in [-25, 0, 25]:
            fort.rotation_degrees.y = angle
            beacon.rotation_degrees.y = angle
            capitol.rotation_degrees.y = angle
            for frame in 4:
                await RenderingServer.frame_post_draw
            var plate := studio.get_texture().get_image()
            plate.resize(1600, 960, Image.INTERPOLATE_LANCZOS)
            var path := args[0].path_join("%s-%s.webp" % [town, {-25: "left", 0: "front", 25: "right"}[angle]])
            if plate.save_webp(path, true, .94) != OK:
                push_error("Cannot write " + path)
                quit(1)
                return
        fort.free()
        beacon.free()
        capitol.free()
    studio.size = Vector2i(1024, 768)
    camera.projection = Camera3D.PROJECTION_ORTHOGONAL
    read_labels()
    var names := {}
    for town in TOWNS:
        names[town] = await catalogue(town, args[0])
    var data := FileAccess.open(args[0].path_join("catalogue.js"), FileAccess.WRITE)
    data.store_line("const catalogue = " + JSON.stringify(names, "  ") + ";")
    data.store_line("const townCameras = " + JSON.stringify(views) + ";")
    data.close()
    quit()

# Each plot keeps the same camera and scale for every level so changes in height are visible.
func catalogue(town: String, folder: String) -> Array:
    var levels := {}
    for file in DirAccess.get_files_at("res://shared/models/towns/" + town):
        if file.ends_with(".glb"):
            var plot := file.get_slice("_", 0)
            levels[plot] = maxi(levels.get(plot, 0), int(file.get_basename().get_slice("_", 1)))
    var names := []
    var count := 0
    for highest in levels.values():
        count += int(highest)
    var atlas := Image.create(6 * 512, ceili(count / 6.0) * 384, false, Image.FORMAT_RGB8)
    for plot in levels:
        var variants := []
        var bounds := AABB()
        for n in range(1, levels[plot] + 1):
            var variant := model(studio, town, plot, n)
            # Halls have non-uniform plot scales. Keep the same proportions as
            # the town view so circular dials and arches stay round.
            if plot == "town-hall":
                variant.scale = hall_scales[town]
            variant.visible = false
            variants.append(variant)
            for mesh in variant.find_children("*", "MeshInstance3D", true, false):
                bounds = bounds.merge(mesh.global_transform * mesh.get_aabb())
        var center := bounds.get_center()
        camera.position = center + Vector3(.38, .39, 1).normalized() * 64
        camera.look_at(center)
        var projected := camera.global_transform.affine_inverse() * bounds
        camera.size = maxf(projected.size.y, projected.size.x * .75) * 1.09
        var first := names.size()
        for variant in variants:
            variant.visible = true
            for frame in 2:
                await RenderingServer.frame_post_draw
            var plate := studio.get_texture().get_image()
            plate.convert(Image.FORMAT_RGB8)
            plate.resize(512, 384, Image.INTERPOLATE_LANCZOS)
            var index := names.size()
            atlas.blit_rect(plate, Rect2i(0, 0, 512, 384), Vector2i(index % 6 * 512, floori(index / 6.0) * 384))
            var key := "/%s_%d" % [plot, names.size() - first + 1]
            names.append([plot, labels.get(town + key, labels.get(key, plot))])
            variant.free()
    if atlas.save_webp(folder.path_join(town + "-catalogue.webp"), true, .94) != OK:
        push_error("Could not save catalogue for " + town)
        quit(1)
    return names
