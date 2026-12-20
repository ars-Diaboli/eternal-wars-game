# Isolated Forward+ texture experiment. See geometry-plan.md, step 11.
# Each column reuses the same live mesh and materials, with a different LOD and cap.
extends "geometry-pilots.gd"

const PROPS := ["albedo_texture", "normal_texture", "roughness_texture"]
const SIDES := [1024, 512, 256]
const WARM := 48
const SAMPLES := 120
var batches: Array[MultiMeshInstance3D] = []
var materials: Array[ShaderMaterial] = []
var sources: Array[Texture2D] = []
var slots := []
var files := []
var sizes := []
var rows := []
var expected_draws := 0
var expected_triangles := 0
var loaded := []
var uploads := 0

func run():
    for frame in 28:
        await RenderingServer.frame_post_draw
    paused = true
    if not root.has_node("Main/Game/World/Level0/Objects"):
        push_error("Use the sparse pilot map")
        quit(1)
        return
    var objects := root.get_node("Main/Game/World/Level0/Objects")
    await compare_sampling(objects)
    if failed:
        await finish(true)
        return
    trial = make_view()
    trial.size = Vector2i(1536, 864)
    var camera := trial.get_camera_3d()
    camera.set_orthogonal(9.0, 0.05, 100)
    camera.look_at_from_position(Vector3(0, 16, 8), Vector3.ZERO)
    RenderingServer.viewport_set_measure_render_time(trial.get_viewport_rid(), true)
    var index := 0
    for node in objects.find_children("*", "MultiMeshInstance3D", true, false):
        if not node.is_visible_in_tree() or not node.multimesh or not node.multimesh.mesh:
            continue
        var mesh := node.multimesh.mesh as ArrayMesh
        if not mesh or not mesh.resource_name.contains("_obstacle_tundra_"):
            continue
        add_row(mesh, index)
        index += 1
    if index != 3 or sources.is_empty() or failed:
        push_error("Expected the three textured tundra pilots")
        quit(1)
        return
    # Eliminate main scene drawing while keeping the imported resources alive and constant.
    root.get_camera_3d().cull_mask = 0
    await settle(WARM)
    var base := memory()
    print("Adapter ", RenderingServer.get_video_adapter_name(), " materials ", materials.size(),
        " textures ", sources.size(), " baseline bytes ", base)
    await check_near()
    for pair in 3:
        for mode in (["native", "capped"] if pair % 2 == 0 else ["capped", "native"]):
            caps(mode == "capped")
            await settle(WARM)
            await sample(mode, pair, SAMPLES)
    # Off-line preparation and GPU readback are outside the timed streaming loop.
    stage_chains()
    if not failed:
        await check_uploads()
        await replacements()
    var report := FileAccess.open(folder.path_join("frames.csv"), FileAccess.WRITE)
    report.store_csv_line(["mode","run","frame","frame_ms","gpu_ms","cpu_ms","draws","triangles",
        "texture_bytes","video_bytes","read_bytes","load_submit_ms","side","uploads"])
    for row in rows:
        report.store_csv_line(row)
    report.close()
    restore()
    trial.queue_free()
    batches.clear()
    materials.clear()
    sources.clear()
    await finish(failed)

