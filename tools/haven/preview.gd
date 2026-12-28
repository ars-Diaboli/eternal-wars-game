# Run from Game after importing. Check each bind and clip, then render the three-quarter views.
extends SceneTree

const ACTORS := [
    "footman", "crusader", "pikeman", "guardian", "archer", "marksman",
    "zealot", "inquisitor", "monk", "priest", "griffin", "royal-griffin",
    "lancer", "champion", "paladin", "sacred-warrior", "radiant-spirit", "seraph",
]
const SHOOTERS := ["archer", "marksman", "monk", "priest"]
const CELL := Vector2i(440, 460)
const HEIGHT := 2.12

func _initialize():
    call_deferred("render")

func check(model: Node3D, id: String) -> bool:
    var parts := model.find_children("*", "MeshInstance3D", true, false)
    if parts.size() != 1:
        return false
    var part: MeshInstance3D = parts[0]
    var rig := part.get_node_or_null(part.skeleton) as Skeleton3D
    if not rig or not part.skin or part.mesh.get_surface_count() != 1:
        return false
    var count := rig.get_bone_count()
    if rig.find_bone("Body_C") != 0 or count < 10 or part.skin.get_bind_count() != count:
        return false
    for i in count:
        var rest := rig.get_bone_global_rest(i)
        if not rest.is_finite() or not rest.basis.is_equal_approx(Basis.IDENTITY):
            return false
        var bind := part.skin.get_bind_bone(i)
        if bind == -1:
            bind = rig.find_bone(part.skin.get_bind_name(i))
        if bind < 0 or not (rig.get_bone_global_rest(bind) * part.skin.get_bind_pose(i)).is_equal_approx(Transform3D.IDENTITY):
            return false
    var mesh: ArrayMesh = part.mesh
    var triangles := mesh.surface_get_array_index_len(0) / 3
    var limit := 3000 if ACTORS.find(id) < 10 else 6000
    var arrays := mesh.surface_get_arrays(0)
    for attribute in [Mesh.ARRAY_BONES, Mesh.ARRAY_WEIGHTS, Mesh.ARRAY_COLOR, Mesh.ARRAY_TEX_UV, Mesh.ARRAY_TEX_UV2]:
        if not arrays[attribute]:
            return false
    if triangles <= 0 or triangles > limit:
        return false
    var players := model.find_children("*", "AnimationPlayer", true, false)
    if players.size() != 1:
        return false
    var player: AnimationPlayer = players[0]
    var clips := ["idle", "travel", "strike", "hit", "defeat"]
    if id in SHOOTERS:
        clips.append("shot")
    for clip in clips:
        if not player.has_animation(clip):
            return false
        var animation: Animation = player.get_animation(clip)
        if animation.get_track_count() == 0:
            return false
        for i in animation.get_track_count():
            var path := animation.track_get_path(i)
            if player.get_node(player.root_node).get_node_or_null(path) != rig or rig.find_bone(path.get_subname(0)) < 0:
                return false
    print(id, "   ", count, " bones   ", triangles, " triangles   ", clips.size(), " clips")
    return true

