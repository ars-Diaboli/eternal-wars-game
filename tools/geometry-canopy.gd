# One isolated import and three live grove comparisons. Run via geometry-canopy.ps1.
extends SceneTree

const TRAVEL := Vector3(31.0, 14.43074, 22.91041)
const FOLIAGE := 2
var folder: String
var size: Vector2i
var tier: String
var timing: String
var mesh_path: String
var camera: Camera3D
var batches: Array[MultiMeshInstance3D] = []
var stock: Dictionary[MultiMeshInstance3D, ArrayMesh] = {}
var trim: Dictionary[MultiMeshInstance3D, ArrayMesh] = {}
var opaque: Dictionary[MultiMeshInstance3D, ArrayMesh] = {}
var failed := false

func _initialize():
    var args := OS.get_cmdline_user_args()
    if args.size() == 2 and args[0] == "export":
        export_cards(args[1])
        quit(1 if failed else 0)
        return
    for arg in OS.get_cmdline_user_args():
        var value := arg.get_slice("=", 1)
        match arg.get_slice("=", 0):
            "--geometry-dir": folder = value
            "--geometry-tier": tier = value
            "--geometry-size": size = Vector2i(int(value.get_slice("x", 0)), int(value.get_slice("x", 1)))
            "--geometry-timing": timing = value
            "--canopy-mesh": mesh_path = value
    check(DirAccess.dir_exists_absolute(folder) and size.x > 0 and size.y > 0 and timing in ["", "stock", "trim", "opaque"] and FileAccess.file_exists(mesh_path),
        "Expected an output directory, render size, candidate mesh and optional timing mode")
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
    if not camera or not root.has_node("Main/Game/World/Level0/Objects"):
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
    collect()
    if not failed:
        if timing.is_empty():
            paused = true
            await RenderingServer.frame_post_draw
            await verify()
            if not failed:
                await masks()
            paused = false
        else:
            await profile()
        select_mode("stock")
    batches.clear()
    stock.clear()
    trim.clear()
    opaque.clear()
    if failed:
        quit(1)
    else:
        root.close_requested.emit()

# Export only the reviewed card surface. Its live counterpart keeps every triangle.
# Materials and texture references belong to the game and its current texture tier.
func export_cards(path: String):
    var model := (load("res://obstacle_spruce_bowl.glb") as PackedScene).instantiate()
    var nodes := model.find_children("*", "MeshInstance3D", true, false)
    var source: ArrayMesh = nodes[0].mesh if nodes.size() == 1 else null
    model.free()
    if not source or source.get_surface_count() != 3 or not source.surface_get_material(FOLIAGE).resource_name.ends_with("_foliage"):
        check(false, "Expected Spruce Bowl foliage in slot 2")
        return
    var surface: Dictionary = source.get("_surfaces")[FOLIAGE]
    surface.erase("material")
    surface.erase("lods")
    var cards := ArrayMesh.new()
    cards.set("_surfaces", [surface])
    check(not cards.surface_get_material(0) and ResourceSaver.save(cards, path, ResourceSaver.FLAG_COMPRESS) == OK,
        "Could not export standalone foliage")