# Use the game selector for both copies. Only the reference's sampling limit differs.
func compare_sampling(objects: Node):
    var report := FileAccess.open(folder.path_join("sampling.csv"), FileAccess.WRITE)
    report.store_csv_line(["mesh","height","yaw","distance","side","triangles","covered","changed","outside_1px","identical"])
    var control := make_view()
    trial = make_view()
    reference = MultiMeshInstance3D.new()
    control.add_child(reference)
    var tested := 0
    for node in objects.find_children("*", "MultiMeshInstance3D", true, false):
        if not node.is_visible_in_tree() or not node.multimesh or not node.multimesh.mesh:
            continue
        var mesh: Mesh = node.multimesh.mesh
        if not mesh.has_meta("scenery_lod_bias"):
            continue
        var parent: Node = node.get_parent()
        node.reparent(trial)
        candidate = node
        reference.multimesh = candidate.multimesh
        reference.global_transform = candidate.global_transform
        reference.material_override = candidate.material_override
        reference.set_instance_shader_parameter("scenery_texture_side", 16384.0)
        var pivot := (candidate.global_transform * candidate.multimesh.get_instance_transform(0)).origin
        pivot.y = 0.0
        for height in [1440, 1080]:
            control.size = Vector2i(height * 16 / 9, height)
            trial.size = control.size
            for yaw in [0, -45, 45]:
                for distance in [6, 16, 40]:
                    var pose := pilot_pose(pivot, distance, yaw)
                    for view in [trial, control]:
                        view.get_camera_3d().global_transform = pose
                    trial.size_changed.emit()
                    await RenderingServer.frame_post_draw
                    reference.lod_bias = candidate.lod_bias
                    await RenderingServer.frame_post_draw
                    var side := int(candidate.get_instance_shader_parameter("scenery_texture_side"))
                    var a := control.get_texture().get_image()
                    var b := trial.get_texture().get_image()
                    var clip := a.get_used_rect().merge(b.get_used_rect()).grow(4)
                    a = a.get_region(clip)
                    b = b.get_region(clip)
                    var identical := a.get_data() == b.get_data()
                    var diff := compare(a, b)
                    if submitted(reference) != submitted(candidate) or side not in SIDES or diff.y or (side == 1024 and not identical):
                        push_error("Sampling mismatch on %s at %s m, %sp yaw %s" % [mesh.resource_name, distance, height, yaw])
                        failed = true
                    report.store_csv_line([mesh.resource_name, str(height), str(yaw), str(distance), str(side),
                        str(submitted(candidate)), str(diff.x), str(diff.y), str(diff.z), str(identical)])
                    if height == 1440 and yaw == 0:
                        save_pair(a, b, "%s-%s.png" % [mesh.resource_name, distance])
        node.reparent(parent)
        tested += 1
    if tested != 8:
        push_error("Expected eight adaptive batches, saw %d" % tested)
        failed = true
    report.close()
    trial.queue_free()
    control.queue_free()
    await settle(5)

func add_row(mesh: ArrayMesh, row: int):
    var counts := triangle_counts(mesh)
    var box := mesh.get_aabb()
    var camera := trial.get_camera_3d()
    for i in mesh.get_surface_count():
        var mat := mesh.surface_get_material(i) as ShaderMaterial
        if not mat or mat.shader.resource_path.get_file() != "scenery_detail.gdshader":
            failed = true
            return
        if mat in materials:
            continue
        materials.append(mat)
        for prop in PROPS:
            var texture := mat.get_shader_parameter(prop) as Texture2D
            if texture:
                if texture not in sources:
                    sources.append(texture)
                slots.append([materials.find(mat), prop, sources.find(texture)])
    for level in 3:
        var batch := MultiMeshInstance3D.new()
        var multi := MultiMesh.new()
        multi.transform_format = MultiMesh.TRANSFORM_3D
        multi.mesh = mesh
        multi.instance_count = 1
        var scale := 2.5 / box.size.length()
        var center := camera.basis * Vector3((level - 1) * 5, (1 - row) * 2.9, 0)
        multi.set_instance_transform(0, Transform3D(Basis.IDENTITY.scaled(Vector3.ONE * scale), center - box.get_center() * scale))
        batch.multimesh = multi
        # The orthographic projection is 96 pixels/unit. Hold geometry fixed between sampler tests.
        batch.lod_bias = [2.0, 0.6, 0.1][level] / 96.0
        trial.add_child(batch)
        batches.append(batch)
        expected_draws += mesh.get_surface_count()
        expected_triangles += counts[level]

func caps(enabled: bool):
    for i in batches.size():
        batches[i].set_instance_shader_parameter("scenery_texture_side", float(SIDES[i % 3]) if enabled else 1024.0)

func settle(frames: int):
    for frame in frames:
        await RenderingServer.frame_post_draw

func check_near():
    caps(false)
    await settle(4)
    var a := trial.get_texture().get_image()
    caps(true)
    await settle(4)
    var b := trial.get_texture().get_image()
    save_pair(a, b, "mixed.png")
    var near := Rect2i(0, 0, 512, 864)
    if a.get_region(near).get_data() != b.get_region(near).get_data():
        push_error("Other batches changed a full-detail copy")
        failed = true
    if a.get_data() == b.get_data():
        push_error("No visible change from the mixed texture limits")
        failed = true
    for batch in batches:
        batch.set_instance_shader_parameter("winter_batch", true)
    await settle(4)
    var winter := trial.get_texture().get_image()
    if winter.get_data() == b.get_data() or winter.save_png(folder.path_join("winter.png")) != OK:
        push_error("Missing winter finish")
        failed = true
    for batch in batches:
        batch.set_instance_shader_parameter("winter_batch", false)

func memory() -> Array[int]:
    return [RenderingServer.get_rendering_info(RenderingServer.RENDERING_INFO_TEXTURE_MEM_USED),
        RenderingServer.get_rendering_info(RenderingServer.RENDERING_INFO_VIDEO_MEM_USED)]

