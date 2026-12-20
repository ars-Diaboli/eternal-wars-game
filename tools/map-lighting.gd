# High, native Forward+ at --fixed-fps 24 --disable-vsync. Use a fully revealed
# landscape with space to pan forward and an existing --geometry-dir after --.
extends SceneTree

var folder: String
var cam: Camera3D
var output: FileAccess
var size := Vector2i(2560,1440)
var failed := false

func _initialize():
    for arg in OS.get_cmdline_user_args():
        if arg.begins_with("--geometry-dir="):
            folder = arg.trim_prefix("--geometry-dir=")
    if not DirAccess.dir_exists_absolute(folder):
        push_error("Provide --geometry-dir=<existing directory>")
        quit(1)
        return
    root.gui_disable_input = true
    root.unfocusable = true
    root.content_scale_size = size
    root.content_scale_aspect = Window.CONTENT_SCALE_ASPECT_KEEP
    root.content_scale_mode = Window.CONTENT_SCALE_MODE_VIEWPORT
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

func skip(n: int):
    for frame in n:
        await RenderingServer.frame_post_draw

# --show-light-history darkens only accepted samples. Change the lens each
# frame for a reference with no history, even with threaded rendering.
func brightness() -> float:
    var image := root.get_texture().get_image()
    var total := 0.0
    for y in range(size.y / 4, size.y * 3 / 4, 8):
        for x in range(size.x / 4, size.x * 3 / 4, 8):
            total += image.get_pixel(x, y).get_luminance()
    return total

func check_history():
    await skip(30)
    var still := brightness()
    Input.action_press("camera_forward")
    await skip(5)
    var moving := brightness()
    Input.action_release("camera_forward")
    for i in 6:
        cam.fov += 0.1
        await skip(1)
    var cut := brightness()
    print("History mask brightness, still / moving / cut: ", still, " / ", moving, " / ", cut)
    check(still < cut * 0.65 and moving < cut * 0.98, "Missing reprojection or stale history after lens change")

# Compare the actual visible and shadow materials independently of the source table.
func check_leaves():
    var colour := {}
    var shadow := {}
    for node in root.find_children("*", "MultiMeshInstance3D", true, false):
        if not node.multimesh or not node.multimesh.mesh: continue
        var mesh: Mesh = node.multimesh.mesh
        for i in mesh.get_surface_count():
            var mat := mesh.surface_get_material(i) as ShaderMaterial
            if not mat or not mat.shader: continue
            var first = mat.get_shader_parameter("leaf_mips_1_4")
            if first == null or first.x <= 0.0: continue
            var key: String = mat.get_shader_parameter("albedo_texture").resource_path
            var bank := shadow if mat.shader.resource_path.ends_with("/tree_leaf_shadow.gdshader") else colour
            bank[key] = [first, mat.get_shader_parameter("leaf_mips_5_8")]
    print("Leaf coverage textures, visible / depth: ", colour.size(), " / ", shadow.size())
    if OS.get_cmdline_user_args().has("--legacy-leaf-mips"):
        check(colour.is_empty() and shadow.is_empty(), "Leaf control unexpectedly active")
    else:
        check(not colour.is_empty() and not shadow.is_empty(), "No calibrated foliage")
        for key in shadow:
            check(colour.has(key) and colour[key] == shadow[key], "Mismatched depth coverage for " + key)

func temporal_aa() -> bool:
    var detail := cam.get_node_or_null("MapDetail") as CanvasLayer
    return root.use_taa and detail != null and detail.visible