func collect():
    var cards := load(mesh_path) as ArrayMesh
    if not cards or cards.get_surface_count() != 1 or cards.surface_get_material(0):
        check(false, "Expected one unmaterialed foliage surface")
        return
    var copies := 0
    var objects := root.get_node("Main/Game/World/Level0/Objects")
    for child in objects.find_children("*", "MultiMeshInstance3D", true, false):
        var node := child as MultiMeshInstance3D
        if not node.is_visible_in_tree() or not node.multimesh:
            continue
        var mesh := node.multimesh.mesh as ArrayMesh
        if not mesh or not mesh.resource_name.begins_with("obstacle_spruce_bowl_"):
            continue
        if mesh.get_surface_count() != 3 or node.material_override or node.material_overlay or not node.multimesh.custom_aabb.has_volume():
            check(false, "Unexpected Spruce Bowl batch layout")
            return
        var surfaces: Array = mesh.get("_surfaces")
        check(not surfaces[FOLIAGE].has("lods") and mesh.surface_get_array_index_len(FOLIAGE) == cards.surface_get_array_index_len(0),
            "Expected full-detail foliage with the original triangle count")
        batches.append(node)
        copies += node.multimesh.visible_instance_count
        stock[node] = mesh
        var material := mesh.surface_get_material(FOLIAGE)
        var solid := material.duplicate() as Material
        if solid is BaseMaterial3D and solid.transparency == BaseMaterial3D.TRANSPARENCY_ALPHA_SCISSOR:
            solid.transparency = BaseMaterial3D.TRANSPARENCY_DISABLED
        elif solid is ShaderMaterial and solid.get_shader_parameter("alpha_scissor") > 0.0:
            solid.set_shader_parameter("alpha_scissor", 0.0)
        else:
            check(false, "Expected a cutout foliage material")
            return
        var control := mesh.duplicate() as ArrayMesh
        control.surface_set_material(FOLIAGE, solid)
        opaque[node] = control

        # Preserve the reviewed bark and ground LODs. A cutout must use its own UVs in
        # the shadow pass. Keep matching geometry in the depth mesh as well.
        var trial := ArrayMesh.new()
        surfaces[FOLIAGE] = cards.get("_surfaces")[0]
        trial.set("_surfaces", surfaces)
        trial.surface_set_material(FOLIAGE, material)
        if mesh.shadow_mesh:
            var depth := ArrayMesh.new()
            var shadows: Array = mesh.shadow_mesh.get("_surfaces")
            shadows[FOLIAGE] = cards.get("_surfaces")[0]
            depth.set("_surfaces", shadows)
            trial.shadow_mesh = depth
        trim[node] = trial
    check(batches.size() == 2 and copies == 4, "Expected two live regions with four Spruce Bowl copies")

func select_mode(mode: String):
    for node in batches:
        node.multimesh.mesh = trim[node] if mode == "trim" else (opaque[node] if mode == "opaque" else stock[node])

func counts() -> Vector4i:
    return Vector4i(
        root.get_render_info(Viewport.RENDER_INFO_TYPE_VISIBLE, Viewport.RENDER_INFO_PRIMITIVES_IN_FRAME),
        root.get_render_info(Viewport.RENDER_INFO_TYPE_VISIBLE, Viewport.RENDER_INFO_DRAW_CALLS_IN_FRAME),
        root.get_render_info(Viewport.RENDER_INFO_TYPE_SHADOW, Viewport.RENDER_INFO_PRIMITIVES_IN_FRAME),
        root.get_render_info(Viewport.RENDER_INFO_TYPE_SHADOW, Viewport.RENDER_INFO_DRAW_CALLS_IN_FRAME))

# Subtract the same ground and bark surfaces to isolate foliage. Only these cards
# have no LOD cuts, so the Forward+ counters already include all visible copies.
func verify():
    var file := FileAccess.open(folder.path_join("counts.csv"), FileAccess.WRITE)
    file.store_csv_line(["batch", "mode", "copies", "visible_triangles", "visible_draws", "shadow_triangles", "shadow_draws"])
    var intact := counts()
    for node in batches:
        RenderingServer.instance_set_visible(node.get_instance(), false)
    await RenderingServer.frame_post_draw
    var blank := counts()
    var total := Vector4i.ZERO
    for i in batches.size():
        var node := batches[i]
        var multi := node.multimesh
        var bounds := multi.custom_aabb
        var copies := multi.visible_instance_count
        var base := ArrayMesh.new()
        var surfaces: Array = stock[node].get("_surfaces")
        base.set("_surfaces", surfaces.slice(0, FOLIAGE))
        multi.mesh = base
        RenderingServer.instance_set_visible(node.get_instance(), true)
        await RenderingServer.frame_post_draw
        var background := counts()
        for mode in ["stock", "trim", "opaque"]:
            select_mode(mode)
            await RenderingServer.frame_post_draw
            if mode == "stock":
                total += counts() - blank
            var delta := counts() - background
            var expected := (multi.mesh as ArrayMesh).surface_get_array_index_len(FOLIAGE) * copies / 3
            check(multi.custom_aabb == bounds and delta.x == expected and delta.y == 1 and delta.w > 0 and delta.z == expected * delta.w,
                "Unexpected %s canopy submissions in batch %s: %s" % [mode, i, delta])
            file.store_csv_line([str(i + 1), mode, str(copies), str(delta.x), str(delta.y), str(delta.z), str(delta.w)])
        RenderingServer.instance_set_visible(node.get_instance(), false)
    file.close()
    select_mode("stock")
    for node in batches:
        RenderingServer.instance_set_visible(node.get_instance(), true)
    await RenderingServer.frame_post_draw
    check(counts() == intact and intact - blank == total, "Restored grove differs from isolated batches")

