# Matched snapshots of the live sparse grove. Run via geometry-baseline.ps1.
extends SceneTree

var folder: String
var failed := false
var output: FileAccess
var reference: MultiMeshInstance3D
var candidate: MultiMeshInstance3D
var trial: SubViewport
var transitions: FileAccess
var switches: FileAccess
var quality := ""
var sample_models := PackedStringArray()

func _initialize():
    for arg in OS.get_cmdline_user_args():
        if arg.begins_with("--geometry-dir="):
            folder = arg.get_slice("=", 1)
        if arg.begins_with("--geometry-quality="):
            quality = arg.get_slice("=", 1)
        if arg.begins_with("--geometry-sample="):
            sample_models = arg.get_slice("=", 1).split(",")
    if not DirAccess.dir_exists_absolute(folder) or DisplayServer.get_name() == "headless":
        push_error("Use geometry-baseline.ps1 with a renderer")
        quit(1)
        return
    root.gui_disable_input = true
    root.unfocusable = true
    change_scene_to_file.call_deferred("res://Main.tscn")
    run()

func make_view() -> SubViewport:
    var view := SubViewport.new()
    view.own_world_3d = true
    view.transparent_bg = true
    view.render_target_update_mode = SubViewport.UPDATE_ALWAYS
    root.add_child(view)
    view.add_child(Camera3D.new())
    var light := DirectionalLight3D.new()
    light.rotation_degrees = Vector3(-60, -35, 0)
    view.add_child(light)
    return view

func selected(node: MultiMeshInstance3D) -> bool:
    if node.cast_shadow == GeometryInstance3D.SHADOW_CASTING_SETTING_SHADOWS_ONLY:
        return false
    var model := node.multimesh.mesh.resource_name
    if sample_models.is_empty():
        return model.begins_with("obstacle_") or model.begins_with("scenery_") or model.begins_with("building_")
    for stem in sample_models:
        if model.begins_with(stem + "_"):
            return true
    return false

func run():
    for frame in 28:
        await RenderingServer.frame_post_draw
    if not root.has_node("Main/Game/World/Level0/Objects"):
        push_error("Sparse grove did not load")
        quit(1)
        return
    paused = true
    if quality != "":
        await check_quality()
        return
    output = FileAccess.open(folder.path_join("pilots.csv"), FileAccess.WRITE)
    output.store_csv_line(["mesh", "height", "yaw", "distance", "side_px", "full", "submitted", "covered", "changed", "outside_1px"])
    transitions = FileAccess.open(folder.path_join("transitions.csv"), FileAccess.WRITE)
    transitions.store_csv_line(["mesh", "mode", "height", "scale", "yaw", "pixels", "fresh", "level", "expected", "submitted", "texture_side"])
    switches = FileAccess.open(folder.path_join("switches.csv"), FileAccess.WRITE)
    switches.store_csv_line(["mesh", "pixels", "from", "to", "covered", "changed", "outside_1px", "outside_2px"])
    reference = MultiMeshInstance3D.new()
    make_view().add_child(reference)
    trial = make_view()
    reference.get_viewport().mesh_lod_threshold = 0.0
    var pilots := 0
    var conifers: Array[MultiMeshInstance3D] = []
    for node in root.get_node("Main/Game/World/Level0/Objects").find_children("*", "MultiMeshInstance3D", true, false):
        if not node.is_visible_in_tree() or not node.multimesh or not node.multimesh.mesh:
            continue
        if not selected(node):
            continue
        if node.multimesh.visible_instance_count != 1:
            push_error("Expected one visible copy per model")
            quit(1)
            return
        pilots += 1
        # Exercise the actual batch and its history, including a change of viewport.
        var parent: Node = node.get_parent()
        node.reparent(trial)
        candidate = node
        await measure(node)
        if node.multimesh.mesh.has_meta("scenery_lod_bias"):
            await sweep()
        node.reparent(parent)
        if "tree_eastern_hemlock" in sample_models and node.multimesh.mesh.resource_name.begins_with("tree_"):
            conifers.append(node)
    output.close()
    transitions.close()
    switches.close()
    await check_mips()
    if not conifers.is_empty():
        var layers := FileAccess.open(folder.path_join("overdraw.csv"), FileAccess.WRITE)
        layers.store_csv_line(["mesh", "level", "yaw", "gust", "full_samples", "reduced_samples"])
        for node in conifers:
            await canopy_samples(node, layers)
        layers.close()
    var expected := 9 if sample_models.is_empty() else sample_models.size()
    if failed or pilots != expected:
        push_error("Check the %s pilot comparisons (found %s)" % [expected, pilots])
    await finish(failed or pilots != expected)

