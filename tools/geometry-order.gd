# One-process, live grove comparison of reordered pilot LOD indices.
extends SceneTree

const PILOTS := [
    "obstacle_pine_gate", "obstacle_spruce_bowl", "obstacle_stormfall", "obstacle_tumble_snare",
    "obstacle_rust_window", "scenery_landmark_sootthorn_brake", "scenery_landmark_heather_court", "scenery_rock_large_rock"
]
const CENTER := Vector3(31, 0, 16)
const TRAVEL := Vector3(31.0, 14.43074, 22.91041)
var folder: String
var levels: String
var source_dir: String
var size: Vector2i
var tier: String
var timing := false
var thin_first := false
var camera: Camera3D
var live: Dictionary[MultiMesh, ArrayMesh] = {}
var stock: Dictionary[ArrayMesh, ArrayMesh] = {}
var candidate: Dictionary[ArrayMesh, ArrayMesh] = {}
var copies := 0
var changed := 0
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
            "--levels": levels = value
            "--source":
                source_dir = value
                check(not source_dir.is_empty() and DirAccess.dir_exists_absolute(source_dir), "Missing stock LOD directory")
    check(DirAccess.dir_exists_absolute(levels), "Missing candidate LOD directory")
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
    var objects := root.get_node_or_null("Main/Game/World/Level0/Objects")
    if not camera or not objects:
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
    if not failed:
        collect(objects)
    if not failed:
        if timing:
            await position_camera(16)
            var order := ["candidate", "stock"] if thin_first else ["stock", "candidate"]
            for mode in order:
                select_mode(mode)
                await profile(16, mode)
        else:
            paused = true
            Engine.time_scale = 0.0
            await capture()
            Engine.time_scale = 1.0
            paused = false
        for multi in live:
            multi.mesh = live[multi]
    live.clear()
    stock.clear()
    candidate.clear()
    if failed:
        quit(1)
    else:
        root.close_requested.emit()

# The grove can include unnamed mirrored copies. Match the packed streams used by
# SceneryLod after undoing the same first-two-index swap as SceneryModels.Winding.
func collect(objects: Node):
    var by_signature := {}
    var originals := {}
    for pilot in PILOTS:
        var path := levels.path_join(pilot + ".res")
        var data := ResourceLoader.load(path, "", ResourceLoader.CACHE_MODE_IGNORE)
        if not data or not data.has_meta("main_signature"):
            check(false, "Missing main signature in " + path)
            return
        var signature: PackedByteArray = data.get_meta("main_signature")
        by_signature[signature.hex_encode()] = data
        if not source_dir.is_empty():
            var path_before := source_dir.path_join(pilot + ".res")
            var before := ResourceLoader.load(path_before, "", ResourceLoader.CACHE_MODE_IGNORE)
            if not before or before.get_meta("main_signature", PackedByteArray()) != signature:
                check(false, "Missing or mismatched stock mesh in " + path_before)
                return
            originals[signature.hex_encode()] = before
    var seen := {}
    for node in objects.find_children("*", "MultiMeshInstance3D", true, false):
        if not node.is_visible_in_tree() or not node.multimesh:
            continue
        var multi: MultiMesh = node.multimesh
        var mesh := multi.mesh as ArrayMesh
        if not mesh or not mesh.has_meta("scenery_lod_bias") or multi.visible_instance_count == 0:
            continue
        var count := multi.visible_instance_count if multi.visible_instance_count >= 0 else multi.instance_count
        var mirror := multi.get_instance_transform(0).basis.determinant() < 0
        for slot in count:
            check((multi.get_instance_transform(slot).basis.determinant() < 0) == mirror, "Mixed winding in one grove batch")
        copies += count
        live[multi] = mesh
        if candidate.has(mesh):
            continue
        var key := fingerprint(mesh, mirror).hex_encode()
        var data: Resource = by_signature.get(key)
        if not data or not mesh.shadow_mesh:
            check(false, "Stale main signature or missing shadow mesh on " + mesh.resource_name)
            return
        seen[key] = true
        var depth := fingerprint(mesh.shadow_mesh, mirror)
        stock[mesh] = mesh if source_dir.is_empty() else variant_mesh(mesh, originals[key], mirror, depth)
        if failed:
            return
        candidate[mesh] = variant_mesh(mesh, data, mirror, depth, stock[mesh])
        if failed:
            return
    check(seen.size() == PILOTS.size(), "Expected all eight live pilots")
    check(changed > 0, "Stock and candidate LOD buffers are identical")
    if failed:
        return
    print("Validated ", seen.size(), " models, ", copies, " placements, ", changed, " changed index buffers")

# Validate each alternative against the live topology. Count only differences
# between the two tested orders, even when the game already ships the candidate.
func variant_mesh(mesh: ArrayMesh, data: Resource, mirror: bool, depth: PackedByteArray, baseline: ArrayMesh = null) -> ArrayMesh:
    if data.get_meta("shadow_signature", PackedByteArray()) != depth:
        check(false, "Stale shadow LOD signature in " + data.resource_path)
        return null
    var main := reordered(mesh, data, "main", mirror, baseline)
    if not main:
        return null
    main.shadow_mesh = reordered(mesh.shadow_mesh, data, "shadow", mirror, baseline.shadow_mesh if baseline else null)
    main.set_meta("scenery_lod_bias", mesh.get_meta("scenery_lod_bias"))
    return main