func render():
    var args := OS.get_cmdline_user_args()
    var actors := []
    for id in ACTORS:
        var scene = load("res://shared/scenes/battle/haven/" + id + ".glb")
        if not scene:
            quit(1)
            return
        var model: Node3D = scene.instantiate()
        root.add_child(model)
        if not check(model, id):
            push_error("Haven skin or clip check failed for " + id)
            quit(1)
            return
        actors.append(model)
    if args.is_empty():
        quit(0)
        return
    var sheet := SubViewport.new()
    sheet.size = CELL * Vector2i(6, 3)
    sheet.msaa_3d = Viewport.MSAA_4X
    sheet.render_target_update_mode = SubViewport.UPDATE_ALWAYS
    root.add_child(sheet)
    var world := WorldEnvironment.new()
    world.environment = Environment.new()
    world.environment.background_mode = Environment.BG_COLOR
    world.environment.background_color = Color("192534")
    world.environment.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
    world.environment.ambient_light_color = Color("cfdbf0")
    world.environment.ambient_light_energy = .44
    world.environment.tonemap_mode = Environment.TONE_MAPPER_FILMIC
    world.environment.tonemap_white = 3.2
    sheet.add_child(world)
    var camera := Camera3D.new()
    camera.projection = Camera3D.PROJECTION_ORTHOGONAL
    camera.size = 3 * HEIGHT
    sheet.add_child(camera)
    camera.position = Vector3(10, 4.1, 9.5)
    camera.look_at(Vector3.ZERO)
    for settings in [[-49, 22, .94, "fff4e3"], [-26, -142, 1.8, "cfdefe"]]:
        var light := DirectionalLight3D.new()
        light.rotation_degrees = Vector3(settings[0], settings[1], 0)
        light.light_energy = settings[2]
        light.light_color = Color(settings[3])
        sheet.add_child(light)
    var mat := ShaderMaterial.new()
    mat.shader = load("res://shared/shaders/battle_creature.gdshader")
    for i in actors.size():
        var model: Node3D = actors[i]
        model.reparent(sheet)
        var part: MeshInstance3D = model.find_children("*", "MeshInstance3D", true, false)[0]
        var rig: Skeleton3D = part.get_node(part.skeleton)
        var metres := rig.get_bone_global_rest(0).origin.y / .39
        part.material_override = mat
        part.set_instance_shader_parameter("metres_per_unit", metres)
        part.set_instance_shader_parameter("heraldry", Vector3(.032, .21, .53))
        var label := Label.new()
        label.text = ACTORS[i].capitalize()
        label.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
        label.add_theme_font_size_override("font_size", 25)
        label.add_theme_color_override("font_color", Color("f5d490") if i%2 else Color("dde5ef"))
        sheet.add_child(label)
        label.size = Vector2(CELL.x, 40)
        label.position = Vector2(i%6*CELL.x, (i/6+1)*CELL.y-49)
        var sizes := {"pikeman": .81, "lancer": .70, "priest": .91, "guardian": .94, "seraph": .69}
        var scale_factor: float = sizes.get(ACTORS[i], .79 if i >= 10 else 1.02)
        model.scale = Vector3.ONE / metres * scale_factor
        var yaw := {"crusader": -12, "inquisitor": -28, "lancer": 9, "champion": 7, "seraph": -40,
                    "radiant-spirit": -32, "royal-griffin": 7}
        model.rotation_degrees.y = yaw.get(ACTORS[i], 16)
        var center := -.22 if i == 13 else .04 if i >= 16 else -.08
        model.position = camera.basis * Vector3((i%6-2.5)*HEIGHT*CELL.x/CELL.y+center, (1-i/6)*HEIGHT-.66, 0)
    for mode in ["standing", "action", "reverse"]:
        for i in actors.size():
            var model: Node3D = actors[i]
            var player: AnimationPlayer = model.find_children("*", "AnimationPlayer", true, false)[0]
            var firing = ACTORS[i] in SHOOTERS
            match mode:
                "action":
                    model.rotation_degrees.y = 5 if i >= 16 else 7
                    player.play("shot" if firing else "strike")
                    player.seek(.12 if firing else .24, true)
                    player.pause()
                    model.position -= camera.basis.x * (.0 if firing or i >= 16 else .27)
                "reverse":
                    player.play("idle")
                    player.seek(.0, true)
                    player.pause()
                    model.position += camera.basis.x * (.12 if firing else .0 if i >= 16 else .4)
                    model.rotation_degrees.y = 170
        for tick in 5:
            await process_frame
        await RenderingServer.frame_post_draw
        var frame := sheet.get_texture().get_image()
        if frame.save_png(args[0].path_join(mode + ".png")) != OK:
            quit(1)
            return
    quit(0)