func finish(rejected: bool):
    paused = false
    await process_frame
    if rejected:
        quit(1)
    else:
        root.close_requested.emit()

# Give each expected mip a distinct colour. Three simultaneous draws share one material.
# Reading the shader parameter alone cannot distinguish a real floor from a mip bias.
func check_mips():
    const COLOURS := {0: Color.RED, 1: Color.GREEN, 2: Color.BLUE, 4: Color.YELLOW}
    var view := make_view()
    view.size = Vector2i(384, 128)
    var camera := view.get_camera_3d()
    camera.set_orthogonal(1, 0.05, 10)
    camera.position.z = 2
    var material := ShaderMaterial.new()
    material.shader = load("res://shared/shaders/scenery_detail.gdshader")
    var quad := QuadMesh.new()
    quad.material = material
    for level in 3:
        var plane := MeshInstance3D.new()
        plane.mesh = quad
        view.add_child(plane)
        plane.position.x = level - 1
        plane.set_instance_shader_parameter("scenery_texture_side", float(1024 >> level))
    var report := FileAccess.open(folder.path_join("mips.csv"), FileAccess.WRITE)
    report.store_csv_line(["source", "cap", "native_mip", "expected", "rgb"])
    for source_level in 3:
        var side := 1024 >> source_level
        var data := PackedByteArray()
        for mip in 11 - source_level:
            var tile := Image.create_empty(side >> mip, side >> mip, false, Image.FORMAT_RGBA8)
            tile.fill(COLOURS.get(mip, Color.WHITE))
            data.append_array(tile.get_data())
        var texture := ImageTexture.create_from_image(Image.create_from_data(side, side, true, Image.FORMAT_RGBA8, data))
        material.set_shader_parameter("albedo_texture", texture)
        # Magnify the source, then minify far enough that native filtering wins.
        for native in [-2, 4]:
            material.set_shader_parameter("uv_scale", Vector3.ONE * (128.0 * pow(2, native) / side))
            await RenderingServer.frame_post_draw
            var rendered := view.get_texture().get_image()
            for level in 3:
                var colour := rendered.get_pixel(64 + level * 128, 64)
                var expected := maxi(maxi(0, level - source_level), native)
                report.store_csv_line([str(side), str(1024 >> level), str(native), str(expected), colour.to_html(false)])
                # Ignore lighting strength and the small specular term.
                var channels := Color(float(colour.r > 0.3), float(colour.g > 0.3), float(colour.b > 0.3))
                if channels != COLOURS[expected]:
                    push_error("Wrong sampled mip for %s px source at LOD%s: %s" % [side, level, colour])
                    failed = true
    report.close()
    view.queue_free()

