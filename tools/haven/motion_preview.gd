# Run from Game after importing. Optionally pass groups of six IDs after the directory.
# Encode frame%04d.jpg from frame 0 at 24 fps. Each group takes ten seconds.
extends SceneTree

const GROUPS := [
    ["haven.footman", "sylvan.arcane-archer", "haven.champion",
     "necropolis.death-knight", "academy.iron-golem", "stronghold.centaur-warchief"],
    ["swamp-bestiary.chaos-hydra", "inferno.cerberus", "stronghold.ancient-behemoth",
     "neutral.mammoth", "necropolis.death-weaver", "dungeon.medusa"],
    ["dragon-utopia.red-dragon", "conflux.storm-elemental", "sylvan.phoenix",
     "dungeon.manticore", "stronghold.thunderbird", "haven.seraph"]
]
const YAW := {"chaos-hydra": -13, "cerberus": -13, "arcane-archer": -10,
              "seraph": -24, "phoenix": -15, "thunderbird": -10, "death-weaver": -5}
const SIZE := Vector2i(1440, 810)
const FPS := 24
const CLIPS := ["idle", "travel", "strike", "hit", "defeat"]
const LABELS := ["Idle", "Travel", "Attack", "Hit", "Defeat"]
const START := [0, 82, 146, 182, 204, 240]
const GOLD := Color("f5d490")
const MUTED := Color("94a6bb")


class Actor:
    var model: Node3D
    var player: AnimationPlayer
    var rig: Skeleton3D
    var part: MeshInstance3D
    var stage := -1

    func pose(index: int, frame: int):
        if stage != index:
            var clip: String = CLIPS[index]
            if clip == "strike" and player.has_animation("shot"):
                clip = "shot"
            # Some clips leave entire joints unkeyed, including the bowstring.
            rig.reset_bone_poses()
            player.play(clip)
            stage = index
        var length := player.current_animation_length
        var count: int = START[index + 1] - START[index]
        var time := length * frame / (count - 1)
        if index == 0:
            # Keep each creature's own tempo. The shorter actions play in slow motion.
            time = fposmod(frame / float(FPS), length)
        elif index == 1:
            time = length * (frame % 32) / 31.0
        elif index == 4:
            time = length * minf(1.0, frame / 27.0)
        player.seek(time, true)
        if index == 0 and frame >= count - 9:
            var rest_weight := smoothstep(count - 9, count - 1, frame)
            for i in rig.get_bone_count():
                var rest := rig.get_bone_rest(i)
                rig.set_bone_pose(i, rig.get_bone_pose(i).interpolate_with(rest, rest_weight))

    # Project the skinned vertices through the camera at several points in every
    # action. Keep this one framing throughout, including the fall and wing strokes.
    func frame_actor(camera: Camera3D, center: Vector2):
        var view := camera.basis.inverse() * model.basis
        var arrays := part.mesh.surface_get_arrays(0)
        var points: PackedVector3Array = arrays[Mesh.ARRAY_VERTEX]
        var bones: PackedInt32Array = arrays[Mesh.ARRAY_BONES]
        var weights: PackedFloat32Array = arrays[Mesh.ARRAY_WEIGHTS]
        var joints: Array[int] = []
        var transforms: Array[Transform3D] = []
        for i in part.skin.get_bind_count():
            var j := part.skin.get_bind_bone(i)
            if j < 0:
                j = rig.find_bone(part.skin.get_bind_name(i))
            joints.append(j)
            transforms.append(Transform3D.IDENTITY)
        var bounds := Rect2()
        for index in CLIPS.size():
            var count: int = START[index + 1] - START[index]
            for frame in range(0, count, 4):
                pose(index, frame)
                for i in joints.size():
                    transforms[i] = rig.get_bone_global_pose(joints[i]) * part.skin.get_bind_pose(i)
                for i in points.size():
                    var k := i * 4
                    var p := transforms[bones[k]] * points[i]
                    if weights[k + 1] > 0:
                        p = p.lerp(transforms[bones[k + 1]] * points[i], weights[k + 1])
                    p = view * p
                    bounds = bounds.expand(Vector2(p.x, p.y))
        var scale_factor := minf(4.14 / bounds.size.x, 2.98 / bounds.size.y)
        model.scale = Vector3.ONE * scale_factor
        var offset := center - bounds.get_center() * scale_factor
        model.position = camera.basis * Vector3(offset.x, offset.y, 0)


func _initialize():
    call_deferred("render")


func caption(sheet: SubViewport, text: String, x: int, y: int, width: int, pixels: int, tint: Color) -> Label:
    var label := Label.new()
    label.text = text
    label.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
    label.add_theme_font_size_override("font_size", pixels)
    label.add_theme_color_override("font_color", tint)
    sheet.add_child(label)
    label.size = Vector2(width, 36)
    label.position = Vector2(x, y)
    return label


