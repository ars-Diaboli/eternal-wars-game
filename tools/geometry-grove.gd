# Offline grove measurements. Use geometry-baseline.ps1. Never profile the isolation frames.
extends SceneTree

var folder: String
var target: Vector2i
var tier: String
var timing := false
var camera: Camera3D
var batches: Array[MultiMeshInstance3D] = []
var failed := false
var group_tiles := 32
var split_meshes := PackedStringArray()

func _initialize():
    for arg in OS.get_cmdline_user_args():
        var value := arg.get_slice("=", 1)
        match arg.get_slice("=", 0):
            "--geometry-dir": folder = value
            "--geometry-size": target = Vector2i(int(value.get_slice("x", 0)), int(value.get_slice("x", 1)))
            "--geometry-tier": tier = value
            "--geometry-timing": timing = true
            "--geometry-tiles": group_tiles = int(value)
            "--geometry-meshes": split_meshes = value.split(",", false)
    if not DirAccess.dir_exists_absolute(folder) or target == Vector2i.ZERO or DisplayServer.get_name() == "headless":
        push_error("Use geometry-baseline.ps1 with a renderer")
        quit(1)
        return
    check(RenderingServer.get_current_rendering_method() == "forward_plus" and
        Engine.get_version_info().hash.begins_with("6b1d9928d"), "Recheck the Forward+ instance multiplier on this Godot build")
    # This map launches directly. Live keystrokes or clicks can cover it with a hero screen.
    root.gui_disable_input = true
    root.unfocusable = true
    root.content_scale_size = target
    root.content_scale_aspect = Window.CONTENT_SCALE_ASPECT_KEEP
    root.content_scale_mode = Window.CONTENT_SCALE_MODE_VIEWPORT
    RenderingServer.viewport_set_measure_render_time(root.get_viewport_rid(), timing)
    change_scene_to_file.call_deferred("res://Main.tscn")
    run()

func check(ok: bool, message: String):
    if not ok:
        push_error(message)
        failed = true

func counts() -> Vector4i:
    return Vector4i(
        root.get_render_info(Viewport.RENDER_INFO_TYPE_VISIBLE, Viewport.RENDER_INFO_PRIMITIVES_IN_FRAME),
        root.get_render_info(Viewport.RENDER_INFO_TYPE_VISIBLE, Viewport.RENDER_INFO_DRAW_CALLS_IN_FRAME),
        root.get_render_info(Viewport.RENDER_INFO_TYPE_SHADOW, Viewport.RENDER_INFO_PRIMITIVES_IN_FRAME),
        root.get_render_info(Viewport.RENDER_INFO_TYPE_SHADOW, Viewport.RENDER_INFO_DRAW_CALLS_IN_FRAME))