# Isolate one real batch on the game camera. A new SubViewport would have default
# settings and miss mismatches between the saved preference and native mesh LOD.
func check_quality():
    const LAYER := 1 << 18
    var camera := Camera3D.new()
    camera.cull_mask = LAYER
    root.add_child(camera)
    camera.make_current()
    var factor: float = {"High": 1.35, "Medium": 1.0, "Low": 0.75}[quality]
    var focal := root.get_texture().get_height() * root.scaling_3d_scale / (2 * tan(deg_to_rad(camera.fov) / 2))
    var direction := Vector3(0, 2, 1).normalized()
    var report := FileAccess.open(folder.path_join("quality.csv"), FileAccess.WRITE)
    report.store_csv_line(["mesh", "quality", "effective_pixels", "level", "expected", "submitted", "texture_side"])
    var tested := 0
    for node in root.get_node("Main/Game/World/Level0/Objects").find_children("*", "MultiMeshInstance3D", true, false):
        if not node.is_visible_in_tree() or not node.multimesh or not node.multimesh.mesh or not node.multimesh.mesh.has_meta("scenery_lod_bias"):
            continue
        if not selected(node):
            continue
        var mesh: ArrayMesh = node.multimesh.mesh
        var counts := triangle_counts(mesh)
        var bounds: AABB = node.multimesh.custom_aabb.grow(node.extra_cull_margin)
        var focus := bounds.get_center()
        var nearest := focus + bounds.size * direction.sign() * 0.5
        var scale: Vector3 = node.multimesh.get_instance_transform(0).basis.get_scale().abs()
        var side: float = mesh.get_meta("scenery_lod_bias") * 150.0 * scale[scale.max_axis_index()]
        var layers: int = node.layers
        node.layers = LAYER
        for sample in [[170, 0], [151, 0], [149, 1], [159, 1], [161, 0], [100, 1], [46, 1], [44, 2], [49, 2], [51, 1]]:
            var pixels: int = sample[0]
            var level: int = sample[1]
            camera.look_at_from_position(nearest + direction * side * focal * factor / pixels, focus)
            root.size_changed.emit()
            await RenderingServer.frame_post_draw
            var actual := submitted(node)
            var cap := int(node.get_instance_shader_parameter("scenery_texture_side"))
            report.store_csv_line([mesh.resource_name, quality, str(pixels), str(level), str(counts[level]), str(actual), str(cap)])
            if actual != counts[level] or cap != 1024 >> level:
                failed = true
        node.layers = layers
        tested += 1
    report.close()
    var expected := 9 if sample_models.is_empty() else sample_models.size()
    if "--geometry-pilot-lods" in OS.get_cmdline_user_args():
        expected = 8
    if failed or tested != expected:
        push_error("Check the adaptive meshes at " + quality + " in quality.csv")
    camera.queue_free()
    await finish(failed or tested != expected)

func pilot_pose(pivot: Vector3, distance: float, yaw: float) -> Transform3D:
    var tilt := deg_to_rad(30.0 - (distance - 6.0) * 15.0 / 34.0)
    var offset := Vector3(0, cos(tilt), sin(tilt)).rotated(Vector3.UP, deg_to_rad(yaw))
    # Repeated look_at calls can retain tiny scale differences after off-screen rotations.
    return Transform3D(Basis.looking_at(-offset), pivot + distance * offset)