func sample(mode: String, run_index: int, frames: int):
    var viewport := trial.get_viewport_rid()
    var last := Time.get_ticks_usec()
    for frame in frames:
        var side := 0
        var read := 0
        var cost := 0
        uploads = 0
        if mode in ["resident","replace"]:
            var step := frame / 20
            side = [256, 512, 1024, 256, 1024, 512][step]
            if frame % 20 == 0:
                var start := Time.get_ticks_usec()
                if mode == "replace" or frame == 0:
                    read = upload(side if mode == "replace" else 1024)
                for batch in batches:
                    batch.set_instance_shader_parameter("scenery_texture_side", float(side))
                cost = Time.get_ticks_usec() - start
        await RenderingServer.frame_post_draw
        var now := Time.get_ticks_usec()
        var mem := memory()
        var draws := trial.get_render_info(Viewport.RENDER_INFO_TYPE_VISIBLE, Viewport.RENDER_INFO_DRAW_CALLS_IN_FRAME)
        var triangles := trial.get_render_info(Viewport.RENDER_INFO_TYPE_VISIBLE, Viewport.RENDER_INFO_PRIMITIVES_IN_FRAME)
        if draws != expected_draws or triangles != expected_triangles:
            if not failed:
                push_error("Expected %d draws / %d triangles, saw %d / %d" % [expected_draws, expected_triangles, draws, triangles])
            failed = true
        rows.append([mode, str(run_index), str(frame), str((now - last) / 1000.0),
            str(RenderingServer.viewport_get_measured_render_time_gpu(viewport)),
            str(RenderingServer.viewport_get_measured_render_time_cpu(viewport)), str(draws), str(triangles),
            str(mem[0]), str(mem[1]), str(read), str(cost / 1000.0), str(side), str(uploads)])
        last = now

# Keep compressed blocks and the complete mip tail. Never regenerate mips from decoded pixels.
func stage_chains():
    var report := FileAccess.open(folder.path_join("textures.csv"), FileAccess.WRITE)
    report.store_csv_line(["source","format","width","height","side","bytes"])
    for i in sources.size():
        var image := sources[i].get_image()
        if not image or not image.has_mipmaps():
            push_error("Missing imported mip chain")
            failed = true
            return
        var data := image.get_data()
        var path := folder.path_join("chain-%d.bin" % i)
        var file := FileAccess.open(path, FileAccess.WRITE)
        file.store_buffer(data)
        file.close()
        files.append(path)
        var tails := {}
        for side in SIDES:
            var level := 0
            while maxi(image.get_width(), image.get_height()) >> level > side:
                level += 1
            var offset := image.get_mipmap_offset(level)
            tails[side] = [image.get_width() >> level, image.get_height() >> level, image.get_format(), offset, data.size() - offset]
            report.store_csv_line([str(i), ClassDB.class_get_enum_constants("Image", "Format")[image.get_format()], str(image.get_width()),
                str(image.get_height()), str(side), str(data.size() - offset)])
        sizes.append(tails)
    report.close()

func upload(side: int) -> int:
    loaded.resize(files.size())
    var bytes := 0
    for i in files.size():
        var info: Array = sizes[i][side]
        if loaded[i] and loaded[i].get_width() == info[0] and loaded[i].get_height() == info[1]:
            continue
        var file := FileAccess.open(files[i], FileAccess.READ)
        file.seek(info[3])
        var data := file.get_buffer(info[4])
        file.close()
        bytes += data.size()
        var image := Image.create_from_data(info[0], info[1], true, info[2], data)
        loaded[i] = ImageTexture.create_from_image(image)
        uploads += 1
    for slot in slots:
        materials[slot[0]].set_shader_parameter(slot[1], loaded[slot[2]])
    return bytes

func restore():
    for slot in slots:
        materials[slot[0]].set_shader_parameter(slot[1], sources[slot[2]])
    loaded.clear()

func check_uploads():
    # Readbacks would stall the timed loop. Check the first rendered frame separately.
    caps(false)
    await settle(4)
    var full := trial.get_texture().get_image().get_data()
    for side in [256, 512, 1024, 256, 1024, 512]:
        upload(side)
        await RenderingServer.frame_post_draw
        var sharp := trial.get_texture().get_image().get_data() == full
        if sharp != (side == 1024):
            push_error("Unexpected first frame after uploading %d px mip tails" % side)
            failed = true
    restore()

func replacements():
    for pair in 3:
        for mode in (["resident", "replace"] if pair % 2 == 0 else ["replace", "resident"]):
            restore()
            await settle(WARM)
            await sample(mode, pair, SAMPLES)
