# Run from Game after importing. Check the catalogue, then render five views and an attack.
extends SceneTree

const GUARD_CAP := 10000
const COMBAT_CAPS := {"Small": 300000, "Medium": 400000, "Large": 500000}
const CELL := Vector2i(380, 404)
const HEIGHT := 2.12
var palettes := {}
var busts := false
var hands := false
var equipment := false

func _initialize():
    var source := FileAccess.open(get_script().resource_path.get_base_dir().path_join("panels.csv"), FileAccess.READ)
    source.get_csv_line()
    while not source.eof_reached():
        var row := source.get_csv_line()
        if row.size() == 6:
            var slot := int(row[0])
            if slot < 36 or (slot >= 56 and slot < 115) or (slot >= 120 and slot < 214):
                palettes[row[1]] = slot
    call_deferred("render")

func check(model: Node3D, id: String, limit: int, ranged: bool) -> bool:
    var parts := model.find_children("*", "MeshInstance3D", true, false)
    if parts.size() != 1:
        return false
    var part: MeshInstance3D = parts[0]
    var rig := part.get_node_or_null(part.skeleton) as Skeleton3D
    if not rig or not part.skin or part.mesh.get_surface_count() != 1:
        return false
    var count := rig.get_bone_count()
    if rig.find_bone("Body_C") != 0 or count < 4 or part.skin.get_bind_count() != count:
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
    var arrays := mesh.surface_get_arrays(0)
    for attribute in [Mesh.ARRAY_BONES, Mesh.ARRAY_WEIGHTS, Mesh.ARRAY_COLOR, Mesh.ARRAY_TEX_UV, Mesh.ARRAY_TEX_UV2]:
        if not arrays[attribute]:
            return false
    if triangles <= 0 or triangles > limit:
        return false
    # A mixed finish would interpolate through other materials on the way
    # across a face. Check the attributes as Godot imported them.
    var paint: PackedVector2Array = arrays[Mesh.ARRAY_TEX_UV]
    var indices: PackedInt32Array = arrays[Mesh.ARRAY_INDEX]
    if not palettes.has(id):
        return false
    var slot: int = palettes[id]
    for uv in paint:
        if not uv.is_finite() or absf(uv.y) <= 1.0 or absf(uv.y) >= 5.0:
            return false
        var offset := (155 if uv.x < 0 else 116) if uv.y > 0 else (55 if uv.x < 0 else -4)
        if floori((absf(uv.x)+.5)/32.) + offset != slot:
            return false
        if abs(roundi(uv.x)) % 32 > (22 if id.begins_with("haven.") else 19):
            return false
    for i in range(0, indices.size(), 3):
        var field := roundi(paint[indices[i]].x)
        if field != roundi(paint[indices[i+1]].x) or field != roundi(paint[indices[i+2]].x):
            return false
    var players := model.find_children("*", "AnimationPlayer", true, false)
    if players.size() != 1:
        return false
    var player: AnimationPlayer = players[0]
    var clips := ["idle", "travel", "strike", "hit", "defeat"]
    if ranged:
        if not id.begins_with("haven.") and not range(count).any(func(i): return rig.get_bone_name(i).ends_with("_muzzle")):
            return false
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