# Isolate rasterized card samples before depth rejection. The regular paired
# images above use live materials, lighting, texture levels and wind.
func canopy_samples(node: MultiMeshInstance3D, report: FileAccess):
    var mesh: ArrayMesh = node.multimesh.mesh
    var leaves: Dictionary = mesh.get("_surfaces")[1]
    var cuts: Array = leaves.get("lods", [])
    if cuts.size() != 4:
        push_error("Expected two reviewed card reductions for " + mesh.resource_name)
        failed = true
        return
    var view := make_view()
    view.use_hdr_2d = true
    view.size = Vector2i(512, 512)
    var env := Environment.new()
    env.background_mode = Environment.BG_COLOR
    env.background_color = Color.BLACK
    view.find_world_3d().environment = env
    var sample := MeshInstance3D.new()
    view.add_child(sample)
    var place := node.global_transform * node.multimesh.get_instance_transform(0)
    sample.transform = place
    var probe := ShaderMaterial.new()
    probe.shader = Shader.new()
    probe.shader.code = load(get_script().resource_path.get_base_dir().path_join("geometry-canopy.gd")).LAYERS
    var original := mesh.surface_get_material(1) as ShaderMaterial
    probe.set_shader_parameter("leaves", original.get_shader_parameter("albedo_texture"))
    probe.set_shader_parameter("cutoff", original.get_shader_parameter("alpha_scissor"))
    probe.set_shader_parameter("foot", original.get_shader_parameter("sway_base"))
    probe.set_shader_parameter("height", original.get_shader_parameter("sway_height"))
    sample.material_override = probe
    var scale := place.basis.get_scale().abs()
    var side: float = mesh.get_meta("scenery_lod_bias") * 150.0 * scale[scale.max_axis_index()]
    leaves.erase("lods")
    var variants: Array[ArrayMesh] = []
    for level in 3:
        var cards := ArrayMesh.new()
        var patch := leaves.duplicate()
        if level:
            patch.index_data = cuts[level * 2 - 1]
            patch.index_count = patch.index_data.size() / 2
        cards.set("_surfaces", [patch])
        variants.append(cards)
    var camera := view.get_camera_3d()
    for level in [1, 2]:
        var pixels := 160 if level == 1 else 50
        camera.set_orthogonal(side * view.size.y / pixels, .05, 4000)
        for yaw in [-45, 0, 45]:
            camera.global_transform = pilot_pose(place * mesh.get_aabb().get_center(), 16, yaw)
            for gust in [0.0, .05, -.05]:
                probe.set_shader_parameter("gust", gust)
                var row := PackedStringArray([mesh.resource_name, str(level), str(yaw), str(gust)])
                for index in [0, level]:
                    sample.mesh = variants[index]
                    await RenderingServer.frame_post_draw
                    var image := view.get_texture().get_image()
                    var area := image.get_used_rect()
                    var samples := 0
                    var peak := 0
                    for y in range(area.position.y, area.end.y):
                        for x in range(area.position.x, area.end.x):
                            var layers := image.get_pixel(x, y).r * 256
                            samples += roundi(layers)
                            peak = maxi(peak, roundi(layers))
                            if absf(layers - roundi(layers)) > .01:
                                failed = true
                    if not samples or peak >= 256 or image.get_format() != Image.FORMAT_RGBAH or not Rect2i(Vector2i.ONE, view.size - 2 * Vector2i.ONE).encloses(area):
                        push_error("Invalid overdraw capture for " + mesh.resource_name)
                        failed = true
                    row.append(str(samples))
                report.store_csv_line(row)
    view.queue_free()