# Add one linear HDR unit in red for every rasterized card sample, and one in green
# for each sample passing the foliage mask. No depth rejection. This is potential work,
# not a hardware invocation counter. A fixed wind displacement stresses both meshes equally.
const LAYERS := """
shader_type spatial;
render_mode unshaded, cull_disabled, blend_add, depth_draw_never, depth_test_disabled, fog_disabled;
uniform sampler2D leaves : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform float cutoff;
uniform float gust;
uniform float foot;
uniform float height;
void vertex() {
    float h = clamp((VERTEX.y - foot) / height, 0.0, 1.0);
    VERTEX.xz += vec2(0.912, 0.410) * (gust * height * h * h);
}
void fragment() {
    float solid = step(cutoff, texture(leaves, UV).a);
    ALBEDO = vec3(1.0, solid, 0.0) / 256.0;
    ALPHA = 1.0;
}
"""

func masks():
    Engine.time_scale = 0.0
    for mode in ["stock", "trim", "opaque"]:
        select_mode(mode)
        for frame in 2:
            await RenderingServer.frame_post_draw
        check(root.get_texture().get_image().save_png(folder.path_join(mode + ".png")) == OK, "Grove frame missing")
    select_mode("stock")
    var node := batches[0]
    var place := node.global_transform * node.multimesh.get_instance_transform(0)
    var bounds := stock[node].get_aabb()
    var original := stock[node].surface_get_material(FOLIAGE)
    var probe := ShaderMaterial.new()
    probe.shader = Shader.new()
    probe.shader.code = LAYERS
    var texture: Texture2D
    var cutoff: float
    if original is BaseMaterial3D:
        texture = original.albedo_texture
        cutoff = original.alpha_scissor_threshold
    else:
        texture = original.get_shader_parameter("albedo_texture")
        cutoff = original.get_shader_parameter("alpha_scissor")
    check(texture != null and cutoff > 0.0, "Missing canopy mask")
    print("Canopy ", original.get_class(), " mask ", texture.get_size(), " threshold ", cutoff)
    probe.set_shader_parameter("leaves", texture)
    probe.set_shader_parameter("cutoff", cutoff)
    probe.set_shader_parameter("foot", bounds.position.y)
    probe.set_shader_parameter("height", bounds.size.y)
    var views: Array[SubViewport] = []
    for source in [stock[node], trim[node]]:
        var view := SubViewport.new()
        view.size = Vector2i(Vector2(size) * root.scaling_3d_scale)
        view.world_3d = World3D.new()
        view.use_hdr_2d = true
        view.transparent_bg = true
        view.render_target_update_mode = SubViewport.UPDATE_ALWAYS
        root.add_child(view)
        var env := Environment.new()
        env.background_mode = Environment.BG_COLOR
        env.background_color = Color.BLACK
        view.world_3d.environment = env
        view.add_child(Camera3D.new())
        var sample := MeshInstance3D.new()
        var cards := ArrayMesh.new()
        cards.set("_surfaces", [source.get("_surfaces")[FOLIAGE]])
        sample.mesh = cards
        sample.transform = place
        sample.material_override = probe
        view.add_child(sample)
        views.append(view)
    var report := FileAccess.open(folder.path_join("canopy.csv"), FileAccess.WRITE)
    report.store_csv_line(["height", "yaw", "distance", "wind", "stock_samples", "trim_samples", "stock_pass", "trim_pass",
        "stock_pixels", "trim_pixels", "changed", "outside_1px", "outside_2px", "stock_peak", "trim_peak"])
    for gust in [0.0, 0.05, -0.05]:
        probe.set_shader_parameter("gust", gust)
        for yaw in [-45, 0, 45]:
            for distance in [6, 16, 40]:
                var tilt := deg_to_rad(30.0 - (distance - 6.0) * 15.0 / 34.0)
                var axis := Vector3(0, cos(tilt), sin(tilt)).rotated(Vector3.UP, deg_to_rad(yaw))
                for view in views:
                    view.get_camera_3d().global_transform = Transform3D(Basis.looking_at(-axis), place * bounds.get_center() + axis * distance)
                await RenderingServer.frame_post_draw
                var images: Array[Image] = []
                var lens := views[0].get_camera_3d()
                var box := bounds.grow(bounds.size.y * 0.06)
                var extent := Rect2(lens.unproject_position(place * box.position), Vector2.ZERO)
                for corner in 8:
                    extent = extent.expand(lens.unproject_position(place * box.get_endpoint(corner)))
                var clip := Rect2i(extent.grow(5))
                check(Rect2i(Vector2i.ZERO, views[0].size).encloses(clip), "Canopy clipped")
                for view in views:
                    var image := view.get_texture().get_image()
                    check(image.get_format() == Image.FORMAT_RGBAH, "Expected linear half-float overdraw capture")
                    images.append(image.get_region(clip))
                if failed:
                    break
                var name := str("layers-", distance, "-", gust) if yaw == 0 else ""
                var totals := compare_layers(images, name)
                report.store_csv_line(PackedStringArray([str(views[0].size.y), str(yaw), str(distance), str(gust)]) + totals)
    report.close()
    for view in views:
        view.free()
    Engine.time_scale = 1.0