# Project the actual posed vertices. Long weapons, tall crowns and extended wings
# otherwise spill into neighbouring cells, especially during the contact frame.
func fit(model: Node3D, camera: Camera3D, center: Vector2):
    var part: MeshInstance3D = model.find_children("*", "MeshInstance3D", true, false)[0]
    var rig: Skeleton3D = part.get_node(part.skeleton)
    var arrays := part.mesh.surface_get_arrays(0)
    var points: PackedVector3Array = arrays[Mesh.ARRAY_VERTEX]
    var bones: PackedInt32Array = arrays[Mesh.ARRAY_BONES]
    var weights: PackedFloat32Array = arrays[Mesh.ARRAY_WEIGHTS]
    var transforms: Array[Transform3D] = []
    var skull := -1
    if busts and not equipment:
        # Use the central head of a hydra and the near head of a twin dragon.
        for joint in ["Skull_C", "Skull_C_elf", "Skull_C_0", "Skull_R", "Ram_C", "Bite_C", "Gaze_C"]:
            skull = rig.find_bone(joint)
            if skull >= 0:
                break
    var head_bind := -1
    for i in part.skin.get_bind_count():
        var bind := part.skin.get_bind_bone(i)
        if bind == -1:
            bind = rig.find_bone(part.skin.get_bind_name(i))
        if bind == skull:
            head_bind = i
        transforms.append(rig.get_bone_global_pose(bind) * part.skin.get_bind_pose(i))
    var view := camera.basis.inverse() * model.basis.orthonormalized()
    var bounds := Rect2()
    var head := Rect2()
    var found := false
    for i in points.size():
        var p := Vector3.ZERO
        var on_head := false
        for j in range(4*i, 4*i+4):
            if weights[j] > 0:
                p += (transforms[bones[j]] * points[i]) * weights[j]
                if bones[j] == head_bind and weights[j] >= .5:
                    on_head = true
        p = view * p
        var q := Vector2(p.x, p.y)
        bounds = Rect2(q, Vector2.ZERO) if i == 0 else bounds.expand(q)
        if on_head:
            head = head.expand(q) if found else Rect2(q, Vector2.ZERO)
            found = true
    if found and head.has_area():
        var span := maxf(head.size.x,head.size.y)
        bounds = Rect2(head.get_center()-Vector2(.84,.98)*span,Vector2(1.68,1.66)*span)
    if hands:
        # A weapon can share the hand's weights. Frame the moving pivot instead
        # of its bounding box, using the common Body_C height to recover scale.
        for name in ["Grip_R", "Sword_R", "Grip_R_low", "Sword_R_low", "Joust_C", "Couch_C",
                "Toe_R", "Talon_R", "Toe_R_0", "Lance_R", "Elbow_R", "Fist_R", "Fist_C",
                "Cast_R", "Cast_C", "Prayer_R", "Prayer_C", "Throw_R", "Sword_C", "Nock_C",
                "Polearm_C", "Relic_C", "Hock_R_fore", "Hock_R_0", "Hock_R", "Hoof_R", "Wrist_R"]:
            var wrist := rig.find_bone(name)
            if wrist < 0:
                continue
            var position := rig.get_bone_global_pose(wrist).origin
            var span := rig.get_bone_global_rest(0).origin.y
            var width := span * (1.22 if name.begins_with("Toe") else .89)
            if name in ["Elbow_R", "Fist_R", "Fist_C", "Cast_R", "Cast_C", "Prayer_R", "Prayer_C",
                    "Throw_R", "Hock_R_fore", "Hock_R_0", "Hock_R", "Wrist_R"]:
                # Some rigs carry the entire arm on a single pivot. Locate
                # its distal end in the current pose, excluding long props.
                var total := 0.
                var offset := Vector3.ZERO
                var joint := -1
                for i in part.skin.get_bind_count():
                    if part.skin.get_bind_name(i) == name or part.skin.get_bind_bone(i) == wrist:
                        joint = i
                        break
                for i in points.size():
                    if bones[4*i] != joint:
                        continue
                    var delta := transforms[joint] * points[i] - position
                    var reach := delta.length() / span
                    if reach > 1.95:
                        continue
                    var influence := reach * reach
                    offset += influence * delta
                    total += influence
                if total > 0.:
                    position += offset / total
                width = span * 1.46
            var point := view * position
            bounds = Rect2(Vector2(point.x, point.y) - Vector2.ONE * width * .5, Vector2.ONE * width)
            break
    if equipment:
        # A constant bind-space window keeps clothing at the same scale before
        # and after a sculpt, even when the weapon extends past the figure.
        var battle_unit := rig.get_bone_global_rest(0).origin.y / .39
        var rider := rig.find_bone("Rider_C")
        var neck := rig.find_bone("Neck_C")
        # Follow a lunge or leap without zooming out to fit the full weapon.
        var focus := rig.get_bone_global_pose(0) * (Vector3(.045, .287, 0.) * battle_unit)
        var span := .86 * battle_unit
        if rider >= 0:
            focus = rig.get_bone_global_pose(rider).origin + Vector3(.045, .16, 0.) * battle_unit
            span = .72 * battle_unit
        elif neck >= 0 and rig.find_bone("Haunch_L") >= 0:
            focus = rig.get_bone_global_pose(neck) * (Vector3(.055, .09, 0.) * battle_unit)
        var point := view * focus
        bounds = Rect2(Vector2(point.x, point.y) - Vector2.ONE * span * .5, Vector2.ONE * span)
    var scale_factor := minf(1.75 / bounds.size.x, 1.65 / bounds.size.y)
    model.scale = Vector3.ONE * scale_factor
    var offset := center - bounds.get_center() * scale_factor
    model.position = camera.basis * Vector3(offset.x, offset.y + .1, 0)

