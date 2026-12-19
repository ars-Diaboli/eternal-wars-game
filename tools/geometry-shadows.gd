# Offline Forward+ comparison on the live geometry grove. No changes to the game or imports.
extends SceneTree

const TRAVEL := Vector3(31.0, 14.43074, 22.91041)
const ROCK := Vector2(28.5, 19.5) # Centre of the 2 × 2 placement at (28, 19) in all three views.
var folder: String
var size: Vector2i
var tier: String
var timing: String
var camera: Camera3D
var sun: DirectionalLight3D
var rocks: Array[MultiMeshInstance3D] = []
var proxies: Dictionary[MultiMeshInstance3D, MultiMeshInstance3D] = {}
var contact: Vector3
var bounds: AABB
var levels := PackedInt32Array()
var failed := false

func _initialize():
    for arg in OS.get_cmdline_user_args():
        var value := arg.get_slice("=", 1)
        match arg.get_slice("=", 0):
            "--geometry-dir": folder = value
            "--geometry-tier": tier = value
            "--geometry-size": size = Vector2i(int(value.get_slice("x", 0)), int(value.get_slice("x", 1)))
            "--geometry-timing": timing = value
    check(DirAccess.dir_exists_absolute(folder) and size.x > 0 and size.y > 0 and timing in ["", "stock", "candidate"],
        "Expected an output directory, render size and optional stock or candidate timing mode")
    check(RenderingServer.get_current_rendering_method() == "forward_plus" and
        Engine.get_version_info().hash.begins_with("6b1d9928d"), "Recheck the Forward+ instance multiplier on this Godot build")
    if failed:
        quit(1)
        return
    root.gui_disable_input = true
    root.unfocusable = true
    root.content_scale_size = size
    root.content_scale_aspect = Window.CONTENT_SCALE_ASPECT_KEEP
    root.content_scale_mode = Window.CONTENT_SCALE_MODE_VIEWPORT
    RenderingServer.viewport_set_measure_render_time(root.get_viewport_rid(), not timing.is_empty())
    change_scene_to_file.call_deferred("res://Main.tscn")
    run()

func check(ok: bool, message: String):
    if not ok:
        failed = true
        push_error(message)

func run():
    for frame in 28:
        await RenderingServer.frame_post_draw
    camera = root.get_camera_3d()
    sun = root.get_node_or_null("Main/Game/Sun") as DirectionalLight3D
    if not camera or not sun or not root.has_node("Main/Game/World/Level0/Objects"):
        push_error("Geometry grove did not load")
        quit(1)
        return
    if not timing.is_empty():
        for frame in 2400:
            if Vector2(camera.position.x, camera.position.z).distance_to(Vector2(TRAVEL.x, TRAVEL.z)) < 0.001:
                break
            await RenderingServer.frame_post_draw
    camera.set_process(false)
    camera.global_position.y = TRAVEL.y
    root.size_changed.emit()
    await RenderingServer.frame_post_draw
    await RenderingServer.frame_post_draw
    check(camera.global_position.distance_to(TRAVEL) < 0.001 and is_equal_approx(camera.fov, 75.0)
        and camera.global_basis.z.distance_to(Vector3(0, 0.901921, 0.4319)) < 0.001, "Expected travel camera")
    check(Vector2i(root.get_texture().get_size()) == size and root.mesh_lod_threshold > 0
        and is_equal_approx(root.scaling_3d_scale, 0.75 if tier == "Low" else 1.0), "Unexpected viewport")
    check(sun.shadow_enabled and sun.is_visible_in_tree() and is_equal_approx(sun.directional_shadow_max_distance,
        60.0 if tier == "Low" else 32.0), "Unexpected map shadow range")
    collect()
    if not failed:
        if not timing.is_empty():
            await profile()
        else:
            paused = true
            # Pause active shader time as well as gameplay during mask comparisons.
            Engine.time_scale = 0.0
            await RenderingServer.frame_post_draw
            await isolate()
            await capture()
            Engine.time_scale = 1.0
            paused = false
    for node in proxies:
        node.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_ON
        proxies[node].free()
    proxies.clear()
    rocks.clear()
    if failed:
        quit(1)
    else:
        root.close_requested.emit()