func measure(node: MultiMeshInstance3D):
    var mesh: ArrayMesh = node.multimesh.mesh
    var points := PackedVector3Array()
    var full := 0
    for i in mesh.get_surface_count():
        points.append_array(mesh.surface_get_arrays(i)[Mesh.ARRAY_VERTEX])
        full += mesh.surface_get_array_index_len(i) / 3
    var transform := node.global_transform * node.multimesh.get_instance_transform(0)
    points = transform * points
    var pivot := transform.origin
    pivot.y = 0.0
    # A town fills several tiles and has a buried footing. Aim at its
    # actual centre and back up for the close view to keep every roof in frame.
    var town := mesh.resource_name.begins_with("object_town_")
    if town:
        pivot = transform * mesh.get_aabb().get_center()
    reference.multimesh = node.multimesh
    reference.global_transform = node.global_transform
    reference.material_override = node.material_override
    # The reference is reused across snowy trees, bare scenery and guards.
    # Match the batch finish so only the geometry and texture levels differ.
    for parameter in ["winter_batch", "scenery_batch"]:
        reference.set_instance_shader_parameter(parameter, node.get_instance_shader_parameter(parameter))
    reference.extra_cull_margin = node.extra_cull_margin
    # Small shrubs normally disappear at 34 m. Isolate geometry at overview
    # distance by keeping the same plant visible on both sides of the comparison.
    var range_end := node.visibility_range_end
    node.visibility_range_end = 0.0
    for height in [1440, 1080]:
        var size := Vector2i(height * 16 / 9, height)
        reference.get_viewport().size = size
        candidate.get_viewport().size = size
        for yaw in [0, -45, 45]:
            var close := 10 if town else 6
            for distance in [close, 16, 40]:
                var pose := pilot_pose(pivot, distance, yaw)
                for sample in [reference, candidate]:
                    sample.get_viewport().get_camera_3d().global_transform = pose
                # The isolated camera has no game input controller to signal movement.
                trial.size_changed.emit()
                await RenderingServer.frame_post_draw
                var count := submitted(candidate)
                if submitted(reference) != full or count <= 0 or count > full or (distance == 6 and sample_models.is_empty() and count != full):
                    push_error("Unexpected count %s at %s m: %s vs %s" % [mesh.resource_name, distance, count, full])
                    failed = true
                var camera := candidate.get_viewport().get_camera_3d()
                var bounds := Rect2(camera.unproject_position(points[0]), Vector2.ZERO)
                for point in points:
                    bounds = bounds.expand(camera.unproject_position(point))
                var original := reference.get_viewport().get_texture().get_image()
                var rendered := candidate.get_viewport().get_texture().get_image()
                # The guard shader tilts the entire figure towards the camera.
                # Include moving extremities beyond the projected rest pose.
                var ink := original.get_used_rect().merge(rendered.get_used_rect())
                var clip := Rect2i(bounds.grow(12)).merge(ink.grow(4))
                if not Rect2i(Vector2i.ZERO, size).encloses(clip):
                    push_error("Pilot out of frame: " + mesh.resource_name)
                    failed = true
                    continue
                var a := original.get_region(clip)
                var b := rendered.get_region(clip)
                var diff := compare(a, b)
                if mesh.resource_name.begins_with("obstacle_striped_agave_") and distance <= 16:
                    check_leaf_colour(a, b)
                # Small items may already select medium at 6 m. Use the close
                # contour limit for them and keep the original grove exact.
                var close_error := diff.y if sample_models.is_empty() else diff.w
                if (distance == 16 and diff.z > 0) or (distance == close and close_error > 0):
                    push_error("Silhouette exceeded tolerance for %s at %s m, %sp yaw %s" % [mesh.resource_name, distance, height, yaw])
                    failed = true
                output.store_csv_line([mesh.resource_name, str(height), str(yaw), str(distance),
                    "%.2f" % sqrt(bounds.get_area()), str(full), str(count), str(diff.x), str(diff.y), str(diff.z)])
                if yaw == 0 and height == 1440:
                    save_pair(a, b, "%s-%s.png" % [mesh.resource_name, distance])
    node.visibility_range_end = range_end

func check_leaf_colour(a: Image, b: Image):
    # A stretched triangle can sample the yellow leaf margin across its
    # green centre without changing a single pixel of the outer contour.
    var changed := 0
    var common := 0
    for y in a.get_height():
        for x in a.get_width():
            var u := a.get_pixel(x, y)
            var v := b.get_pixel(x, y)
            if u.a < 0.5 or v.a < 0.5:
                continue
            common += 1
            if maxf(absf(u.r - v.r), maxf(absf(u.g - v.g), absf(u.b - v.b))) > 60.0 / 255.0:
                changed += 1
    if common == 0 or changed * 20 > common:
        push_error("Inspect agave UVs: %s of %s opaque pixels shifted by more than 60/255" % [changed, common])
        failed = true

func submitted(sample: MultiMeshInstance3D) -> int:
    return sample.get_viewport().get_render_info(Viewport.RENDER_INFO_TYPE_VISIBLE, Viewport.RENDER_INFO_PRIMITIVES_IN_FRAME)

# Count actual index choices including every surface that deliberately stays at full detail.
func triangle_counts(mesh: ArrayMesh) -> Vector3i:
    var counts := Vector3i.ZERO
    for surface in mesh.get("_surfaces"):
        var lods: Array = surface.get("lods", [])
        var full: int = surface.index_count / 3
        var stride: int = surface.index_data.size() / surface.index_count
        var sizes := Vector3i.ONE * full
        for i in range(0, lods.size(), 2):
            var triangles: int = lods[i + 1].size() / (stride * 3)
            if lods[i] == 1.0:
                sizes.y = triangles
            sizes.z = triangles
        counts += sizes
    return counts