func studio(sheet: SubViewport) -> Camera3D:
    sheet.size = SIZE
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
    camera.size = SIZE.y / 100.0
    sheet.add_child(camera)
    camera.position = Vector3(10, 2.2, 8)
    camera.look_at(Vector3.ZERO)
    for settings in [[-49, 22, .94, "fff4e3"], [-26, -142, 1.8, "cfdefe"]]:
        var light := DirectionalLight3D.new()
        light.rotation_degrees = Vector3(settings[0], settings[1], 0)
        light.light_energy = settings[2]
        light.light_color = Color(settings[3])
        sheet.add_child(light)
    return camera


func record_group(ids: Array, page: int, destination: String, paint: ShaderMaterial) -> bool:
    var sheet := SubViewport.new()
    var camera := studio(sheet)
    caption(sheet, "ETERNAL WARS", 20, 17, 200, 21, GOLD)
    caption(sheet, "Creature motion   /   %02d" % (page + 1), 229, 17, 235, 21, MUTED)
    var tabs: Array[Label] = []
    for i in CLIPS.size():
        tabs.append(caption(sheet, LABELS[i], 810 + i * 120, 17, 120, 20, MUTED))
    var progress := ColorRect.new()
    progress.color = GOLD
    sheet.add_child(progress)
    var actors: Array[Actor] = []
    for i in ids.size():
        var id: String = ids[i]
        var scene := load("res://shared/scenes/battle/detail/" + id.replace(".", "/") + ".glb") as PackedScene
        if not scene:
            push_error("Could not load " + id)
            return false
        var actor := Actor.new()
        actor.model = scene.instantiate()
        sheet.add_child(actor.model)
        actor.player = actor.model.find_children("*", "AnimationPlayer", true, false)[0]
        actor.player.callback_mode_process = AnimationMixer.ANIMATION_CALLBACK_MODE_PROCESS_MANUAL
        actor.part = actor.model.find_children("*", "MeshInstance3D", true, false)[0]
        actor.rig = actor.part.get_node(actor.part.skeleton)
        var painted := paint.duplicate() as ShaderMaterial
        painted.set_shader_parameter("combat_surface", load("res://shared/textures/combat/" + id + ".png"))
        actor.part.material_override = painted
        actor.part.set_instance_shader_parameter("heraldry", Vector3(.032, .21, .53))
        var key := id.get_slice(".", 1)
        actor.model.rotation_degrees.y = YAW.get(key, 9)
        var center := Vector2((i % 3 - 1) * 4.8, 1.83 - (i / 3) * 3.71)
        actor.frame_actor(camera, center)
        caption(sheet, key.replace("-", " ").capitalize(), (i % 3) * 480, 389 + (i / 3) * 371,
                480, 22, Color("dde5ef"))
        actors.append(actor)
    # Warm the shader and default font before the first capture.
    for tick in 3:
        await process_frame
    for stage in CLIPS.size():
        var count: int = START[stage + 1] - START[stage]
        tabs[stage].add_theme_color_override("font_color", GOLD)
        progress.position = Vector2(824 + 120 * stage, 50)
        for i in count:
            progress.size = Vector2(92.0 * (i + 1) / count, 2)
            for actor in actors:
                actor.pose(stage, i)
            await RenderingServer.frame_post_draw
            var frame: int = page * START[-1] + START[stage] + i
            var path := destination.path_join("frame%04d.jpg" % frame)
            if sheet.get_texture().get_image().save_jpg(path, .95) != OK:
                push_error("Could not write " + path)
                return false
        tabs[stage].add_theme_color_override("font_color", MUTED)
    sheet.free()
    return true


func render():
    var args := OS.get_cmdline_user_args()
    if args.is_empty() or (args.size() - 1) % 6 != 0:
        push_error("Pass an output directory and optionally groups of six catalogue IDs")
        quit(1)
        return
    var paint := ShaderMaterial.new()
    paint.shader = load("res://shared/shaders/battle_creature.gdshader")
    paint.set_shader_parameter("creature_livery", load("res://shared/textures/creature_livery.png"))
    paint.set_shader_parameter("creature_panels", load("res://shared/textures/creature_panels.png"))
    var groups: Array = []
    for offset in range(1, args.size(), 6):
        groups.append(Array(args.slice(offset, offset + 6)))
    if groups.is_empty():
        groups = GROUPS
    for page in groups.size():
        if not await record_group(groups[page], page, args[0], paint):
            quit(1)
            return
    print("Rendered ", groups.size() * START[-1], " frames at ", FPS, " fps")
    quit()