func collect():
    var objects := root.get_node("Main/Game/World/Level0/Objects")
    for node in objects.find_children("*", "MultiMeshInstance3D", true, false):
        if not node.is_visible_in_tree() or not node.multimesh or not node.multimesh.mesh:
            continue
        var mesh := node.multimesh.mesh as ArrayMesh
        if not mesh or not mesh.resource_name.begins_with("scenery_rock_large_rock_"):
            continue
        var multi: MultiMesh = node.multimesh
        check(mesh.has_meta("scenery_lod_bias") and mesh.get_surface_count() == 1 and mesh.shadow_mesh != null
            and mesh.surface_get_primitive_type(0) == Mesh.PRIMITIVE_TRIANGLES and not node.material_overlay
            and node.transparency == 0.0 and node.cast_shadow == GeometryInstance3D.SHADOW_CASTING_SETTING_ON
            and multi.visible_instance_count > 0, "Expected the reviewed single-surface opaque rock")
        var surface: Dictionary = mesh.get("_surfaces")[0]
        var lods: Array = surface.get("lods", [])
        if lods.size() != 4 or surface.index_count <= 0:
            check(false, "Expected the two reviewed rock index buffers")
            return
        var stride: int = surface.index_data.size() / surface.index_count
        var choices := PackedInt32Array([surface.index_count / 3, lods[1].size() / (3 * stride), lods[3].size() / (3 * stride)])
        check(levels.is_empty() or levels == choices, "Rock batches have different index buffers")
        levels = choices
        rocks.append(node)
        for i in multi.visible_instance_count:
            var place: Transform3D = node.global_transform * multi.get_instance_transform(i)
            if Vector2(place.origin.x, place.origin.z).distance_to(ROCK) < 0.1:
                contact = place.origin
                bounds = place * mesh.get_aabb()
    check(bounds.has_volume() and not rocks.is_empty(), "Missing fixture rock")
    if timing == "stock":
        return
    for node in rocks:
        # A separate draw instance shares the exact fitted bounds, authored shadow indices
        # and live transform buffer. Only its local LOD bias differs from the original.
        var caster := MultiMeshInstance3D.new()
        caster.visible = false
        caster.multimesh = node.multimesh
        caster.layers = node.layers
        caster.material_override = node.material_override
        caster.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_SHADOWS_ONLY
        caster.lod_bias = 0.0001
        node.add_child(caster)
        proxies[node] = caster

func select_mode(node: MultiMeshInstance3D, mode: String):
    node.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_ON if mode == "stock" else GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
    proxies[node].visible = mode == "candidate"

func counts() -> Vector4i:
    return Vector4i(
        root.get_render_info(Viewport.RENDER_INFO_TYPE_VISIBLE, Viewport.RENDER_INFO_PRIMITIVES_IN_FRAME),
        root.get_render_info(Viewport.RENDER_INFO_TYPE_VISIBLE, Viewport.RENDER_INFO_DRAW_CALLS_IN_FRAME),
        root.get_render_info(Viewport.RENDER_INFO_TYPE_SHADOW, Viewport.RENDER_INFO_PRIMITIVES_IN_FRAME),
        root.get_render_info(Viewport.RENDER_INFO_TYPE_SHADOW, Viewport.RENDER_INFO_DRAW_CALLS_IN_FRAME))

