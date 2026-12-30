# Offline live-map ground cover comparison. Run through geometry-density.ps1.
extends SceneTree

const FAMILIES := ["grass", "clutter_bramble_runner", "clutter_daisies", "other"]
const CENTER := Vector3(31, 0, 16)
const TRAVEL := Vector3(31.0, 14.43074, 22.91041)
var folder: String
var size: Vector2i
var tier: String
var timing := false
var thin_first := false
var camera: Camera3D
var groups := {}
var signatures := {}
var counts: FileAccess
var chunks: FileAccess
var failed := false

func _initialize():
    for arg in OS.get_cmdline_user_args():
        var value := arg.get_slice("=", 1)
        match arg.get_slice("=", 0):
            "--geometry-dir": folder = value
            "--geometry-size": size = Vector2i(int(value.get_slice("x", 0)), int(value.get_slice("x", 1)))
            "--geometry-tier": tier = value
            "--geometry-timing": timing = true
            "--thin-first": thin_first = true
    check(DirAccess.dir_exists_absolute(folder) and size.x > 0 and size.y > 0 and tier in ["High", "Medium", "Low"],
        "Expected an output directory, render size and graphics tier")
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
    RenderingServer.viewport_set_measure_render_time(root.get_viewport_rid(), timing)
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
    var clutter := root.get_node_or_null("Main/Game/World/Level0/Clutter")
    if not camera or not clutter:
        push_error("Geometry grove did not load")
        quit(1)
        return
    if timing:
        for frame in 2400:
            if Vector2(camera.position.x, camera.position.z).distance_to(Vector2(TRAVEL.x, TRAVEL.z)) < 0.001:
                break
            await RenderingServer.frame_post_draw
    camera.set_process(false)
    check(Vector2(camera.position.x, camera.position.z).distance_to(Vector2(TRAVEL.x, TRAVEL.z)) < 0.001
        and is_equal_approx(camera.fov, 75.0), "Expected grove travel camera")
    check(Vector2i(root.get_texture().get_size()) == size and root.mesh_lod_threshold > 0
        and is_equal_approx(root.scaling_3d_scale, 0.75 if tier == "Low" else 1.0), "Unexpected viewport")
    for family in FAMILIES:
        groups[family] = []
    for node in clutter.find_children("*", "MultiMeshInstance3D", true, false):
        if not node.multimesh or not node.multimesh.mesh:
            continue
        var family := str(node.get_meta("density_family", "other"))
        check(family in FAMILIES and node.cast_shadow == GeometryInstance3D.SHADOW_CASTING_SETTING_OFF,
            "Unexpected ground-cover family or caster: " + str(node.name))
        if not failed:
            groups[family].append(node)
    check(not groups.grass.is_empty() and not groups.other.is_empty(), "Missing density metadata or unscaled controls")
    if not failed:
        if timing:
            for distance in [16, 24, 28, 32]:
                await position_camera(distance, 0, false)
                await profile_pair(distance)
        else:
            paused = true
            Engine.time_scale = 0.0
            await capture()
            Engine.time_scale = 1.0
            paused = false
    groups.clear()
    if failed:
        quit(1)
    else:
        root.close_requested.emit()

func position_camera(distance: int, pan: float, ortho: bool):
    # Keep the focus used for spatial grouping in sync with this manually posed camera.
    camera.set("Distance", float(distance))
    check(is_equal_approx(camera.get("FocusDistance"), float(distance)), "Incorrect cover focus distance")
    var tilt := deg_to_rad(30.0 - (distance - 6.0) * 15.0 / 34.0)
    var direction := Vector3(0, cos(tilt), sin(tilt))
    if ortho:
        # The last pose emulates the editor. Its camera has no perspective-only map compositor.
        camera.compositor = null
        camera.set_orthogonal(distance * 2.0 * tan(deg_to_rad(37.5)), 0.05, 4000)
        direction = Vector3.UP
    var sun := root.get_node("Main/Game/Sun") as DirectionalLight3D
    sun.directional_shadow_max_distance = 60.0 if tier == "Low" else clampf(distance * 2.0, 24.0, 100.0)
    var basis := Basis.looking_at(-direction, Vector3.FORWARD if ortho else Vector3.UP)
    camera.global_transform = Transform3D(basis, CENTER + Vector3.RIGHT * pan + direction * distance)
    # The input controller is stopped. Refresh the actual batches through their viewport subscription.
    root.size_changed.emit()
    for frame in 3:
        await RenderingServer.frame_post_draw