func run():
    var first := 0
    for frame in range(1, 29):
        await RenderingServer.frame_post_draw
        camera = root.get_camera_3d()
        if camera and first == 0 and root.has_node("Main/Game/World/Level0/Objects"):
            first = Time.get_ticks_usec()
    if not first or not camera:
        push_error("Grove did not load")
        quit(1)
        return
    var pose := Vector3(31.0, 14.43074, 22.91041)
    if timing:
        # A fast Low render can draw hundreds of frames before the opening glide finishes.
        for frame in 2400:
            if Vector2(camera.position.x, camera.position.z).distance_to(Vector2(pose.x, pose.z)) < 0.001:
                break
            await RenderingServer.frame_post_draw
    # Terrain clearance can lift a stationary camera (ADR-654). Freeze just the measurement
    # camera at the original height, leaving gameplay and the moving fog probe untouched.
    if absf(camera.global_position.y - pose.y) > 0.001:
        camera.set_process(false)
        camera.global_position.y = pose.y
        # This scripted move bypasses MapCamera. Refresh the screen-space estimates.
        root.size_changed.emit()
        await RenderingServer.frame_post_draw
        await RenderingServer.frame_post_draw
    check(camera.global_position.distance_to(pose) < 0.001 and is_equal_approx(camera.fov, 75.0) and
        camera.global_basis.z.distance_to(Vector3(0, 0.901921, 0.4319)) < 0.001, "Expected travel camera")
    var size := Vector2i(root.get_texture().get_size())
    var scale := root.scaling_3d_scale
    check(size == target and is_equal_approx(scale, 0.75 if tier == "Low" else 1.0), "Unexpected resolution or graphics tier")
    var placements := PackedStringArray()
    var groups := []
    var occupied := {}
    for node in root.get_node("Main/Game/World/Level0/Objects").find_children("*", "MultiMeshInstance3D", true, false):
        if not node.is_visible_in_tree() or not node.multimesh or not node.multimesh.mesh:
            continue
        var key: String = node.multimesh.mesh.resource_name
        if key.begins_with("obstacle_") or key.begins_with("scenery_") or key in ["guard_inferno_imp_mesh", "object_chest_mesh"]:
            batches.append(node)
            var group := PackedStringArray()
            var side := 32
            for prefix in split_meshes:
                if key.begins_with(prefix + "_"):
                    side = group_tiles
                    break
            for i in copies_in(node.multimesh):
                var place: Transform3D = node.global_transform * node.multimesh.get_instance_transform(i)
                check(camera.is_position_in_frustum(place * node.multimesh.mesh.get_aabb().get_center()), "Off-screen " + key)
                # The fixture has one mesh and finish per model. Roots coincide with their placement cells.
                var cell := ((Vector2(place.origin.x, place.origin.z) + Vector2.ONE * 0.5) / side).floor()
                var region := key + str(cell)
                if i == 0:
                    check(not occupied.has(region), "Duplicate region for " + region)
                    occupied[region] = node
                check(occupied.get(region) == node, "Unexpected region for " + region)
                placements.append("%s@%s" % [key, place.origin.snapped(Vector3.ONE * 0.01)])
                group.append(str(place))
            groups.append({"mesh": key, "transforms": group, "capacity": node.multimesh.instance_count,
                "bounds": str(node.multimesh.custom_aabb)})
    check(not batches.is_empty(), "Missing pilots")
    placements.sort()
    var meta := {
        "engine": Engine.get_version_info().string, "gpu": RenderingServer.get_video_adapter_name(),
        "cpu": OS.get_processor_name(), "camera": str(camera.global_transform), "fov": camera.fov,
        "size": str(size), "render": str(Vector2i(Vector2(size) * scale)), "tier": tier,
        "first_map_ms": first / 1000.0, "scene": str(counts()), "placements": placements, "batches": groups
    }
    print("Grove ", tier, " ", meta.render, " ", meta.scene)
    FileAccess.open(folder.path_join("view.json"), FileAccess.WRITE).store_string(JSON.stringify(meta, "  "))
    if timing:
        await profile()
        check(camera.global_position.distance_to(pose) < 0.001, "Camera moved during sampling")
    else:
        check(root.get_texture().get_image().save_png(folder.path_join("grove.png")) == OK, "Could not save grove")
        paused = true
        await isolate()
    camera = null
    batches.clear()
    if failed:
        quit(1)
    else:
        paused = false
        root.close_requested.emit()

func profile():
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
    var file := FileAccess.open(folder.path_join("times.csv"), FileAccess.WRITE)
    file.store_csv_line(["frame_ms", "cpu_ms", "gpu_ms", "video_bytes", "draws", "raw_primitives"])
    for row in rows:
        file.store_csv_line(row)

func copies_in(multi: MultiMesh) -> int:
    return multi.instance_count if multi.visible_instance_count < 0 else multi.visible_instance_count

# These opaque and cutout pilots share the Forward+ opaque list with the depth prepass.
# Stop on unfamiliar materials. The runner independently checks for an active prepass.
func opaque(mat: Material) -> bool:
    if not mat or mat.next_pass:
        return false
    if mat is BaseMaterial3D:
        return mat.transparency in [BaseMaterial3D.TRANSPARENCY_DISABLED, BaseMaterial3D.TRANSPARENCY_ALPHA_SCISSOR] and not mat.no_depth_test
    if mat is ShaderMaterial and mat.shader:
        var code: String = mat.shader.code
        for token in ["ALPHA", "depth_draw_never", "depth_test_disabled", "hint_screen_texture", "hint_depth_texture"]:
            if code.contains(token):
                return false
        return mat.shader.resource_path.get_file() in ["foliage.gdshader", "scenery_detail.gdshader",
            "scenery_opaque.gdshader", "scenery_opaque_back.gdshader", "guard_idle.gdshader", "coin_gold.gdshader", "chest_jewels.gdshader"]
    return false