func isolate():
    var file := FileAccess.open(folder.path_join("counts.csv"), FileAccess.WRITE)
    file.store_csv_line(["batch", "copies", "visible_triangles", "visible_draws", "stock_triangles", "candidate_triangles", "shadow_draws", "lod2_triangles"])
    var intact := counts()
    # Keep the original LOD history by hiding on the server. All children start hidden.
    for node in rocks:
        RenderingServer.instance_set_visible(node.get_instance(), false)
    await RenderingServer.frame_post_draw
    var blank := counts()
    var total := Vector4i.ZERO
    for i in rocks.size():
        var node := rocks[i]
        var copies := node.multimesh.visible_instance_count
        RenderingServer.instance_set_visible(node.get_instance(), true)
        await RenderingServer.frame_post_draw
        var stock := counts() - blank
        total += stock
        select_mode(node, "candidate")
        await RenderingServer.frame_post_draw
        var trial := counts() - blank
        select_mode(node, "off")
        await RenderingServer.frame_post_draw
        var off := counts() - blank
        check(stock.y == 1 and stock.x in levels and stock.w > 0 and stock.z == stock.x * stock.w, "Unexpected rock draw")
        check(off == Vector4i(stock.x, 1, 0, 0), "Disabling casting changed the visible draw or left a shadow")
        check(trial == Vector4i(stock.x, 1, levels[2] * stock.w, stock.w), "Missing, duplicate or wrong-level shadow draw")
        # Godot 4.8 Forward+ reports one copy when LOD indices are active, including shadows.
        file.store_csv_line([str(i + 1), str(copies), str(stock.x * copies), str(stock.y),
            str(stock.z * copies), str(trial.z * copies), str(stock.w), str(levels[2])])
        select_mode(node, "stock")
        RenderingServer.instance_set_visible(node.get_instance(), false)
    file.close()
    for node in rocks:
        RenderingServer.instance_set_visible(node.get_instance(), true)
    await RenderingServer.frame_post_draw
    check(intact - blank == total and intact == counts(), "Restored grove differs from isolated draws")

func capture():
    var file := FileAccess.open(folder.path_join("contacts.csv"), FileAccess.WRITE)
    file.store_csv_line(["pose", "depth", "split", "stock_pixels", "candidate_pixels", "lost", "gained", "outside_1px", "max_delta"])
    var initial_sun := sun.rotation_degrees
    var initial_range := sun.directional_shadow_max_distance
    var initial_camera := camera.global_transform
    for pose in ["travel", "dusk", "near-split", "split", "far-split", "close"]:
        # Hold the travel lens and pitch across the split, then use the game's 6 m tilt.
        if pose == "dusk":
            sun.rotation_degrees = Vector3(-24, 35, 0) # Day 7 direction (WeekLight)
        if pose == "close" and tier != "Low":
            sun.directional_shadow_max_distance = 24.0
        var fraction := sun.directional_shadow_split_1 if tier == "Low" else sun.directional_shadow_split_3
        var split := lerpf(camera.near, minf(camera.far, sun.directional_shadow_max_distance), fraction)
        if pose in ["near-split", "split", "far-split"]:
            var offset := -0.25 if pose == "near-split" else (0.25 if pose == "far-split" else 0.0)
            camera.global_position = contact + initial_camera.basis.z * (split + offset)
        elif pose == "close":
            camera.global_rotation_degrees = Vector3(-60, 0, 0)
            camera.global_position = contact + camera.global_basis.z * 6.0
        root.size_changed.emit()
        for frame in 4:
            await RenderingServer.frame_post_draw
        var region := crop()
        var frames: Array[Image] = []
        var totals: Array[Vector4i] = []
        for mode in ["stock", "candidate", "off", "stock"]:
            for node in rocks:
                select_mode(node, mode)
            await RenderingServer.frame_post_draw
            await RenderingServer.frame_post_draw
            totals.append(counts())
            var image := root.get_texture().get_image()
            frames.append(image.get_region(region))
            if frames.size() < 4:
                var name: String = folder.path_join(pose + "-" + mode)
                check(frames.back().save_png(name + ".png") == OK, "Could not write rock crop")
                if pose == "travel":
                    check(image.save_png(name + "-full.png") == OK, "Could not write travel frame")
        var stock := totals[0] - totals[2]
        check(totals[0] == totals[3] and stock.x == 0 and stock.y == 0 and stock.w > 0
            and totals[1] - totals[2] == Vector4i(0, 0, levels[2] * stock.w, stock.w), "Shadow pass mismatch at " + pose)
        var row := PackedStringArray([pose, str(-camera.to_local(contact).z), str(split)])
        row.append_array(compare(frames))
        file.store_csv_line(row)
    file.close()
    sun.rotation_degrees = initial_sun
    sun.directional_shadow_max_distance = initial_range
    camera.global_transform = initial_camera
    root.size_changed.emit()

