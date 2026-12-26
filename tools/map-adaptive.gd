# Use the game's settings.json to select the preset and scaling option. Run with
# --disable-vsync --fixed-fps 24 and the map-lighting.gd fixture arguments.
extends "map-lighting.gd"

func run():
    if OS.get_cmdline_user_args().has("--output-720p"):
        size = Vector2i(1280,720)
    elif OS.get_cmdline_user_args().has("--output-900p"):
        size = Vector2i(1440,900)
    else:
        size = Vector2i(1920,1080)
    root.content_scale_size = size
    RenderingServer.viewport_set_measure_render_time(root.get_viewport_rid(), true)
    Engine.max_fps = 0
    await skip(55)
    cam = root.get_camera_3d()
    if not cam or not cam.has_method("Zoom"):
        push_error("Map camera missing")
        quit(1)
        return
    var sky := root.get_node("Main/Game/World/Atmosphere")
    var flies := sky.get_node("Fireflies") as GPUParticles3D
    var fsr := OS.get_cmdline_user_args().has("--expect-fsr2")
    var integrated_auto := OS.get_cmdline_user_args().has("--integrated-auto")
    var preset := 0.75 if OS.get_cmdline_user_args().has("--low") else 1.0
    print("Output ", root.get_texture().get_size(), " scaling mode ", root.scaling_3d_mode)
    check(root.get_texture().get_size() == Vector2(size), "Unexpected output size")
    output = FileAccess.open(folder.path_join("times.csv"), FileAccess.WRITE)
    output.store_csv_line(["distance","gpu50","gpu95","frame50","frame95","scale","hz","counter","draws","shadows","video","mean_ms","fps",
        "visible_primitives","shadow_primitives"])
    var travel_only := OS.get_cmdline_user_args().has("--travel-only")
    for d in ([15] if travel_only else [15,7,28]):
        if d == 7: cam.call("Zoom", 24)
        if d == 28: cam.call("Zoom", -24)
        await skip(36)
        var gpu: Array[float] = []
        var frame: Array[float] = []
        var start := Time.get_ticks_usec()
        var scale := root.scaling_3d_scale
        for i in 48:
            await RenderingServer.frame_post_draw
            gpu.append(RenderingServer.viewport_get_measured_render_time_gpu(root.get_viewport_rid()))
            var now := Time.get_ticks_usec()
            frame.append((now-start)/1000.0)
            start = now
        gpu.sort()
        frame.sort()
        var t := counts()
        var mean_ms := 0.0
        for ms in frame: mean_ms += ms
        mean_ms /= frame.size()
        output.store_csv_line([d,gpu[23],gpu[45],frame[23],frame[45],root.scaling_3d_scale,flies.fixed_fps,
            t.x+t.z,t.y+t.w,t.w,RenderingServer.get_rendering_info(RenderingServer.RENDERING_INFO_VIDEO_MEM_USED),
            mean_ms,1000.0 / mean_ms,t.x,t.z])
        output.flush()
        if scale != root.scaling_3d_scale: print("Scale changed during sampling at ", d)
        if OS.get_cmdline_user_args().has("--expect-lean"):
            print("Fireflies at ", d, " m, emitting ", flies.emitting, " share ", flies.amount_ratio)
            check(flies.fixed_fps == 15 and flies.interpolate, "Particle budget did not respond to pressure")
        if OS.get_cmdline_user_args().has("--fixed-particles"):
            check(flies.fixed_fps == 30, "Particle budget control changed")
        check((root.scaling_3d_mode == Viewport.SCALING_3D_MODE_FSR2) == fsr, "Wrong upscaler")
        check(not fsr or not root.use_taa, "Double temporal AA")
        if integrated_auto:
            check(root.scaling_3d_scale >= 0.75 and root.scaling_3d_scale <= 1.0, "Integrated Auto scale out of range")
        else:
            check(root.scaling_3d_scale <= preset and root.scaling_3d_scale >= 0.5, "Scale out of range")
        check(root.get_texture().get_image().save_png(folder.path_join(str(d)+".png")) == OK, "Capture failed")
        if OS.get_cmdline_user_args().has("--cost-breakdown"):
            await measure_layers(d, ["full", "shadows", "Clutter", "Terrain", "Objects", "restored"])
        if OS.get_cmdline_user_args().has("--forest-costs"):
            await measure_layers(d, ["full", "leaves", "wood", "sway", "Fog", "restored"])
    output.close()
    if travel_only:
        cam = null
        if failed: quit(1)
        else: root.close_requested.emit()
        return
    Input.action_press("camera_forward")
    await skip(8)
    Input.action_release("camera_forward")
    check(root.get_texture().get_image().save_png(folder.path_join("pan.png")) == OK, "Pan capture failed")
    cam.call("FrameCinematic")
    await skip(15)
    check(root.scaling_3d_mode == Viewport.SCALING_3D_MODE_BILINEAR and root.scaling_3d_scale == preset, "Cinematic resolution")
    check(flies.fixed_fps == 30, "Cinematic particle rate")
    check(root.get_texture().get_image().save_png(folder.path_join("cinematic.png")) == OK, "Cinematic capture failed")
    for arg in OS.get_cmdline_user_args():
        if arg.begins_with("--compare-forest="):
            compare_forest(arg.trim_prefix("--compare-forest="))
    cam = null
    if failed: quit(1)
    else: root.close_requested.emit()