func capture():
    counts = FileAccess.open(folder.path_join("counts.csv"), FileAccess.WRITE)
    chunks = FileAccess.open(folder.path_join("chunks.csv"), FileAccess.WRITE)
    counts.store_csv_line(["pose", "distance", "pan", "family", "batches", "instances", "visible", "buffer_hash",
        "primitives", "draws", "submitted", "triangles"])
    chunks.store_csv_line(["pose", "family", "chunk", "instances", "visible", "buffer_hash", "prefix_hash"])
    for distance in [6, 16, 20, 24, 28, 32, 40]:
        await sample("out-" + str(distance), distance, 0, true)
    for distance in [32, 28, 24, 20, 16, 6]:
        await sample("in-" + str(distance), distance, 0, false)
    for i in range(1, 17):
        await sample("pan-%02d" % i, 24, mini(i, 16 - i) * 0.5, false)
    await sample("ortho", 24, 0, true)
    counts.close()
    chunks.close()

func digest(bytes: PackedByteArray) -> String:
    var context := HashingContext.new()
    context.start(HashingContext.HASH_SHA256)
    if not bytes.is_empty():
        context.update(bytes)
    return context.finish().hex_encode()

func copies(multi: MultiMesh) -> int:
    return multi.instance_count if multi.visible_instance_count < 0 else multi.visible_instance_count

func sample(pose: String, distance: int, pan: float, measure: bool):
    await position_camera(distance, pan, pose == "ortho")
    var layer := root.get_node("Main/Game/World/Level0/Clutter")
    var close := distance < 12 and pose != "ortho"
    check(layer.get_node("CloseCover").visible == close and layer.get_node("WideCover").visible != close,
        "Wrong ground-cover grouping at " + pose)
    if measure or pose.begins_with("pan-"):
        var image := root.get_texture().get_image()
        if not measure:
            var extent := size.min(Vector2i(960, 540))
            image = image.get_region(Rect2i((size - extent) / 2, extent))
        check(image.save_png(folder.path_join(pose + ".png")) == OK, "Could not save " + pose)
    var submitted := {}
    if measure:
        submitted = await isolate()
    for family in FAMILIES:
        var allocated := 0
        var shown := 0
        var active := 0
        var keys := PackedStringArray()
        for node in groups[family]:
            var multi: MultiMesh = node.multimesh
            var visible := copies(multi)
            var bytes := multi.buffer.to_byte_array()
            # GroundClutterView.Write packs a 3x4 transform and RGBA colour in 16 floats.
            check(bytes.size() == multi.instance_count * 64 and visible >= 0 and visible <= multi.instance_count,
                "Invalid clutter buffer " + str(node.name))
            var signature := digest(bytes)
            check(signatures.get(node.name, signature) == signature, "Buffer changed during camera motion: " + str(node.name))
            signatures[node.name] = signature
            # Flight anchors follow sight and atmosphere settings, outside the two cover layouts.
            if multi.mesh.resource_name == "MeadowFlight":
                check(node.get_parent() == layer and node.visible == (tier != "Low" and visible > 0),
                    "Unexpected meadow flight grouping or visibility: " + str(node.name))
                continue
            if node.is_visible_in_tree():
                active += visible
            check(node.visible == (visible > 0) and node.is_visible_in_tree() == (visible > 0 and node.get_parent().is_visible_in_tree()),
                "Visibility differs from the active prefix: " + str(node.name))
            # Hash both representations, but count logical pieces once using the 16-tile groups.
            if str(node.name).begins_with("CloseClutter"):
                continue
            keys.append(str(node.name, "=", signature))
            allocated += multi.instance_count
            shown += visible
            if family == "other":
                check(visible == multi.instance_count, "Density changed a control: " + str(node.name))
            else:
                chunks.store_csv_line([pose, family, str(node.name), str(multi.instance_count), str(visible),
                    signature, digest(bytes.slice(0, visible * 64))])
        check(active == shown, "Cover partition changed the visible count for " + family + " at " + pose)
        keys.sort()
        var row := PackedStringArray([pose, str(distance), str(pan), family, str(keys.size()), str(allocated),
            str(shown), "|".join(keys).sha256_text()])
        if submitted.has(family):
            var delta: Vector4i = submitted[family]
            row.append_array([str(delta.x), str(delta.y), str(delta.z), str(delta.w)])
        else:
            row.append_array(["", "", "", ""])
        counts.store_csv_line(row)

