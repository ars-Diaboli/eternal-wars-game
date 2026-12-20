# Rendered terrain and water checks. See docs/papers/map-surfaces-2026-12-20.md.
extends SceneTree

var folder := ""

func _initialize():
    for arg in OS.get_cmdline_user_args():
        if arg.begins_with("--geometry-dir="):
            folder = arg.trim_prefix("--geometry-dir=")
    if not DirAccess.dir_exists_absolute(folder) or DisplayServer.get_name() == "headless":
        quit(1)
        return
    root.gui_disable_input = true
    root.unfocusable = true
    root.content_scale_size = Vector2i(2560, 1440)
    root.content_scale_mode = Window.CONTENT_SCALE_MODE_VIEWPORT
    change_scene_to_file.call_deferred("res://Main.tscn")
    measure()

func settle(count: int):
    for frame in count:
        await RenderingServer.frame_post_draw

func measure():
    await settle(48)
    var camera := root.get_camera_3d()
    if not camera or not camera.has_method("Zoom"):
        push_error("No game camera")
        quit(1)
        return
    var viewport := root.get_viewport_rid()
    RenderingServer.viewport_set_measure_render_time(viewport, true)
    Engine.max_fps = 0
    var report := FileAccess.open(folder.path_join("times.csv"), FileAccess.WRITE)
    report.store_csv_line(["zoom","scale","water_triangles","gpu50","gpu95","draws","primitives","video"])
    for distance in [15, 28, 7]:
        if distance != 15:
            camera.call("Zoom", -24 if distance == 28 else 24)
        await settle(130)
        var triangles := 0
        for node in root.find_children("*", "MeshInstance3D", true, false):
            if node.mesh and node.is_visible_in_tree() and "/Water/" in str(node.get_path()):
                for i in node.mesh.get_surface_count():
                    triangles += node.mesh.surface_get_array_len(i) / 3
        var gpu: Array[float] = []
        for i in 150:
            await RenderingServer.frame_post_draw
            gpu.append(RenderingServer.viewport_get_measured_render_time_gpu(viewport))
        gpu.sort()
        report.store_csv_line([distance,root.scaling_3d_scale,triangles,gpu[74],gpu[142],
            root.get_render_info(Viewport.RENDER_INFO_TYPE_VISIBLE, Viewport.RENDER_INFO_DRAW_CALLS_IN_FRAME),
            root.get_render_info(Viewport.RENDER_INFO_TYPE_VISIBLE, Viewport.RENDER_INFO_PRIMITIVES_IN_FRAME),
            RenderingServer.get_rendering_info(RenderingServer.RENDERING_INFO_VIDEO_MEM_USED)])
        report.flush()
        if root.get_texture().get_image().save_png(folder.path_join(str(distance) + ".png")) != OK or gpu[74] <= 0:
            push_error("Missing image or GPU timing")
            quit(1)
            return
    report.close()
    root.close_requested.emit()