func sweep():
    var mesh: ArrayMesh = candidate.multimesh.mesh
    var counts := triangle_counts(mesh)
    var bounds := candidate.multimesh.custom_aabb.grow(candidate.extra_cull_margin)
    var scale := candidate.multimesh.get_instance_transform(0).basis.get_scale().abs()
    var side: float = mesh.get_meta("scenery_lod_bias") * 150.0 * scale[scale.max_axis_index()]
    var camera := trial.get_camera_3d()
    # First appearance in each overlap, gradual crossings, reversals, then jumps.
    # Stay a quarter pixel off each edge here. Unit tests cover exact equality.
    var path := [
        [0, [155, 151, 150.25], true], [1, [149.75, 150.25, 149.75, 150.25, 155, 159.75]],
        [0, [160.25, 159.75, 160.25, 159.75, 155, 151]], [1, [149, 140, 110, 100, 90, 60, 51, 49, 47, 45.25]],
        [2, [44.75, 45.25, 44.75, 45.25, 47, 49.75]], [1, [50.25, 49.75, 50.25, 49.75, 47]],
        [2, [44, 35]], [0, [170]], [2, [35]], [1, [47, 55, 80, 110, 140, 155], true], [0, [165]], [1, [140]]]
    var before := reference.get_viewport() as SubViewport
    before.size = Vector2i(2560, 1440)
    before.mesh_lod_threshold = 1.0
    before.render_target_update_mode = SubViewport.UPDATE_DISABLED
    for mode in 3:
        var index := 0
        var previous := -1
        for segment in path:
            var level: int = segment[0]
            for pixels in segment[1]:
                var fresh: bool = segment.size() == 3 and pixels == segment[1][0]
                if fresh and mode == 0:
                    candidate.hide()
                    candidate.show()
                elif fresh:
                    # The prior frame finished at 140 or 35 px. Look away without hiding the batch.
                    camera.global_transform = camera.global_transform.rotated_local(Vector3.RIGHT, PI)
                    trial.size_changed.emit()
                    await RenderingServer.frame_post_draw
                    if submitted(candidate) != 0:
                        push_error("Could not move batch out of view")
                        failed = true
                var yaw := 0 if mode == 0 else (index % 19) * 5 - 45
                trial.size = Vector2i(1920, 1080) if mode == 1 and index % 2 else Vector2i(2560, 1440)
                trial.scaling_3d_scale = 0.75 if mode == 1 and index % 3 else 1.0
                var focus := bounds.get_center()
                if mode == 2:
                    camera.set_orthogonal(side * trial.size.y / pixels, 0.05, 4000)
                    camera.look_at_from_position(focus + Vector3.UP * 16, focus, Vector3.FORWARD.rotated(Vector3.UP, deg_to_rad(yaw)))
                else:
                    var direction := Vector3(0, 2, 1).normalized().rotated(Vector3.UP, deg_to_rad(yaw))
                    var nearest := focus + bounds.size * direction.sign() * 0.5
                    var focal := trial.size.y * trial.scaling_3d_scale / (2 * tan(deg_to_rad(camera.fov) / 2))
                    camera.look_at_from_position(nearest + direction * side * focal / pixels, focus)
                var capture: bool = mode == 0 and previous != level and pixels in [149.75, 160.25, 44.75, 50.25]
                if capture:
                    # Freeze the preceding bias to show the two levels side by side at the same pose and wind phase.
                    reference.lod_bias = candidate.lod_bias
                    reference.set_instance_shader_parameter("scenery_texture_side", candidate.get_instance_shader_parameter("scenery_texture_side"))
                    before.get_camera_3d().global_transform = camera.global_transform
                    before.render_target_update_mode = SubViewport.UPDATE_ONCE
                trial.size_changed.emit()
                await RenderingServer.frame_post_draw
                var actual := submitted(candidate)
                var cap := int(candidate.get_instance_shader_parameter("scenery_texture_side"))
                transitions.store_csv_line([mesh.resource_name, str(mode), str(trial.size.y), str(trial.scaling_3d_scale), str(yaw),
                    str(pixels), str(fresh), str(level), str(counts[level]), str(actual), str(cap)])
                if actual != counts[level] or cap != 1024 >> level:
                    push_error("%s mode %s at %s px: expected LOD%s (%s), saw %s" % [mesh.resource_name, mode, pixels, level, counts[level], actual])
                    failed = true
                if capture:
                    if submitted(reference) != counts[previous]:
                        push_error("Could not hold preceding level for " + mesh.resource_name)
                        failed = true
                    compare_switch(mesh.resource_name, pixels, previous, level)
                previous = level
                index += 1
    var lens := before.get_camera_3d()
    reference.set_instance_shader_parameter("scenery_texture_side", 1024.0)
    camera.set_perspective(lens.fov, lens.near, lens.far)
    before.mesh_lod_threshold = 0.0
    before.render_target_update_mode = SubViewport.UPDATE_ALWAYS