func crop() -> Rect2i:
    var rect := Rect2(camera.unproject_position(contact), Vector2.ZERO)
    var ray := -sun.global_basis.z
    for i in 8:
        var corner := bounds.get_endpoint(i)
        rect = rect.expand(camera.unproject_position(corner))
        var shadow := corner + ray * maxf(0.0, (corner.y - contact.y) / -ray.y)
        rect = rect.expand(camera.unproject_position(shadow))
    var clip := Rect2i(rect.grow(16))
    check(Rect2i(Vector2i.ZERO, size).encloses(clip), "Rock outside frame")
    return clip

# The no-cast view separates the rock's contribution from other shadows and material colour.
# Suppress unstable pixels if the repeated stock image also changed. Measure both directions.
func compare(frames: Array[Image]) -> PackedStringArray:
    var extent := frames[0].get_size()
    var a := BitMap.new()
    var b := BitMap.new()
    a.create(extent)
    b.create(extent)
    var lost := 0
    var gained := 0
    var peak := 0
    for y in extent.y:
        for x in extent.x:
            var original := frames[0].get_pixel(x, y).get_luminance()
            var candidate := frames[1].get_pixel(x, y).get_luminance()
            var lit := frames[2].get_pixel(x, y).get_luminance()
            if absf(original - frames[3].get_pixel(x, y).get_luminance()) > 2.0 / 255.0:
                continue
            peak = maxi(peak, roundi(absf(original - candidate) * 255))
            var before := lit - original >= 8.0 / 255.0
            var after := lit - candidate >= 8.0 / 255.0
            a.set_bit(x, y, before)
            b.set_bit(x, y, after)
            if before and not after:
                lost += 1
            elif after and not before:
                gained += 1
    var outside := 0
    for y in range(1, extent.y - 1):
        for x in range(1, extent.x - 1):
            if a.get_bit(x, y) != b.get_bit(x, y):
                var other := b if a.get_bit(x, y) else a
                if not (other.get_bit(x - 1, y) or other.get_bit(x + 1, y) or other.get_bit(x, y - 1) or other.get_bit(x, y + 1)):
                    outside += 1
    check(a.get_true_bit_count() > 0 and b.get_true_bit_count() > 0, "No measurable rock shadow")
    return PackedStringArray([str(a.get_true_bit_count()), str(b.get_true_bit_count()), str(lost), str(gained), str(outside), str(peak)])

func profile():
    if timing == "candidate":
        for node in rocks:
            select_mode(node, timing)
    var viewport := root.get_viewport_rid()
    var rows := []
    for frame in 120:
        await RenderingServer.frame_post_draw
    var previous := Time.get_ticks_usec()
    for frame in 240:
        await RenderingServer.frame_post_draw
        var now := Time.get_ticks_usec()
        var cpu := RenderingServer.viewport_get_measured_render_time_cpu(viewport) + RenderingServer.get_frame_setup_time_cpu()
        var gpu := RenderingServer.viewport_get_measured_render_time_gpu(viewport)
        rows.append([str((now - previous) / 1000.0), str(cpu), str(gpu),
            str(RenderingServer.get_rendering_info(RenderingServer.RENDERING_INFO_VIDEO_MEM_USED)),
            str(RenderingServer.get_rendering_info(RenderingServer.RENDERING_INFO_TOTAL_DRAW_CALLS_IN_FRAME)),
            str(RenderingServer.get_rendering_info(RenderingServer.RENDERING_INFO_TOTAL_PRIMITIVES_IN_FRAME))])
        previous = now
    check(camera.global_position.distance_to(TRAVEL) < 0.001, "Timing camera moved")
    var file := FileAccess.open(folder.path_join("times.csv"), FileAccess.WRITE)
    file.store_csv_line(["frame_ms", "cpu_ms", "gpu_ms", "video_bytes", "draws", "raw_primitives"])
    for row in rows:
        file.store_csv_line(row)
    file.close()