func render():
    var args := OS.get_cmdline_user_args()
    hands = args.has("--hands")
    if hands:
        args.remove_at(args.find("--hands"))
    busts = args.has("--busts")
    if busts:
        args.remove_at(args.find("--busts"))
    equipment = args.has("--equipment")
    if equipment:
        args.remove_at(args.find("--equipment"))
    busts = busts or hands or equipment
    var tiers := ["", "detail/"]
    for flag in ["--guards", "--combat"]:
        if args.has(flag):
            tiers = [""] if flag == "--guards" else ["detail/"]
            args.remove_at(args.find(flag))
    if args.has("--studio"):
        args.remove_at(args.find("--studio"))
    var file := FileAccess.open(get_script().resource_path.get_base_dir().path_join("../../src/Core/data/creatures.csv"), FileAccess.READ)
    if not file:
        push_error("Could not read the creature catalogue")
        quit(1)
        return
    var groups := {}
    var header := file.get_csv_line()
    while not file.eof_reached():
        var row := file.get_csv_line()
        if row.size() < header.size():
            continue
        var faction = row[0].get_slice(".", 0)
        if args.size() > 1 and not args.has(faction):
            continue
        if not groups.has(faction):
            groups[faction] = {}
        groups[faction][row[0]] = [row[1], row[header.find("size")], int(row[header.find("shots")]) > 0]
    var count := 0
    for faction in groups:
        var group: Dictionary = groups[faction]
        for tier in tiers:
            var actors := []
            for id in group:
                var scene = load("res://shared/scenes/battle/" + tier + id.replace(".", "/") + ".glb")
                if not scene:
                    quit(1)
                    return
                var model: Node3D = scene.instantiate()
                root.add_child(model)
                if tier:
                    var texture := load("res://shared/textures/combat/" + id + ".png") as Texture2D
                    if not texture or texture.get_size() != Vector2(2048, 2048):
                        push_error("Missing 2K combat texture for " + id)
                        quit(1)
                        return
                    model.set_meta("combat_surface", texture)
                var limit := int(COMBAT_CAPS[group[id][1]]) if tier else GUARD_CAP
                if not check(model, id, limit, group[id][2]):
                    push_error("Skin or clip check failed for " + tier + id)
                    quit(1)
                    return
                actors.append(model)
            var prefix := "guard-" if not tier else ""
            if args.is_empty():
                for actor in actors:
                    actor.free()
            elif not await gallery(actors, group.values(), args[0].path_join(prefix + faction + "-")):
                quit(1)
                return
        count += group.size()
    print("Validated ", count, " creatures across ", tiers.size(), " mesh tier(s)")
    quit(0 if count > 0 and (args.size() > 1 or count == 189) else 1)

