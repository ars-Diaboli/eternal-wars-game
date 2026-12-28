# Run from Game after importing. Pass an output directory and optionally a page (1–64).
# Each page gives four seconds of frame%04d.jpg at 24 fps. Single pages start at frame 0.
extends SceneTree

const SIZE := Vector2i(1600, 900)
const STAGE := Vector2i(528, 548)
const FRAMES := 96
const FPS := 24
const GROUPS := ["haven", "academy", "sylvan", "conflux", "dungeon", "dragon-utopia",
    "inferno", "necropolis", "stronghold", "swamp-bestiary", "neutral"]
const PAGES := 64
const GOLD := Color("e6c58e")
const INK := Color("111923")
const FLOOR := """
shader_type spatial;
varying vec2 stone;
void vertex() {
    stone = VERTEX.xz;
}
void fragment() {
    vec2 uv = stone * vec2(.63, .93);
    uv.x += mod(floor(uv.y), 2.0) * .5;
    float grain = fract(sin(dot(floor(uv), vec2(56.13, 17.31))) * 4063.13);
    vec2 margin = .5 - abs(fract(uv) - .5);
    vec2 seam = smoothstep(vec2(0.), fwidth(uv) * 1.65, margin);
    float surface = (.86 + grain * .22) * (.8 + .2 * seam.x * seam.y);
    float visible = smoothstep(.45, .92, SCREEN_UV.y);
    ALBEDO = vec3(.028, .038, .054) * surface * visible;
    SPECULAR = 0.;
    ROUGHNESS = .92;
    EMISSION = vec3(.006, .010, .015) * (1.0 - visible);
}
"""


class Marcher:
    var camera: Camera3D
    var model: Node3D
    var player: AnimationPlayer
    var rig: Skeleton3D
    var part: MeshInstance3D
    var scale_factor := 1.0
    var center := Vector2.ZERO
    var origin := Vector3.ZERO
    var metres: float
    var clip := ""
    var contact := PackedFloat32Array()

    # Mirror CreatureTravel.PathFraction. The GLB has the vertical and lateral
    # motion baked into Body_C, while the battle view supplies the advance.
    func advance(t: float) -> float:
        if t < .16:
            return t * t / (.32 * .84)
        if t > .84:
            return 1.0 - (1.0 - t) * (1.0 - t) / (.32 * .84)
        return (t - .08) / .84

    func pose(frame: int) -> float:
        var u := clampf((frame - 7) / 40.0, 0, 2)
        var walking := u > 0 and u < 2
        var action := "travel" if walking else "idle"
        if clip != action:
            rig.reset_bone_poses()
            player.play(action)
            clip = action
        var phase := u - floorf(u)
        var time := phase * player.current_animation_length if walking else frame / float(FPS)
        player.seek(time, true)
        if not walking:
            var weight := smoothstep(0, 7, minf(frame, FRAMES - 1 - frame))
            for i in rig.get_bone_count():
                var rest := rig.get_bone_rest(i)
                rig.set_bone_pose(i, rig.get_bone_pose(i).interpolate_with(rest, weight))
        var angle := lerpf(61, 2, smoothstep(0, FRAMES - 1, frame))
        camera.basis = Basis(Vector3.UP, deg_to_rad(angle)) * Basis(Vector3.RIGHT, -.17)
        return floorf(u) + advance(phase)

    # Project every skinned frame into the turning camera, including the drift
    # across the shot. Use one scale for the entire walk, even with open wings.
    func measure():
        var arrays := part.mesh.surface_get_arrays(0)
        var points: PackedVector3Array = arrays[Mesh.ARRAY_VERTEX]
        var indices: PackedInt32Array = arrays[Mesh.ARRAY_BONES]
        var weights: PackedFloat32Array = arrays[Mesh.ARRAY_WEIGHTS]
        var joints: Array[int] = []
        var transforms: Array[Transform3D] = []
        for i in part.skin.get_bind_count():
            var j := part.skin.get_bind_bone(i)
            if j < 0:
                j = rig.find_bone(part.skin.get_bind_name(i))
            joints.append(j)
            transforms.append(Transform3D.IDENTITY)
        metres = rig.get_bone_rest(0).origin.y / .39
        var bounds := Rect2()
        for frame in FRAMES:
            var progress := pose(frame)
            var view := camera.basis.inverse()
            var drift := (progress - 1) * .23 * metres
            for i in joints.size():
                transforms[i] = rig.get_bone_global_pose(joints[i]) * part.skin.get_bind_pose(i)
            var sole := INF
            var extent := Rect2()
            for i in points.size():
                var k := i * 4
                var p := transforms[indices[k]] * points[i]
                if weights[k + 1] > 0:
                    p = p.lerp(transforms[indices[k + 1]] * points[i], weights[k + 1])
                sole = minf(sole, p.y)
                p = view * p
                var q := Vector2(p.x + drift, p.y)
                extent = Rect2(q, Vector2.ZERO) if i == 0 else extent.expand(q)
            # Keep the lowest sole on the slate through a stride. Leave the
            # flight arc intact when all four feet have cleared the ground.
            var lift := -clampf(sole, -.055 * metres, .035 * metres)
            contact.append(lift)
            extent.position.y += lift * view.y.y
            bounds = extent if frame == 0 else bounds.merge(extent)
        scale_factor = minf(4.88 / bounds.size.x, 4.77 / bounds.size.y)
        model.scale = Vector3.ONE * scale_factor
        center = bounds.get_center() * scale_factor

    func move(frame: int):
        var progress := pose(frame)
        var distance := metres * scale_factor
        origin = Vector3.RIGHT * (progress - 1) * 1.5 * distance
        model.position = origin + Vector3.UP * contact[frame] * scale_factor
        # A partial dolly leaves the real change of position visible in each lane.
        var x := center.x - (progress - 1) * .23 * distance
        camera.position = origin + camera.basis * Vector3(x, center.y - .06, 18)


