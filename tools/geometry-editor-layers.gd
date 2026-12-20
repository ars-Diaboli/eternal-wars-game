# Isolate editor GPU costs at one settled camera. Never use these frames for the paint budget.
extends SceneTree

var folder := ""

func _initialize():
    for arg in OS.get_cmdline_user_args():
        if arg.begins_with("--geometry-dir="):
            folder = arg.get_slice("=", 1)
    if not DirAccess.dir_exists_absolute(folder) or FileAccess.file_exists(folder.path_join("layers.csv")) or DisplayServer.get_name() == "headless":
        push_error("Provide a fresh capture directory and a renderer")
        quit(1)
        return
    root.gui_disable_input = true
    root.unfocusable = true
    Engine.max_fps = 0
    change_scene_to_file.call_deferred("res://Main.tscn")
    measure()

func measure():
    for frame in 10:
        await RenderingServer.frame_post_draw
    var world := root.get_node_or_null("Main/World")
    if not world:
        push_error("Expected an open editor world")
        quit(1)
        return
    # Skip only the untimed deferred construction frames on slow GPUs.
    root.disable_3d = true
    for frame in 3000:
        if world.get("BuildingLater") == false:
            break
        await process_frame
    root.disable_3d = false
    if world.get("BuildingLater") != false or not world.has_node("Level0/Objects"):
        push_error("Editor map did not settle")
        quit(1)
        return
    var level := world.get_node("Level0")
    var workspace := root.get_node_or_null("Main/Ui/Workspace")
    if not workspace or not workspace.has_method("SetExportingPicture"):
        push_error("Expected the editor picture export controls")
        quit(1)
        return
    var nature: Array[MultiMeshInstance3D] = []
    for node in level.get_node("Objects").find_children("*", "MultiMeshInstance3D", true, false):
        if node.is_visible_in_tree() and node.multimesh and node.multimesh.mesh:
            var label: String = node.multimesh.mesh.resource_name
            if label.get_slice("_", 0) in ["obstacle", "scenery", "tree", "shrub", "deadtree", "rural", "building"]:
                nature.append(node)
    if nature.is_empty():
        push_error("Expected obstacle and scenery batches")
        quit(1)
        return
    var viewport := root.get_viewport_rid()
    RenderingServer.viewport_set_measure_render_time(viewport, true)
    for frame in 48:
        await RenderingServer.frame_post_draw
    paused = true
    Engine.time_scale = 0.0
    var output := FileAccess.open(folder.path_join("layers.csv"), FileAccess.WRITE)
    if not output:
        push_error("Cannot write layers.csv")
        quit(1)
        return
    output.store_csv_line(["stage","draws","primitives","gpu_p50_ms","gpu_p95_ms","cpu_p50_ms","cpu_p95_ms"])
    var camera := root.get_camera_3d()
    print("Editor ", RenderingServer.get_video_adapter_name(), " ", root.get_texture().get_size(),
        " scale ", root.scaling_3d_scale, " pose ", camera.global_transform)
    var original := Vector2i.ZERO
    for stage in ["full", "no_terrain", "no_clutter", "no_nature", "terrain_only", "no_level", "export", "restored"]:
        # A second camera sees the entire world. It must restore hidden copies, even in
        # regions outside the editor camera, then restore the exact original submission.
        if stage in ["export", "restored"]:
            workspace.call("SetExportingPicture", stage == "export")
        level.get_node("Terrain").visible = stage not in ["no_terrain", "no_level"]
        level.get_node("Clutter").visible = stage not in ["no_clutter", "terrain_only", "no_level"]
        level.get_node("Objects").visible = stage not in ["terrain_only", "no_level"]
        for node in nature:
            node.visible = stage != "no_nature"
        for frame in 12:
            await RenderingServer.frame_post_draw
        var gpu: Array[float] = []
        var cpu: Array[float] = []
        for frame in 60:
            await RenderingServer.frame_post_draw
            gpu.append(RenderingServer.viewport_get_measured_render_time_gpu(viewport))
            cpu.append(RenderingServer.viewport_get_measured_render_time_cpu(viewport) + RenderingServer.get_frame_setup_time_cpu())
        gpu.sort()
        cpu.sort()
        var counts := Vector2i(root.get_render_info(Viewport.RENDER_INFO_TYPE_VISIBLE, Viewport.RENDER_INFO_DRAW_CALLS_IN_FRAME),
            root.get_render_info(Viewport.RENDER_INFO_TYPE_VISIBLE, Viewport.RENDER_INFO_PRIMITIVES_IN_FRAME))
        if stage == "full":
            original = counts
        if gpu[0] <= 0 or cpu[0] <= 0 or (stage == "restored" and counts != original) or (stage == "no_nature" and counts.y >= original.y) or (stage == "export" and counts.y <= original.y):
            push_error("Invalid render samples or changed submissions at " + stage)
            quit(1)
            return
        output.store_csv_line([stage, counts.x, counts.y, gpu[29], gpu[56], cpu[29], cpu[56]])
        output.flush()
        if root.get_texture().get_image().save_png(folder.path_join(stage + ".png")) != OK:
            push_error("Could not save " + stage)
            quit(1)
            return
    output.close()
    Engine.time_scale = 1.0
    paused = false
    await process_frame
    quit()