func compare_switch(mesh: String, pixels: float, previous: int, level: int):
    var original := reference.get_viewport().get_texture().get_image()
    var current := trial.get_texture().get_image()
    var clip := original.get_used_rect().merge(current.get_used_rect()).grow(4)
    var a := original.get_region(clip)
    var b := current.get_region(clip)
    var diff := compare(a, b)
    switches.store_csv_line([mesh, str(pixels), str(previous), str(level), str(diff.x), str(diff.y), str(diff.z), str(diff.w)])
    save_pair(a, b, "%s-switch-%s.png" % [mesh, pixels])
    # Apply the close-up tolerance at the near cut. Travel is measured separately at 16 m.
    if diff.w or (pixels < 100 and diff.z):
        push_error("Check transition for %s at %s px" % [mesh, pixels])
        failed = true

func save_pair(a: Image, b: Image, file: String):
    var pair := Image.create_empty(a.get_width() * 2, a.get_height(), false, a.get_format())
    pair.blit_rect(a, Rect2i(Vector2i.ZERO, a.get_size()), Vector2i.ZERO)
    pair.blit_rect(b, Rect2i(Vector2i.ZERO, b.get_size()), Vector2i(a.get_width(), 0))
    if pair.save_png(folder.path_join(file)) != OK:
        failed = true

# Symmetric silhouette coverage including gaps and alpha-scissored leaves.
func compare(a: Image, b: Image) -> Vector4i:
    var counts := compare_coverage(a, b)
    if not counts.x:
        push_error("Empty silhouette")
        failed = true
    return counts

static func compare_coverage(a: Image, b: Image, misses: Array = [], tolerance := 2) -> Vector4i:
    var diff := Vector4i.ZERO
    var original := BitMap.new()
    var trial := BitMap.new()
    original.create_from_image_alpha(a, 0.5)
    trial.create_from_image_alpha(b, 0.5)
    diff.x = original.get_true_bit_count()
    if not diff.x or not trial.get_true_bit_count():
        return Vector4i.ZERO
    for y in range(1, a.get_height() - 1):
        for x in range(1, a.get_width() - 1):
            if original.get_bit(x, y) != trial.get_bit(x, y):
                diff.y += 1
                var other := trial if original.get_bit(x, y) else original
                if not (other.get_bit(x - 1, y) or other.get_bit(x + 1, y) or other.get_bit(x, y - 1) or other.get_bit(x, y + 1)):
                    diff.z += 1
                    if not within_two(other, x, y):
                        diff.w += 1
                        misses.append(Vector2i(x, y))
                    elif tolerance == 1:
                        misses.append(Vector2i(x, y))
    return diff

static func within_two(mask: BitMap, x: int, y: int) -> bool:
    for offset in [Vector2i(-1, -1), Vector2i(-1, 1), Vector2i(1, -1), Vector2i(1, 1),
            Vector2i(2, 0), Vector2i(-2, 0), Vector2i(0, 2), Vector2i(0, -2)]:
        if mask.get_bit(x + offset.x, y + offset.y):
            return true
    return false