func fingerprint(mesh: ArrayMesh, mirror: bool) -> PackedByteArray:
    var hash := HashingContext.new()
    hash.start(HashingContext.HASH_SHA256)
    for surface in mesh.get("_surfaces"):
        if surface.index_count <= 0 or surface.index_data.size() != surface.index_count * 2 or surface.index_count % 3:
            check(false, "Expected the pilot's 16-bit triangle indices")
            return PackedByteArray()
        for key in ["vertex_data", "attribute_data", "index_data"]:
            var bytes: PackedByteArray = surface.get(key, PackedByteArray())
            if not bytes.is_empty():
                hash.update(reverse_winding(bytes) if mirror and key == "index_data" else bytes)
    return hash.finish()

func reverse_winding(source: PackedByteArray) -> PackedByteArray:
    var result := source.duplicate()
    for i in range(0, source.size(), 6):
        result.encode_u16(i, source.decode_u16(i + 2))
        result.encode_u16(i + 2, source.decode_u16(i))
    return result

# Losslessly pack each ordered triple. Sorting preserves duplicate counts and winding.
func triangles(bytes: PackedByteArray) -> PackedInt64Array:
    var keys := PackedInt64Array()
    keys.resize(bytes.size() / 6)
    for i in keys.size():
        var at := i * 6
        keys[i] = (bytes.decode_u16(at) << 32) | (bytes.decode_u16(at + 2) << 16) | bytes.decode_u16(at + 4)
    keys.sort()
    return keys

func reordered(source: ArrayMesh, data: Resource, role: String, mirror: bool, baseline: ArrayMesh) -> ArrayMesh:
    var surfaces: Array = source.get("_surfaces")
    var comparison: Array = baseline.get("_surfaces") if baseline else []
    var cuts: Array = data.get_meta(role + "_levels", [])
    if cuts.size() != surfaces.size():
        check(false, "Surface count mismatch " + role)
        return null
    for i in surfaces.size():
        var old: Array = surfaces[i].get("lods", [])
        var next: Array = cuts[i].duplicate()
        if next.size() != old.size():
            check(false, "LOD count mismatch " + role)
            return null
        for j in range(0, next.size(), 2):
            var bytes: PackedByteArray = next[j + 1]
            if next[j] != old[j] or bytes.size() != old[j + 1].size() or bytes.size() % 6:
                check(false, "Changed cut or index count on " + role)
                return null
            if mirror:
                bytes = reverse_winding(bytes)
            if bytes != old[j + 1]:
                if triangles(bytes) != triangles(old[j + 1]):
                    check(false, "Changed triangle topology on " + role)
                    return null
            if baseline and bytes != comparison[i].lods[j + 1]:
                changed += 1
            next[j + 1] = bytes
        if not next.is_empty():
            surfaces[i].lods = next
    var copy := ArrayMesh.new()
    copy.resource_name = source.resource_name
    copy.set("_surfaces", surfaces)
    return copy

func select_mode(mode: String):
    for multi in live:
        var bounds: AABB = multi.custom_aabb
        multi.mesh = stock[live[multi]] if mode == "stock" else candidate[live[multi]]
        check(bounds == multi.custom_aabb, "Pilot bounds changed")

func position_camera(distance: int):
    var tilt := deg_to_rad(30.0 - (distance - 6.0) * 15.0 / 34.0)
    var direction := Vector3(0, cos(tilt), sin(tilt))
    var sun := root.get_node("Main/Game/Sun") as DirectionalLight3D
    sun.directional_shadow_max_distance = 60.0 if tier == "Low" else clampf(distance * 2.0, 24.0, 100.0)
    camera.global_transform = Transform3D(Basis.looking_at(-direction), CENTER + direction * distance)
    root.size_changed.emit()
    for frame in 3:
        await RenderingServer.frame_post_draw

func counts() -> Vector4i:
    return Vector4i(
        root.get_render_info(Viewport.RENDER_INFO_TYPE_VISIBLE, Viewport.RENDER_INFO_PRIMITIVES_IN_FRAME),
        root.get_render_info(Viewport.RENDER_INFO_TYPE_VISIBLE, Viewport.RENDER_INFO_DRAW_CALLS_IN_FRAME),
        root.get_render_info(Viewport.RENDER_INFO_TYPE_SHADOW, Viewport.RENDER_INFO_PRIMITIVES_IN_FRAME),
        root.get_render_info(Viewport.RENDER_INFO_TYPE_SHADOW, Viewport.RENDER_INFO_DRAW_CALLS_IN_FRAME))

func capture():
    var file := FileAccess.open(folder.path_join("counts.csv"), FileAccess.WRITE)
    file.store_csv_line(["distance", "mode", "batches", "copies", "visible_primitives", "visible_draws", "shadow_primitives", "shadow_draws"])
    for distance in [6, 16, 40]:
        await position_camera(distance)
        var baseline := Vector4i.ZERO
        for mode in ["stock", "candidate"]:
            select_mode(mode)
            await RenderingServer.frame_post_draw
            await RenderingServer.frame_post_draw
            var frame := counts()
            if mode == "stock":
                baseline = frame
            check(frame == baseline and frame.x > 0 and frame.z > 0, "Different frame submissions at %d m" % distance)
            file.store_csv_line([str(distance), mode, str(live.size()), str(copies), str(frame.x), str(frame.y), str(frame.z), str(frame.w)])
            var path := folder.path_join("%s-%d.png" % [mode, distance])
            check(root.get_texture().get_image().save_png(path) == OK, "Could not save " + path)
    file.close()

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