func compare_layers(images: Array[Image], name: String) -> PackedStringArray:
    var clip := Rect2i(Vector2i.ZERO, images[0].get_size())
    var stats: Array[Vector4i] = []
    var masks: Array[BitMap] = []
    var heat: Image = Image.create_empty(clip.size.x * 2, clip.size.y, false, Image.FORMAT_RGB8) if not name.is_empty() else null
    for i in 2:
        var image := images[i]
        var mask := BitMap.new()
        mask.create(clip.size)
        var s := Vector4i.ZERO
        var error := 0.0
        var floor_sample := 1.0
        for y in clip.size.y:
            for x in clip.size.x:
                var colour := image.get_pixel(x, y)
                if colour.r == 0.0:
                    continue
                var layers := roundi(colour.r * 256)
                floor_sample = minf(floor_sample, colour.r)
                var passing := roundi(colour.g * 256)
                error = maxf(error, maxf(absf(colour.r * 256 - layers), absf(colour.g * 256 - passing)))
                s.x += layers
                s.y += passing
                s.z += int(passing > 0)
                s.w = maxi(s.w, layers)
                mask.set_bit(x, y, passing > 0)
                if heat:
                    heat.set_pixel(i * clip.size.x + x, y, Color(minf(1, (layers - passing) / 10.0), minf(1, passing / 10.0), 0.1))
        check(s.z > 0 and s.x >= s.y and s.w < 256 and error < 0.01 and is_equal_approx(floor_sample, 1.0 / 256),
            "Uncalibrated additive counts %s error %s minimum %s" % [s, error, floor_sample])
        stats.append(s)
        masks.append(mask)
    if heat:
        check(heat.save_png(folder.path_join(name + ".png")) == OK, "Could not write canopy heatmap")
    var diff := Vector3i.ZERO
    for y in range(2, clip.size.y - 2):
        for x in range(2, clip.size.x - 2):
            if masks[0].get_bit(x, y) == masks[1].get_bit(x, y):
                continue
            diff.x += 1
            var other := masks[1] if masks[0].get_bit(x, y) else masks[0]
            if not (other.get_bit(x - 1, y) or other.get_bit(x + 1, y) or other.get_bit(x, y - 1) or other.get_bit(x, y + 1)):
                diff.y += 1
                if not nearby(other, x, y):
                    diff.z += 1
    var a := stats[0]
    var b := stats[1]
    return PackedStringArray([str(a.x), str(b.x), str(a.y), str(b.y), str(a.z), str(b.z),
        str(diff.x), str(diff.y), str(diff.z), str(a.w), str(b.w)])

func nearby(mask: BitMap, x: int, y: int) -> bool:
    for dy in range(-2, 3):
        for dx in range(-2, 3):
            if dx * dx + dy * dy <= 4 and mask.get_bit(x + dx, y + dy):
                return true
    return false

func profile():
    select_mode(timing)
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