func counters() -> Vector2i:
    return Vector2i(
        root.get_render_info(Viewport.RENDER_INFO_TYPE_VISIBLE, Viewport.RENDER_INFO_PRIMITIVES_IN_FRAME),
        root.get_render_info(Viewport.RENDER_INFO_TYPE_VISIBLE, Viewport.RENDER_INFO_DRAW_CALLS_IN_FRAME))

# Leave all other decoration untouched. A retained instance may still be range or frustum culled.
func isolate() -> Dictionary:
    var intact := counters()
    var totals := {}
    for family in FAMILIES:
        if family != "other":
            for node in groups[family]:
                if node.is_visible_in_tree():
                    RenderingServer.instance_set_visible(node.get_instance(), false)
    await RenderingServer.frame_post_draw
    var blank := counters()
    var sum := Vector2i.ZERO
    for family in FAMILIES:
        if family == "other":
            continue
        var row := Vector4i.ZERO
        for node in groups[family]:
            if not node.is_visible_in_tree():
                continue
            RenderingServer.instance_set_visible(node.get_instance(), true)
            await RenderingServer.frame_post_draw
            var delta := counters() - blank
            RenderingServer.instance_set_visible(node.get_instance(), false)
            if delta == Vector2i.ZERO:
                continue
            var mesh: ArrayMesh = node.multimesh.mesh
            var count := copies(node.multimesh)
            check(mesh.get_surface_count() == 1 and mesh.surface_get_primitive_type(0) == Mesh.PRIMITIVE_TRIANGLES
                and delta.x > 0 and delta.y == 1 and count > 0, "Unexpected draw: %s %s" % [node.name, delta])
            # Godot 4.8 counts just one MultiMesh copy on the imported-index LOD path.
            var levels: Array = mesh.get("_surfaces")[0].get("lods", [])
            var triangles := delta.x if levels.is_empty() else delta.x * count
            var full := mesh.surface_get_array_index_len(0) / 3 * count
            check(triangles <= full and (not levels.is_empty() or triangles == full), "Unexpected instance multiplier")
            row += Vector4i(delta.x, delta.y, count, triangles)
            sum += delta
        totals[family] = row
    for family in totals:
        for node in groups[family]:
            RenderingServer.instance_set_visible(node.get_instance(), node.is_visible_in_tree())
    await RenderingServer.frame_post_draw
    check(intact - blank == sum and intact == counters(), "Ground-cover draw isolation or restoration failed")
    return totals

# Compare the identical scene in one process. The layer has already picked its
# subset for this lens. Temporarily expose the rest of each buffer for the control.
func profile_pair(distance: int):
    var counts_by_node := {}
    var removed := 0
    for family in FAMILIES:
        if family == "other":
            continue
        for node in groups[family]:
            var count := copies(node.multimesh)
            counts_by_node[node] = count
            removed += node.multimesh.instance_count - count
    check(removed > 0, "Timing view did not select a subset at %d m" % distance)
    if thin_first:
        await profile(distance, "thin")
    for node in counts_by_node:
        node.multimesh.visible_instance_count = node.multimesh.instance_count
        node.visible = true
    await profile(distance, "full")
    for node in counts_by_node:
        check(copies(node.multimesh) == node.multimesh.instance_count and node.visible, "Control changed")
        node.multimesh.visible_instance_count = counts_by_node[node]
        node.visible = counts_by_node[node] > 0
    if not thin_first:
        await profile(distance, "thin")
    for node in counts_by_node:
        check(copies(node.multimesh) == counts_by_node[node] and node.visible == (counts_by_node[node] > 0),
            "Selected count changed during timing")

func profile(distance: int, mode: String):
    var viewport := root.get_viewport_rid()
    var pose := camera.global_transform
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
    check(camera.global_transform.is_equal_approx(pose), "Timing camera moved")
    var file := FileAccess.open(folder.path_join("%s-%d.csv" % [mode, distance]), FileAccess.WRITE)
    file.store_csv_line(["frame_ms", "cpu_ms", "gpu_ms", "video_bytes", "draws", "raw_primitives"])
    for row in rows:
        file.store_csv_line(row)
    file.close()
