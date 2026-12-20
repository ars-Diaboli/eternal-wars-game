# Isolate actual editor submissions. Godot 4.8 counts a surface with LODs once
# even when a MultiMesh draws many copies. See docs/technical/geometry.md.
extends SceneTree

const LAYER := 1 << 18
var folder := ""

func _initialize():
    for arg in OS.get_cmdline_user_args():
        if arg.begins_with("--geometry-dir="):
            folder = arg.get_slice("=", 1)
    if not DirAccess.dir_exists_absolute(folder) or DisplayServer.get_name() == "headless":
        push_error("Provide --geometry-dir=<existing absolute path> and a renderer")
        quit(1)
        return
    root.gui_disable_input = true
    root.unfocusable = true
    change_scene_to_file.call_deferred("res://Main.tscn")
    measure()

func primitives() -> int:
    return root.get_render_info(Viewport.RENDER_INFO_TYPE_VISIBLE, Viewport.RENDER_INFO_PRIMITIVES_IN_FRAME)

func families() -> Array[String]:
    var stems: Array[String] = []
    var table := FileAccess.open(get_script().resource_path.get_base_dir().path_join("../docs/papers/geometry-targets-2026-12-19.csv"), FileAccess.READ)
    while not table.eof_reached():
        var row := table.get_csv_line()
        if row.size() >= 2 and row[1] in ["tree", "deadtree", "shrub", "pickup"]:
            stems.append(row[0].get_file().get_basename() + "_")
    return stems

func measure():
    # Allow the editor to populate the opening view. Hold its actual camera
    # and projection, the fitted batch bounds, materials and hysteresis state.
    for frame in 180:
        await RenderingServer.frame_post_draw
    paused = true
    var camera := root.get_camera_3d()
    var mask := camera.cull_mask
    camera.cull_mask = LAYER
    for frame in 2:
        await RenderingServer.frame_post_draw
    var empty := primitives()
    var report := FileAccess.open(folder.path_join("instances.csv"), FileAccess.WRITE)
    report.store_csv_line(["model", "copies", "reported", "single", "weighted", "adaptive"])
    var groups := 0
    var total := 0
    var stems := families()
    for node in root.find_children("*", "MultiMeshInstance3D", true, false):
        var multi: MultiMesh = node.multimesh
        if not node.is_visible_in_tree() or not multi or not multi.mesh or not (node.layers & mask):
            continue
        var model := multi.mesh.resource_name
        if not stems.any(func(stem): return model.begins_with(stem)):
            continue
        var copies := multi.visible_instance_count if multi.visible_instance_count >= 0 else multi.instance_count
        if not copies or not in_view(camera, multi.custom_aabb.grow(node.extra_cull_margin)):
            continue
        var layers: int = node.layers
        node.layers = LAYER
        await RenderingServer.frame_post_draw
        var reported := primitives() - empty
        # The custom bounds stay fixed so the renderer makes the same LOD choice.
        multi.visible_instance_count = 1
        await RenderingServer.frame_post_draw
        var single := primitives() - empty
        multi.visible_instance_count = copies
        node.layers = layers
        if reported == 0 and single == 0:
            continue
        if single <= 0 or reported < single or reported > copies * single or not multi.custom_aabb.has_volume():
            push_error("Unexpected instance count or changing bounds for " + model)
            quit(1)
            return
        report.store_csv_line([model, str(copies), str(reported), str(single), str(single * copies), str(multi.mesh.has_meta("scenery_lod_bias"))])
        total += single * copies
        groups += 1
    camera.cull_mask = mask
    report.close()
    print("Geometry instances: ", groups, " batches, ", total, " primitives")
    paused = false
    await process_frame
    if groups == 0:
        quit(1)
    else:
        root.close_requested.emit()

func in_view(camera: Camera3D, box: AABB) -> bool:
    for plane in camera.get_frustum():
        if plane.is_point_over(box.get_support(-plane.normal)):
            return false
    return true
