# Use a revealed settlement with --cached-shadows, --geometry-dir and --disable-vsync --fixed-fps 24.
# Add --static-shadows for the wider forest comparison. Both paths use identical poses.
extends SceneTree

var folder: String
var failed := false
var report: FileAccess
var viewport: RID
var short_run := false

func _initialize():
    short_run = OS.get_cmdline_user_args().has("--short-samples")
    for arg in OS.get_cmdline_user_args():
        if arg.begins_with("--geometry-dir="):
            folder = arg.trim_prefix("--geometry-dir=")
    if not DirAccess.dir_exists_absolute(folder):
        push_error("Use --geometry-dir=<existing directory>")
        quit(1)
        return
    root.gui_disable_input = true
    root.unfocusable = true
    root.content_scale_size = Vector2i(2560, 1440)
    root.content_scale_aspect = Window.CONTENT_SCALE_ASPECT_KEEP
    root.content_scale_mode = Window.CONTENT_SCALE_MODE_VIEWPORT
    change_scene_to_file.call_deferred("res://Main.tscn")
    run()

func wait_frames(n: int):
    for frame in n:
        await RenderingServer.frame_post_draw

func check(ok: bool, message: String):
    if not ok:
        push_error(message)
        failed = true

func cached_draws(objects: Node) -> Array:
    var draws := []
    for node in objects.find_children("StaticShadow*", "MeshInstance3D", true, false):
        if node.is_visible_in_tree() and node.mesh:
            draws.append(node)
    return draws

func switch_casting(draws: Array, replay: bool):
    for node in draws:
        node.visible = replay
        node.get_parent().cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF if replay else GeometryInstance3D.SHADOW_CASTING_SETTING_ON

func sample(distance: int, mode: String, copies: int, size: int):
    await wait_frames(15 if short_run else 40)
    var gpu: Array[float] = []
    var cpu: Array[float] = []
    var frames: Array[float] = []
    var start := Time.get_ticks_usec()
    var samples := 60 if short_run else 150
    for i in samples:
        await RenderingServer.frame_post_draw
        var now := Time.get_ticks_usec()
        frames.append((now - start) / 1000.0)
        start = now
        gpu.append(RenderingServer.viewport_get_measured_render_time_gpu(viewport))
        cpu.append(RenderingServer.viewport_get_measured_render_time_cpu(viewport) + RenderingServer.get_frame_setup_time_cpu())
    gpu.sort()
    cpu.sort()
    frames.sort()
    var draws := root.get_render_info(Viewport.RENDER_INFO_TYPE_SHADOW, Viewport.RENDER_INFO_DRAW_CALLS_IN_FRAME)
    var raw := root.get_render_info(Viewport.RENDER_INFO_TYPE_SHADOW, Viewport.RENDER_INFO_PRIMITIVES_IN_FRAME)
    var median := samples / 2 - 1
    var p95 := ceili(samples * 0.95) - 1
    report.store_csv_line([distance, mode, copies, size, gpu[median], gpu[p95], cpu[median], frames[median], frames[p95], draws, raw,
        RenderingServer.get_rendering_info(RenderingServer.RENDERING_INFO_VIDEO_MEM_USED)])
    report.flush()

func run():
    await wait_frames(46)
    var cam := root.get_camera_3d()
    var objects := root.get_node_or_null("Main/Game/World/Level0/Objects")
    if not cam or not cam.has_method("Zoom") or not objects:
        push_error("No game camera")
        quit(1)
        return
    check(root.scaling_3d_scale == 1.0 and root.get_texture().get_size() == Vector2(2560, 1440), "Expected native 1440p")
    viewport = root.get_viewport_rid()
    RenderingServer.viewport_set_measure_render_time(viewport, true)
    Engine.max_fps = 0
    report = FileAccess.open(folder.path_join("times.csv"), FileAccess.WRITE)
    report.store_csv_line(["zoom","mode","copies","atlas_bytes","gpu50","gpu95","cpu50","frame50","frame95","shadow_draws","raw_shadow_counter","video"])
    for distance in [15, 28]:
        if distance == 28:
            cam.call("Zoom", -24)
        if short_run:
            await wait_frames(80 if distance == 15 else 45)
        else:
            await wait_frames(360 if distance == 15 else 150)
        var tilt := rad_to_deg(acos(cam.global_basis.z.y))
        check(absf(tilt - (30.0 - 15.0 * (distance - 7) / 21.0)) < 0.001, "Wrong zoom")
        var draws := cached_draws(objects)
        check(not draws.is_empty(), "No cached batches")
        var copies := 0
        var size := 0
        for node in draws:
            var owner: MultiMeshInstance3D = node.get_parent()
            check(owner.cast_shadow == 0 and node.cast_shadow == 3 and node.lod_bias == owner.lod_bias, "Caster mismatch")
            var depth: Texture2D = node.mesh.surface_get_material(0).get_shader_parameter("static_depth")
            size += depth.get_width() * depth.get_height() * 2
            copies += owner.multimesh.visible_instance_count
        check(size <= 67108864, "Atlas budget exceeded")
        var modes := ["full1", "cache1", "cache2", "full2"]
        if OS.get_cmdline_user_args().has("--cache-first"):
            modes = ["cache1", "full1", "full2", "cache2"]
        for mode in modes:
            switch_casting(draws, mode.begins_with("cache"))
            await sample(distance, mode, copies, size)
        paused = true
        Engine.time_scale = 0.0
        for mode in ["full", "cache"]:
            switch_casting(draws, mode == "cache")
            await wait_frames(10)
            var img := root.get_texture().get_image()
            check(img.save_png(folder.path_join(str(distance) + mode + ".png")) == OK, "Capture failed")
        check(cached_draws(objects) == draws, "Cache changed during timed runs")
        paused = false
        Engine.time_scale = 1.0
    report.close()
    cam.call("Zoom", 24)
    await wait_frames(32 if short_run else 60)
    check(cached_draws(objects).is_empty(), "Close camera still replaying")
    cam.call("Zoom", -24)
    var reentry := Time.get_ticks_usec()
    var first := 0.0
    var settled := 0.0
    var count := 0
    for frame in (80 if short_run else 360):
        await wait_frames(1)
        var current := cached_draws(objects).size()
        if current > count:
            settled = (Time.get_ticks_usec() - reentry) / 1000.0
            if count == 0:
                first = settled
            count = current
    print("Shadow re-entry: first %.1f ms, last %.1f ms, %s batches" % [first, settled, count])
    check(not cached_draws(objects).is_empty(), "No cache after re-entry")
    cam.call("FrameCinematic")
    await wait_frames(32 if short_run else 60)
    check(cached_draws(objects).is_empty(), "Cinematic camera still replaying")
    if failed:
        quit(1)
    else:
        root.close_requested.emit()