func run():
    await skip(46)
    cam = root.get_camera_3d()
    if not cam or not cam.has_method("Zoom") or not root.has_node("Main/Game/World/Level0/Objects"):
        push_error("Map camera missing")
        quit(1)
        return
    check(RenderingServer.get_current_rendering_method() == "forward_plus", "Expected Forward+")
    check(root.scaling_3d_scale == 1.0 and root.get_texture().get_size() == Vector2(size) and root.mesh_lod_threshold > 0,"Bad resolution/LOD")
    var sky := root.get_node("Main/Game/World/Atmosphere")
    var sun := root.get_node("Main/Game/Sun") as DirectionalLight3D
    var ao := not OS.get_cmdline_user_args().has("--native-ssao")
    var contact := not OS.get_cmdline_user_args().has("--no-contact-shadows")
    var taa := not OS.get_cmdline_user_args().has("--no-map-taa")
    check(temporal_aa() == taa, "Unexpected temporal AA setting")
    check((cam.compositor != null) == ao and cam.environment.ssao_enabled != ao, "Wrong occlusion pass")
    check(sun.shadow_contact_shadows_allow == contact, "Wrong contact pass")
    check(cam.environment.volumetric_fog_temporal_reprojection_enabled, "Mist history unavailable")
    print("GTAO ", ao, " contact ", contact, " Hi-Z ", root.use_occlusion_culling)
    print("Capture ",root.get_texture().get_size()," scale ",root.scaling_3d_scale," LOD ",root.mesh_lod_threshold," FOV ",cam.fov)

    if OS.get_cmdline_user_args().has("--show-light-history"):
        await check_history()
        if failed: quit(1)
        else: root.close_requested.emit()
        return

    RenderingServer.viewport_set_measure_render_time(root.get_viewport_rid(),true)
    Engine.max_fps=0
    var vp:=root.get_viewport_rid()
    output=FileAccess.open(folder.path_join("times.csv"),FileAccess.WRITE)
    output.store_csv_line(["distance","gpu50","gpu95","cpu50","cpu95","frame50","frame95","counter","draws","shadows","video"])
    var compare := OS.get_cmdline_user_args().has("--full-zoom-check")
    for d in ([15,7,28] if compare else [15,28]):
        if d == 7: cam.call("Zoom", 24)
        if d == 28: cam.call("Zoom", -24)
        await skip(80)
        if d == 15 and OS.get_cmdline_user_args().has("--check-leaves"): check_leaves()
        var tilt := rad_to_deg(acos(cam.global_basis.z.y))
        var expected: float = 30.0 - 15.0*(d-7)/21.0
        check(absf(tilt-expected)<0.001,"Camera moved")
        var gpu:Array[float]=[]
        var cpu:Array[float]=[]
        var frame:Array[float]=[]
        var start:=Time.get_ticks_usec()
        for i in 150:
            await RenderingServer.frame_post_draw
            gpu.append(RenderingServer.viewport_get_measured_render_time_gpu(vp))
            cpu.append(RenderingServer.viewport_get_measured_render_time_cpu(vp)+RenderingServer.get_frame_setup_time_cpu())
            var now:=Time.get_ticks_usec()
            frame.append((now-start)/1000.0)
            start=now
        gpu.sort()
        cpu.sort()
        frame.sort()
        var t:=counts()
        output.store_csv_line([d,gpu[74],gpu[142],cpu[74],cpu[142],frame[74],frame[142],t.x+t.z,t.y+t.w,t.w,RenderingServer.get_rendering_info(RenderingServer.RENDERING_INFO_VIDEO_MEM_USED)])
        output.flush()
        var img := root.get_texture().get_image()
        check(img.save_png(folder.path_join(str(d)+".png")) == OK, "Could not save frame")
        if compare:
            await skip(1)
            check(root.get_texture().get_image().save_png(folder.path_join(str(d)+"-next.png")) == OK, "Could not save wind frame")
    output.close()
    Input.action_press("camera_forward")
    if compare:
        for i in [3,6,9]:
            await skip(3)
            check(root.get_texture().get_image().save_png(folder.path_join("pan%d.png" % i)) == OK, "Pan capture failed")
    else:
        await skip(9)
    check(is_equal_approx(cam.environment.volumetric_fog_temporal_reprojection_amount, 0.65), "No moving mist weight")
    Input.action_release("camera_forward")
    await skip(16)
    check(is_equal_approx(cam.environment.volumetric_fog_temporal_reprojection_amount, 0.9), "No settled mist weight")
    sky.set("Enabled", false)
    await skip(4)
    check(cam.compositor == null and not temporal_aa() and not sun.shadow_contact_shadows_allow and not cam.environment.volumetric_fog_enabled, "Effects still active")
    sky.set("Enabled", true)
    await skip(8)
    check((cam.compositor != null) == ao and sun.shadow_contact_shadows_allow == contact and temporal_aa() == taa, "Could not restore effects")
    cam.call("FrameCinematic")
    await skip(42)
    check(cam.fov < 40.0, "Cinematic view missing")
    check(root.get_texture().get_image().save_png(folder.path_join("cinematic.png")) == OK, "Could not save cinematic view")
    cam=null
    if failed: quit(1)
    else: root.close_requested.emit()