func _initialize():
    call_deferred("render")


func bar(sheet: SubViewport, rect: Rect2, tint: Color):
    var line := ColorRect.new()
    line.color = tint
    line.position = rect.position
    line.size = rect.size
    sheet.add_child(line)


func caption(sheet: SubViewport, text: String, x: int, y: int, width: int, pixels: int, tint: Color):
    var label := Label.new()
    label.text = text
    label.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
    label.add_theme_font_size_override("font_size", pixels)
    label.add_theme_color_override("font_color", tint)
    label.position = Vector2(x, y)
    label.size = Vector2(width, 36)
    sheet.add_child(label)


func studio(sheet: SubViewport, x: int, floor_mat: Material) -> SubViewport:
    var container := SubViewportContainer.new()
    container.position = Vector2(x, SIZE.y - STAGE.y)
    container.size = STAGE
    sheet.add_child(container)
    var lane := SubViewport.new()
    lane.size = STAGE
    lane.own_world_3d = true
    lane.msaa_3d = Viewport.MSAA_4X
    lane.render_target_update_mode = SubViewport.UPDATE_ALWAYS
    container.add_child(lane)
    var world := WorldEnvironment.new()
    world.environment = Environment.new()
    world.environment.background_mode = Environment.BG_COLOR
    world.environment.background_color = INK
    world.environment.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
    world.environment.ambient_light_color = Color("c2d1e4")
    world.environment.ambient_light_energy = .32
    world.environment.ssao_enabled = true
    world.environment.ssao_radius = .38
    world.environment.ssao_intensity = 2.8
    world.environment.ssao_light_affect = .65
    world.environment.tonemap_mode = Environment.TONE_MAPPER_FILMIC
    world.environment.tonemap_white = 3.2
    lane.add_child(world)
    var floor_mesh := MeshInstance3D.new()
    var plane := PlaneMesh.new()
    plane.size = Vector2(90, 90)
    floor_mesh.mesh = plane
    floor_mesh.material_override = floor_mat
    floor_mesh.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
    lane.add_child(floor_mesh)
    for settings in [[-54, 80, 1.38, "ffebd4", true], [-29, -127, 2.08, "c4dbff", false]]:
        var light := DirectionalLight3D.new()
        light.rotation_degrees = Vector3(settings[0], settings[1], 0)
        light.light_energy = settings[2]
        light.light_color = Color(settings[3])
        light.shadow_enabled = settings[4]
        light.directional_shadow_max_distance = 30
        light.shadow_blur = 1.7
        lane.add_child(light)
    return lane


