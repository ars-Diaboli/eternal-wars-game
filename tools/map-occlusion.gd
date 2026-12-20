# Launch the game with the fully revealed pass or settlement and --geometry-kind=hill
# or building, --geometry-dir=<existing directory>, --fixed-fps 24 and --disable-vsync.
# The scene supplies all occlusion geometry. Only temporary boxes are measured.
extends SceneTree

const SIZE := Vector2i(2560, 1440)
const LIMIT := 96
var folder := ""
var kind := ""
var camera: Camera3D
var faces: Array[Vector3] = []
var failed := false
var report: FileAccess

func _initialize():
    for arg in OS.get_cmdline_user_args():
        if arg.begins_with("--geometry-dir="):
            folder = arg.trim_prefix("--geometry-dir=")
        if arg.begins_with("--geometry-kind="):
            kind = arg.trim_prefix("--geometry-kind=")
    if kind not in ["hill", "building"] or not DirAccess.dir_exists_absolute(folder):
        push_error("Use --geometry-kind=hill or building and --geometry-dir=<existing directory>")
        quit(1)
        return
    root.gui_disable_input = true
    root.unfocusable = true
    root.content_scale_size = SIZE
    root.content_scale_aspect = Window.CONTENT_SCALE_ASPECT_KEEP
    root.content_scale_mode = Window.CONTENT_SCALE_MODE_VIEWPORT
    change_scene_to_file.call_deferred("res://Main.tscn")
    run()

func check(ok: bool, message: String):
    if not ok:
        failed = true
        push_error(message)

func frames(n: int):
    for frame in n:
        await RenderingServer.frame_post_draw

func counts() -> Vector3i:
    return Vector3i(
        root.get_render_info(Viewport.RENDER_INFO_TYPE_VISIBLE, Viewport.RENDER_INFO_PRIMITIVES_IN_FRAME),
        root.get_render_info(Viewport.RENDER_INFO_TYPE_VISIBLE, Viewport.RENDER_INFO_DRAW_CALLS_IN_FRAME),
        root.get_render_info(Viewport.RENDER_INFO_TYPE_SHADOW, Viewport.RENDER_INFO_DRAW_CALLS_IN_FRAME))

func targets() -> Array[Vector3]:
    var ranked: Array[Vector4] = []
    var interior := Rect2(Vector2.ZERO, Vector2(SIZE)).grow(-32)
    for i in range(0, faces.size(), 3):
        var a := faces[i]
        var b := faces[i + 1]
        var c := faces[i + 2]
        var middle := (a + b + c) / 3.0
        if camera.is_position_behind(middle) or not interior.has_point(camera.unproject_position(middle)):
            continue
        var p := camera.unproject_position(a)
        var area := absf((camera.unproject_position(b) - p).cross(camera.unproject_position(c) - p))
        if area > 1:
            ranked.append(Vector4(middle.x, middle.y, middle.z, area))
    ranked.sort_custom(func(a: Vector4, b: Vector4): return a.w > b.w)
    var result: Array[Vector3] = []
    for value in ranked:
        result.append(Vector3(value.x, value.y, value.z))
        if result.size() == LIMIT:
            break
    return result

func measure(label: String) -> int:
    var points := targets()
    if points.is_empty():
        return 0
    var boxes: Array[MeshInstance3D] = []
    for point in points:
        # Distinct mesh resources keep automatic instancing out of the counters.
        var marker := BoxMesh.new()
        marker.size = Vector3.ONE * 0.025
        var box := MeshInstance3D.new()
        box.mesh = marker
        box.visible = false
        box.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
        box.position = point + camera.global_position.direction_to(point) * 0.45
        root.add_child(box)
        boxes.append(box)
    # Keep map geometry, camera and the viewport depth buffer unchanged. Bypass
    # only the boxes' occlusion checks, then restore them after the measured pass.
    await frames(20)
    var baseline := counts()
    for box in boxes:
        box.ignore_occlusion_culling = true
        box.visible = true
    await frames(16)
    var control := counts() - baseline
    for box in boxes:
        box.ignore_occlusion_culling = false
    await frames(24)
    var replay := counts() - baseline
    var image := root.get_texture().get_image()
    check(image.save_png(folder.path_join(kind + "-" + label + ".png")) == OK, "Save failed")
    for box in boxes:
        box.ignore_occlusion_culling = true
    await frames(16)
    check(counts() - baseline == control, "Bypass did not recover original draws")
    for box in boxes:
        box.visible = false
        box.queue_free()
    await frames(16)
    check(counts() == baseline, "Background changed during probe")
    check(control == Vector3i(boxes.size() * 12, boxes.size(), 0), "Uncalibrated box count " + str(control))
    check(replay.y >= 0 and replay.y <= control.y and replay == Vector3i(replay.y * 12, replay.y, 0), "Non-box changes " + str(replay))
    var hidden := control.y - replay.y
    print("Occlusion ", kind, " ", label, " bypass ", control, " active ", replay, " rejected ", hidden)
    report.store_csv_line([kind, label, faces.size() / 3, boxes.size(), control.y, replay.y, hidden])
    return hidden

func run():
    await frames(90)
    camera = root.get_camera_3d()
    var world := root.get_node_or_null("Main/Game/World")
    if not camera or not camera.has_method("Zoom") or not world or not root.use_occlusion_culling:
        push_error("Expected game camera with active map occlusion")
        quit(1)
        return
    check(root.scaling_3d_scale == 1.0 and root.get_texture().get_size() == Vector2(SIZE), "Expected native 1440p")
    var other: Array[OccluderInstance3D] = []
    for instance in world.find_children("*", "OccluderInstance3D", true, false):
        var node := instance as OccluderInstance3D
        if not node.is_visible_in_tree():
            continue
        if node.name.begins_with("Hill") != (kind == "hill"):
            other.append(node)
            node.visible = false
            continue
        var shape := node.occluder as ArrayOccluder3D
        var vertices := shape.vertices
        for index in shape.indices:
            faces.append(node.global_transform * vertices[index])
    report = FileAccess.open(folder.path_join(kind + ".csv"), FileAccess.WRITE)
    report.store_csv_line(["kind", "pose", "faces", "boxes", "bypass_draws", "active_draws", "rejected"])
    await frames(30)
    paused = true
    Engine.time_scale = 0.0
    var rejected := await measure("travel")
    if rejected <= 0 and not faces.is_empty():
        paused = false
        Engine.time_scale = 1.0
        var candidates := targets()
        camera.call("FocusOn", candidates[0] if not candidates.is_empty() else faces[0])
        camera.call("Zoom", 24)
        await frames(48)
        paused = true
        Engine.time_scale = 0.0
        rejected = await measure("close")
    report.close()
    check(rejected > 0 and root.use_occlusion_culling, "No positive cull for " + kind)
    for node in other:
        node.visible = true
    paused = false
    Engine.time_scale = 1.0
    if failed:
        quit(1)
    else:
        root.close_requested.emit()