# Compare only after timing the whole sequence. Keep the 720p map area
# clear of the HUD, live FPS display and minimap.
# Also inspect the images for local silhouette changes and wind displacement.
func compare_forest(reference: String):
    if size != Vector2i(1280,720) or reference == folder:
        check(false, "Compare 720p forest captures against a separate run")
        return
    var play := Rect2i(120, 35, 930, 510)
    for shot in ["7", "15", "28", "pan", "cinematic"]:
        var a := Image.load_from_file(reference.path_join(shot + ".png"))
        var b := Image.load_from_file(folder.path_join(shot + ".png"))
        if not a or not b or a.get_size() != size or b.get_size() != size:
            check(false, "Missing or mismatched forest reference for " + shot)
            continue
        a = a.get_region(play)
        b = b.get_region(play)
        a.convert(Image.FORMAT_RGB8)
        b.convert(Image.FORMAT_RGB8)
        var left := a.get_data()
        var right := b.get_data()
        var changed := 0
        var total := 0
        for i in range(0, left.size(), 3):
            var r := absi(left[i] - right[i])
            var g := absi(left[i+1] - right[i+1])
            var blue := absi(left[i+2] - right[i+2])
            total += r + g + blue
            if maxi(r, maxi(g, blue)) > 8: changed += 1
        var pixels := play.get_area()
        print("Forest ", shot, " mean absolute RGB error /255 ", total / (3.0 * pixels),
            " pixels over 8 ", changed, "/", pixels)

# Use Fixed scaling on a revealed landscape. Differences include overdraw and
# shadow interactions, so the times saved by hiding layers are not additive.
func measure_layers(distance: int, stages: Array):
    var sun := root.get_node("Main/Game/Sun") as DirectionalLight3D
    var level := root.get_node("Main/Game/World/Level0")
    var scale := root.scaling_3d_scale
    var shadows := sun.shadow_enabled
    for stage in stages:
        var layer: Node3D
        var trees := {}
        var sway := {}
        if stage == "shadows":
            sun.shadow_enabled = false
        elif stage in ["leaves", "wood", "sway"]:
            isolate_trees(level.get_node("Objects"), stage, trees, sway)
        elif stage != "full" and stage != "restored":
            layer = level.get_node_or_null(stage) as Node3D
            if not layer or not layer.is_visible_in_tree():
                check(false, "Missing visible layer " + stage)
                continue
            layer.visible = false
        await skip(12)
        var gpu: Array[float] = []
        for i in 24:
            await RenderingServer.frame_post_draw
            gpu.append(RenderingServer.viewport_get_measured_render_time_gpu(root.get_viewport_rid()))
            check(root.scaling_3d_scale == scale, "Use Fixed scaling for layer timings")
        gpu.sort()
        print("Layer ", distance, " ", stage, " GPU ms ", (gpu[11] + gpu[12]) * 0.5, " counts ", counts())
        sun.shadow_enabled = shadows
        if layer: layer.visible = true
        for batch in trees: batch.mesh = trees[batch]
        for material in sway: material.set_shader_parameter("sway", sway[material])

# Two-surface tree batches use wood first and leaves second, including their
# separate shadow draws. Preserve the surviving surface's original LODs.
func isolate_trees(objects: Node, stage: String, trees: Dictionary, sway: Dictionary):
    var replacements := {}
    for node in objects.find_children("*", "MultiMeshInstance3D", true, false):
        if not node.is_visible_in_tree() or not node.multimesh: continue
        var batch := node.multimesh as MultiMesh
        var mesh := batch.mesh as ArrayMesh
        if not mesh or mesh.get_surface_count() != 2 or not mesh.resource_name.begins_with("tree_"): continue
        if stage == "sway":
            for i in 2:
                var material := mesh.surface_get_material(i) as ShaderMaterial
                if not material or sway.has(material): continue
                var amount = material.get_shader_parameter("sway")
                if amount == null: continue
                sway[material] = amount
                material.set_shader_parameter("sway", 0.0)
        else:
            if not replacements.has(mesh):
                var surfaces: Array = mesh.get("_surfaces")
                surfaces.remove_at(1 if stage == "leaves" else 0)
                var trial := ArrayMesh.new()
                trial.set("_surfaces", surfaces)
                replacements[mesh] = trial
            trees[batch] = mesh
            batch.mesh = replacements[mesh]
    check(not trees.is_empty() or not sway.is_empty(), "No tree batches for " + stage)