func gallery(actors: Array, info: Array, destination: String) -> bool:
    var zoom := 3 if OS.get_cmdline_user_args().has("--studio") else 1
    var columns := 3 if actors.size() == 9 else 6
    var rows := ceili(float(actors.size()) / columns)
    var sheet := SubViewport.new()
    var grid := Vector2i(columns, rows)
    sheet.size = CELL * zoom if busts else CELL * grid * zoom
    sheet.msaa_3d = Viewport.MSAA_4X
    if zoom > 1:
        sheet.mesh_lod_threshold = 0.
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
    camera.size = HEIGHT if busts else rows * HEIGHT
    sheet.add_child(camera)
    camera.position = Vector3(10, 1.8, 8)
    camera.look_at(Vector3.ZERO)
    for settings in [[-49, 22, .94, "fff4e3"], [-26, -142, 1.8, "cfdefe"]]:
        var light := DirectionalLight3D.new()
        light.rotation_degrees = Vector3(settings[0], settings[1], 0)
        light.light_energy = settings[2]
        light.light_color = Color(settings[3])
        sheet.add_child(light)
    var mat := ShaderMaterial.new()
    mat.shader = load("res://shared/shaders/battle_creature.gdshader")
    if not actors[0].has_meta("combat_surface"):
        var atlas := load("res://shared/textures/guard_surfaces.png") as Texture2D
        if not atlas or atlas.get_size() != Vector2(2048, 1792):
            push_error("Missing adventure guard material atlas")
            return false
        mat.set_shader_parameter("combat_surface", atlas)
    mat.set_shader_parameter("creature_livery", load("res://shared/textures/creature_livery.png"))
    mat.set_shader_parameter("creature_panels", load("res://shared/textures/creature_panels.png"))
    var labels: Array[Label] = []
    for i in actors.size():
        var model: Node3D = actors[i]
        model.reparent(sheet)
        var part: MeshInstance3D = model.find_children("*", "MeshInstance3D", true, false)[0]
        if model.has_meta("combat_surface"):
            var painted := mat.duplicate() as ShaderMaterial
            painted.set_shader_parameter("combat_surface", model.get_meta("combat_surface"))
            part.material_override = painted
        else:
            part.material_override = mat
        part.set_instance_shader_parameter("heraldry", Vector3(.032, .21, .53))
        var label := Label.new()
        label.text = info[i][0]
        label.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
        label.add_theme_font_size_override("font_size", 25 * zoom)
        label.add_theme_color_override("font_color", Color("f5d490") if i%2 else Color("dde5ef"))
        sheet.add_child(label)
        if busts:
            labels.append(label)
            label.visible = false
            model.visible = false
            label.add_theme_color_override("font_outline_color", Color("10161f"))
            label.add_theme_constant_override("outline_size", 5 * zoom)
        label.size = Vector2(CELL.x, 40) * zoom
        var cell_index := 0 if busts else i
        label.position = Vector2(cell_index%columns*CELL.x, (cell_index/columns+1)*CELL.y-49) * zoom
    var modes := ["standing", "front", "side", "rear", "reverse", "action"]
    var front := -rad_to_deg(atan2(camera.position.z, camera.position.x))
    for mode in modes:
        # A weapon or wing beside a close-up can cover several other faces.
        # Render each head alone, then assemble the contact sheet.
        var frame: Image
        for i in actors.size():
            var model: Node3D = actors[i]
            var player: AnimationPlayer = model.find_children("*", "AnimationPlayer", true, false)[0]
            var firing: bool = info[i][2]
            var yaw := {"Crusader": -12, "Inquisitor": -28, "Lancer": 9, "Champion": 7, "Seraph": -40,
                        "Radiant Spirit": -32, "Royal Griffin": 7, "Lich": -18, "Arch Lich": -18,
                        "Skeleton": -16, "Skeleton Warrior": -12, "Troglodyte": -16, "Deep Troglodyte": -16,
                          "Minotaur": 12, "Minotaur Guard": 12, "Halfling": -21, "Magog": -18,
                        "Thane": -11, "Thunder Thane": -11, "Lich Dragon": -16,
                        "Cerberus": -13, "Familiar": -13, "Arch Devil": -68,
                        "Hydra": -13, "Chaos Hydra": -13, "Wyvern": -6, "Wyvern Monarch": -6,
                        "Dark Knight": -6, "Spectator": -12, "Beholder": -12,
                        "Druid": -16, "Druid Elder": -16, "Dwarf": -12, "Naga": -22, "Naga Queen": -22,
                        "Dwarf Defender": -12, "Gremlin Master": -12,
                        "Pegasus": 10, "Silver Pegasus": 10, "Faerie Dragon": -11,
                        "Pixie": -14, "Sprite": -14, "Phoenix": -15, "Mage": -8, "Enchantress": -8}
            model.rotation_degrees.y = yaw.get(info[i][0], 10)
            if destination.ends_with("haven-"):
                model.rotation_degrees.y = {"Crusader": 2, "Footman": 5, "Pikeman": 0, "Inquisitor": -17,
                    "Guardian": -9, "Archer": -3, "Marksman": -7, "Monk": -6, "Priest": 5,
                    "Radiant Spirit": -14, "Seraph": -24}.get(info[i][0], model.rotation_degrees.y)
            match mode:
                "front":
                    model.rotation_degrees.y = front
                "side":
                    model.rotation_degrees.y = front + 90
                "rear":
                    model.rotation_degrees.y = front + 180
                "action":
                    model.rotation_degrees.y = 7
                    player.play("shot" if firing else "strike")
                    player.seek(.12 if firing else .24, true)
                    player.pause()
                "reverse":
                    player.play("idle")
                    player.seek(.0, true)
                    player.pause()
                    model.rotation_degrees.y = front + 221
            var center := Vector2((i%columns-(columns-1)*.5)*CELL.x/CELL.y, (rows-1)*.5-i/columns)
            fit(model, camera, Vector2.ZERO if busts else center * HEIGHT)
            if busts:
                model.visible = true
                labels[i].visible = true
                await process_frame
                await RenderingServer.frame_post_draw
                var cell := sheet.get_texture().get_image()
                if not frame:
                    frame = Image.create_empty(sheet.size.x*columns, sheet.size.y*rows, false, cell.get_format())
                frame.blit_rect(cell, Rect2i(Vector2i.ZERO, sheet.size), Vector2i(i%columns,i/columns)*sheet.size)
                labels[i].visible = false
                model.visible = false
        if not busts:
            for tick in 3:
                await process_frame
            await RenderingServer.frame_post_draw
            frame = sheet.get_texture().get_image()
        if frame.save_png(destination + mode + ".png") != OK:
            return false
    sheet.free()
    return true