func record_page(ids: Array, page: int, start: int, destination: String, paint: Material, floor_mat: Material) -> bool:
    var sheet := SubViewport.new()
    sheet.size = SIZE
    sheet.disable_3d = true
    sheet.render_target_update_mode = SubViewport.UPDATE_ALWAYS
    root.add_child(sheet)
    bar(sheet, Rect2(Vector2.ZERO, SIZE), INK)
    bar(sheet, Rect2(26, 54, 1548, 1), Color("4a5057"))
    caption(sheet, "ETERNAL WARS", 14, 14, 196, 21, GOLD)
    var title := String(ids[0]).get_slice(".", 0).replace("-", " ").to_upper()
    caption(sheet, title, 600, 11, 400, 24, Color("f6ead3"))
    caption(sheet, "%02d   /   %02d" % [page + 1, PAGES], 1430, 14, 158, 20, GOLD)
    var cast: Array[Marcher] = []
    for i in ids.size():
        var id: String = ids[i]
        var scene := load("res://shared/scenes/battle/detail/" + id.replace(".", "/") + ".glb") as PackedScene
        var art := load("res://shared/textures/ui/creatures/icon_creature_" + id + ".png") as Texture2D
        if not scene or not art:
            push_error("Could not load " + id)
            return false
        var x := 4 + 532 * i + 266 * (3 - ids.size())
        var portrait := TextureRect.new()
        portrait.texture = art
        portrait.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
        portrait.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_CENTERED
        portrait.size = Vector2(248, 248)
        portrait.position = Vector2(x + 140, 56)
        sheet.add_child(portrait)
        caption(sheet, id.get_slice(".", 1).replace("-", " ").capitalize(), x, 305, STAGE.x, 25, GOLD)
        var lane := studio(sheet, x, floor_mat)
        var actor := Marcher.new()
        actor.camera = Camera3D.new()
        actor.camera.projection = Camera3D.PROJECTION_ORTHOGONAL
        actor.camera.size = STAGE.y / 100.0
        lane.add_child(actor.camera)
        actor.model = scene.instantiate()
        lane.add_child(actor.model)
        actor.player = actor.model.find_children("*", "AnimationPlayer", true, false)[0]
        actor.player.callback_mode_process = AnimationMixer.ANIMATION_CALLBACK_MODE_PROCESS_MANUAL
        actor.part = actor.model.find_children("*", "MeshInstance3D", true, false)[0]
        actor.rig = actor.part.get_node(actor.part.skeleton)
        var painted := paint.duplicate() as ShaderMaterial
        painted.set_shader_parameter("combat_surface", load("res://shared/textures/combat/" + id + ".png"))
        actor.part.material_override = painted
        actor.part.set_instance_shader_parameter("heraldry", Vector3(.032, .21, .53))
        actor.measure()
        actor.move(0)
        cast.append(actor)
    for tick in 3:
        await process_frame
    for frame in FRAMES:
        for actor in cast:
            actor.move(frame)
        await RenderingServer.frame_post_draw
        var path := destination.path_join("frame%04d.jpg" % (start + frame))
        if sheet.get_texture().get_image().save_jpg(path, .96) != OK:
            push_error("Could not write " + path)
            return false
    sheet.free()
    print("Rendered page ", page + 1, " ", ids)
    return true


func render():
    var args := OS.get_cmdline_user_args()
    if args.size() < 1 or args.size() > 2 or (args.size() == 2 and (args[1].to_int() < 1 or args[1].to_int() > PAGES)):
        push_error("Pass an output directory and optionally a page from 1 to %d" % PAGES)
        quit(1)
        return
    var file := FileAccess.open(get_script().resource_path.get_base_dir().path_join("../../src/Core/data/creatures.csv"), FileAccess.READ)
    var groups := {}
    var count := 0
    for group in GROUPS:
        groups[group] = []
    while not file.eof_reached():
        var row := file.get_csv_line()
        if row.size() > 1 and groups.has(row[0].get_slice(".", 0)):
            groups[row[0].get_slice(".", 0)].append(row[0])
            count += 1
    var sheets := []
    for group in GROUPS:
        var ids: Array = groups[group]
        for offset in range(0, ids.size(), 3):
            sheets.append(ids.slice(offset, offset + 3))
    if sheets.size() != PAGES or count != 189:
        push_error("Expected %d pages covering all 189 creatures" % PAGES)
        quit(1)
        return
    var paint := ShaderMaterial.new()
    paint.shader = load("res://shared/shaders/battle_creature.gdshader")
    paint.set_shader_parameter("creature_livery", load("res://shared/textures/creature_livery.png"))
    paint.set_shader_parameter("creature_panels", load("res://shared/textures/creature_panels.png"))
    var floor_mat := ShaderMaterial.new()
    floor_mat.shader = Shader.new()
    floor_mat.shader.code = FLOOR
    var first := args[1].to_int() - 1 if args.size() == 2 else 0
    var pages := 1 if args.size() == 2 else sheets.size()
    for i in pages:
        var page := first + i
        if not await record_page(sheets[page], page, i * FRAMES, args[0], paint, floor_mat):
            quit(1)
            return
    print("Rendered ", pages * FRAMES, " frames at ", FPS, " fps")
    quit()
