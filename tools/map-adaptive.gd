# Use the game's settings.json to select the preset and scaling option. Run with
# --disable-vsync --fixed-fps 24 and the map-lighting.gd fixture arguments.
extends "map-lighting.gd"

func run():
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
    var preset := 0.75 if OS.get_cmdline_user_args().has("--low") else 1.0
    print("Output ", root.get_texture().get_size(), " scaling mode ", root.scaling_3d_mode)
    check(root.get_texture().get_size() == Vector2(size), "Unexpected output size")
    output = FileAccess.open(folder.path_join("times.csv"), FileAccess.WRITE)
    output.store_csv_line(["distance","gpu50","gpu95","frame50","frame95","scale","hz","counter","draws","shadows","video"])
    for d in [15,7,28]:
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
        output.store_csv_line([d,gpu[23],gpu[45],frame[23],frame[45],root.scaling_3d_scale,flies.fixed_fps,
            t.x+t.z,t.y+t.w,t.w,RenderingServer.get_rendering_info(RenderingServer.RENDERING_INFO_VIDEO_MEM_USED)])
        output.flush()
        if scale != root.scaling_3d_scale: print("Scale changed during sampling at ", d)
        if OS.get_cmdline_user_args().has("--expect-lean"):
            print("Fireflies at ", d, " m, emitting ", flies.emitting, " share ", flies.amount_ratio)
            check(flies.fixed_fps == 15 and flies.interpolate, "Particle budget did not respond to pressure")
        if OS.get_cmdline_user_args().has("--fixed-particles"):
            check(flies.fixed_fps == 30, "Particle budget control changed")
        check((root.scaling_3d_mode == Viewport.SCALING_3D_MODE_FSR2) == fsr, "Wrong upscaler")
        check(not fsr or not root.use_taa, "Double temporal AA")
        check(root.scaling_3d_scale <= preset and root.scaling_3d_scale >= 0.5, "Scale out of range")
        check(root.get_texture().get_image().save_png(folder.path_join(str(d)+".png")) == OK, "Capture failed")
    output.close()
    Input.action_press("camera_forward")
    await skip(8)
    Input.action_release("camera_forward")
    check(root.get_texture().get_image().save_png(folder.path_join("pan.png")) == OK, "Pan capture failed")
    cam.call("FrameCinematic")
    await skip(15)
    check(root.scaling_3d_mode == Viewport.SCALING_3D_MODE_BILINEAR and root.scaling_3d_scale == preset, "Cinematic resolution")
    check(flies.fixed_fps == 30, "Cinematic particle rate")
    check(root.get_texture().get_image().save_png(folder.path_join("cinematic.png")) == OK, "Cinematic capture failed")
    cam = null
    if failed: quit(1)
    else: root.close_requested.emit()
