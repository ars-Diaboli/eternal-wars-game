# Matched snapshots of the live sparse grove. Run via geometry-baseline.ps1.
extends SceneTree

var folder: String
var failed := false
var output: FileAccess
var reference: MultiMeshInstance3D
var candidate: MultiMeshInstance3D

func _initialize():
    for arg in OS.get_cmdline_user_args():
        if arg.begins_with("--geometry-dir="):
            folder = arg.get_slice("=", 1)
    if not DirAccess.dir_exists_absolute(folder) or DisplayServer.get_name() == "headless":
        push_error("Use geometry-baseline.ps1 with a renderer")
        quit(1)
        return
    root.gui_disable_input = true
    root.unfocusable = true
    change_scene_to_file.call_deferred("res://Main.tscn")
    run()

func make_view() -> MultiMeshInstance3D:
    var view := SubViewport.new()
    view.own_world_3d = true
    view.transparent_bg = true
    view.render_target_update_mode = SubViewport.UPDATE_ALWAYS
    root.add_child(view)
    view.add_child(Camera3D.new())
    var light := DirectionalLight3D.new()
    light.rotation_degrees = Vector3(-60, -35, 0)
    view.add_child(light)
    var sample := MultiMeshInstance3D.new()
    view.add_child(sample)
    return sample

func run():
    for frame in 28:
        await RenderingServer.frame_post_draw
    if not root.has_node("Main/Game/World/Level0/Objects"):
        push_error("Sparse grove did not load")
        quit(1)
        return
    paused = true
    output = FileAccess.open(folder.path_join("pilots.csv"), FileAccess.WRITE)
    output.store_csv_line(["mesh", "height", "yaw", "distance", "side_px", "full", "submitted", "covered", "changed", "outside_1px"])
    reference = make_view()
    candidate = make_view()
    reference.get_viewport().mesh_lod_threshold = 0.0
    var pilots := 0
    for node in root.get_node("Main/Game/World/Level0/Objects").find_children("*", "MultiMeshInstance3D", true, false):
        if not node.is_visible_in_tree() or not node.multimesh or not node.multimesh.mesh:
            continue
        var name: String = node.multimesh.mesh.resource_name
        if not (name.begins_with("obstacle_") or name.begins_with("scenery_")):
            continue
        if node.multimesh.visible_instance_count != 1:
            push_error("Expected one visible copy per model")
            quit(1)
            return
        pilots += 1
        await measure(node)
    output.close()
    if failed or pilots != 9:
        push_error("Check the nine pilot comparisons")
        quit(1)
    else:
        paused = false
        root.close_requested.emit()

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
    for sample in [reference, candidate]:
        sample.multimesh = node.multimesh
        sample.global_transform = node.global_transform
        sample.material_override = node.material_override
        sample.lod_bias = node.lod_bias
    for height in [1440, 1080]:
        var size := Vector2i(height * 16 / 9, height)
        reference.get_viewport().size = size
        candidate.get_viewport().size = size
        for yaw in [0, -45, 45]:
            for distance in [6, 16, 40]:
                var tilt := deg_to_rad(30.0 - (distance - 6.0) * 15.0 / 34.0)
                var offset := Vector3(0, cos(tilt), sin(tilt)).rotated(Vector3.UP, deg_to_rad(yaw))
                for sample in [reference, candidate]:
                    sample.get_viewport().get_camera_3d().look_at_from_position(pivot + distance * offset, pivot)
                await RenderingServer.frame_post_draw
                var count := submitted(candidate)
                if submitted(reference) != full or count <= 0 or count > full or (distance == 6 and count != full):
                    push_error("Unexpected count %s at %s m: %s vs %s" % [mesh.resource_name, distance, count, full])
                    failed = true
                var camera := candidate.get_viewport().get_camera_3d()
                var bounds := Rect2(camera.unproject_position(points[0]), Vector2.ZERO)
                for point in points:
                    bounds = bounds.expand(camera.unproject_position(point))
                var clip := Rect2i(bounds.grow(12))
                if not Rect2i(Vector2i.ZERO, size).encloses(clip):
                    push_error("Pilot out of frame: " + mesh.resource_name)
                    failed = true
                    continue
                var a := reference.get_viewport().get_texture().get_image().get_region(clip)
                var b := candidate.get_viewport().get_texture().get_image().get_region(clip)
                var diff := compare(a, b)
                if (distance == 16 and diff.z > 0) or (distance == 6 and diff.y > 0):
                    push_error("Silhouette exceeded tolerance for %s at %s m, %sp yaw %s" % [mesh.resource_name, distance, height, yaw])
                    failed = true
                output.store_csv_line([mesh.resource_name, str(height), str(yaw), str(distance),
                    "%.2f" % sqrt(bounds.get_area()), str(full), str(count), str(diff.x), str(diff.y), str(diff.z)])
                if yaw == 0 and height == 1440:
                    var image := Image.create_empty(clip.size.x * 2, clip.size.y, false, a.get_format())
                    image.blit_rect(a, Rect2i(Vector2i.ZERO, clip.size), Vector2i.ZERO)
                    image.blit_rect(b, Rect2i(Vector2i.ZERO, clip.size), Vector2i(clip.size.x, 0))
                    if image.save_png(folder.path_join("%s-%s.png" % [mesh.resource_name, distance])) != OK:
                        failed = true

func submitted(sample: MultiMeshInstance3D) -> int:
    return sample.get_viewport().get_render_info(Viewport.RENDER_INFO_TYPE_VISIBLE, Viewport.RENDER_INFO_PRIMITIVES_IN_FRAME)

# Symmetric silhouette coverage including gaps and alpha-scissored leaves.
func compare(a: Image, b: Image) -> Vector3i:
    var diff := Vector3i.ZERO
    var original := BitMap.new()
    var trial := BitMap.new()
    original.create_from_image_alpha(a, 0.5)
    trial.create_from_image_alpha(b, 0.5)
    diff.x = original.get_true_bit_count()
    if not diff.x or not trial.get_true_bit_count():
        push_error("Empty silhouette")
        failed = true
    for y in range(1, a.get_height() - 1):
        for x in range(1, a.get_width() - 1):
            if original.get_bit(x, y) != trial.get_bit(x, y):
                diff.y += 1
                var other := trial if original.get_bit(x, y) else original
                if not (other.get_bit(x - 1, y) or other.get_bit(x + 1, y) or other.get_bit(x, y - 1) or other.get_bit(x, y + 1)):
                    diff.z += 1
    return diff