func isolate():
    await RenderingServer.frame_post_draw
    var intact := counts()
    # Isolate on the rendering server. Hiding nodes would restart their LOD history.
    for node in batches:
        RenderingServer.instance_set_visible(node.get_instance(), false)
    await RenderingServer.frame_post_draw
    var blank := counts()
    var total := Vector4i.ZERO
    var out := FileAccess.open(folder.path_join("batches.csv"), FileAccess.WRITE)
    out.store_csv_line(["mesh", "batch", "surface", "material", "instances", "lod", "indices", "triangles",
        "visible_draws", "depth_inferred", "shadow_triangles", "shadow_draws", "raw_visible", "raw_shadow"])
    var batch := 0
    for node in batches:
        batch += 1
        var multi: MultiMesh = node.multimesh
        var mesh: ArrayMesh = multi.mesh
        var copies := copies_in(multi)
        check(copies > 0 and node.transparency == 0.0 and not node.material_overlay,
            "Expected a direct opaque MultiMesh")
        if copies <= 0:
            return
        var surfaces: Array = mesh.get("_surfaces")
        var bounds := multi.custom_aabb
        if not bounds.has_volume():
            multi.custom_aabb = multi.get_aabb()
        RenderingServer.instance_set_visible(node.get_instance(), true)
        for i in surfaces.size():
            var surface: Dictionary = surfaces[i]
            var mat: Material = node.material_override if node.material_override else mesh.surface_get_material(i)
            var material := mat.resource_name if mat else "default"
            check(opaque(mat), "Recheck depth eligibility of " + mesh.resource_name)
            if mat is ShaderMaterial:
                material = mat.shader.resource_path.get_file()
            if material.is_empty():
                material = mat.get_class() + "-" + str(i)
            if surfaces.size() > 1:
                var piece := ArrayMesh.new()
                piece.set("_surfaces", [surface])
                multi.mesh = piece
            await RenderingServer.frame_post_draw
            var delta := counts() - blank
            total += delta
            var indices := mesh.surface_get_array_index_len(i)
            if indices <= 0 or indices % 3 != 0:
                check(false, "Expected an indexed triangle list")
                return
            var levels: Array = surface.get("lods", [])
            var choices := [indices]
            for k in range(1, levels.size(), 2):
                choices.append(levels[k].size() / (surface.index_data.size() / indices))
            # Godot 4.8 Forward+ counts only one copy in the imported-LOD branch.
            var factor := copies if levels.size() and root.mesh_lod_threshold > 0 else 1
            var triangles := delta.x * factor
            var selected := triangles * 3 / copies
            var lod := choices.find(selected)
            check(mesh.surface_get_primitive_type(i) == Mesh.PRIMITIVE_TRIANGLES and delta.y == 1 and lod >= 0 and selected * copies == triangles * 3,
                "%s[%s] %s copies, %s counts, choices %s" % [mesh.resource_name, i, copies, delta, choices])
            out.store_csv_line([mesh.resource_name, str(batch), str(i), material, str(copies), str(lod), str(selected), str(triangles),
                str(delta.y), str(triangles), str(delta.z * factor), str(delta.w), str(delta.x), str(delta.z)])
        RenderingServer.instance_set_visible(node.get_instance(), false)
        multi.mesh = mesh
        multi.custom_aabb = bounds
    await RenderingServer.frame_post_draw
    check(counts() == blank, "Background changed: %s vs %s" % [counts(), blank])
    for node in batches:
        RenderingServer.instance_set_visible(node.get_instance(), true)
    await RenderingServer.frame_post_draw
    print("Intact ", intact, " background ", blank, " restored ", counts(), " sum ", total)
    check(intact == counts() and intact - blank == total, "Isolation totals differ")
