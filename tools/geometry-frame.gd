# Offline SceneTree probe. See docs/technical/geometry.md for invocation and limitations.
extends SceneTree

var folder: String
var frames: PackedStringArray
var target := Vector2i.ZERO
var half: Vector2
var focal: float
var camera: Camera3D
var output: FileAccess
var inspect_batches := false
var inspect_opening := false

func _initialize():
    for arg in OS.get_cmdline_user_args():
        if arg == "--geometry-inspect-opening":
            inspect_opening = true
        if arg == "--geometry-inspect-batches":
            inspect_batches = true
        if arg.begins_with("--geometry-dir="):
            folder = arg.get_slice("=", 1)
        if arg.begins_with("--geometry-frames="):
            frames = arg.get_slice("=", 1).split(",")
        if arg.begins_with("--geometry-size="):
            var size := arg.get_slice("=", 1)
            if size not in ["1920x1080", "2560x1440"]:
                push_error("Use --geometry-size=1920x1080 or --geometry-size=2560x1440")
                quit(1)
                return
            target = Vector2i(int(size.get_slice("x", 0)), int(size.get_slice("x", 1)))
    if folder.is_empty() or frames.is_empty() or not DirAccess.dir_exists_absolute(folder):
        push_error("Provide --geometry-dir=<existing absolute path> and --geometry-frames=12,24,...")
        quit(1)
        return
    if target != Vector2i.ZERO:
        # Render the full reference grid even if the desktop clips a window of that size.
        root.content_scale_size = target
        root.content_scale_aspect = Window.CONTENT_SCALE_ASPECT_KEEP
        root.content_scale_mode = Window.CONTENT_SCALE_MODE_VIEWPORT
    change_scene_to_file.call_deferred("res://Main.tscn")
    capture()

func capture():
    for frame in range(1, 1 + int(frames[-1])):
        await RenderingServer.frame_post_draw
        if not str(frame) in frames:
            continue
        camera = root.get_camera_3d()
        if not camera or camera.projection != Camera3D.PROJECTION_PERSPECTIVE:
            push_error("No active perspective camera at frame %d" % frame)
            quit(1)
            return
        var path = folder.path_join(str(frame))
        var image = root.get_texture().get_image()
        if target != Vector2i.ZERO and (image.get_size() != target or root.scaling_3d_scale != 1.0):
            push_error("Expected native %s, got %s at scale %s" % [target, image.get_size(), root.scaling_3d_scale])
            quit(1)
            return
        if image.save_png(path + ".png") != OK:
            push_error("Could not save frame " + path)
            quit(1)
            return
        half = Vector2(image.get_size()) * root.scaling_3d_scale * 0.5
        focal = (half.y if camera.keep_aspect == Camera3D.KEEP_HEIGHT else half.x) / tan(deg_to_rad(camera.fov) * 0.5)
        print("Geometry ", frame, " ", camera.get_path(), " ", half * 2, " fov=", camera.fov,
            " primitives=", RenderingServer.get_rendering_info(RenderingServer.RENDERING_INFO_TOTAL_PRIMITIVES_IN_FRAME),
            " draws=", RenderingServer.get_rendering_info(RenderingServer.RENDERING_INFO_TOTAL_DRAW_CALLS_IN_FRAME),
            " visible=", root.get_render_info(Viewport.RENDER_INFO_TYPE_VISIBLE, Viewport.RENDER_INFO_PRIMITIVES_IN_FRAME),
            " shadow=", root.get_render_info(Viewport.RENDER_INFO_TYPE_SHADOW, Viewport.RENDER_INFO_PRIMITIVES_IN_FRAME),
            " pose=", camera.global_transform)
        output = FileAccess.open(path + ".csv", FileAccess.WRITE)
        if inspect_opening:
            opening_instances()
            output.close()
            continue
        if inspect_batches:
            inspect_grove()
            output.close()
            continue
        output.store_csv_line(["node", "type", "resource", "name", "instances", "lod0", "in_view", "under_2", "below_1"])
        for node in root.find_children("*", "GeometryInstance3D", true, false):
            if not node.is_visible_in_tree() or node.get_viewport() != root or not (node.layers & camera.cull_mask):
                continue
            if node.cast_shadow == GeometryInstance3D.SHADOW_CASTING_SETTING_SHADOWS_ONLY:
                continue
            if node is MeshInstance3D and node.mesh:
                measure(node, node.mesh, null)
            elif node is MultiMeshInstance3D and node.multimesh and node.multimesh.mesh:
                measure(node, node.multimesh.mesh, node.multimesh)
        output.close()
    camera = null
    await process_frame
    if auto_accept_quit:
        quit()
    else:
        root.close_requested.emit()

# Compare the visible editor population across deferred builds without relying on node or slot order.
func opening_instances():
    var rows: Array[String] = []
    for node in root.find_children("*", "MultiMeshInstance3D", true, false):
        if not node.is_visible_in_tree() or not str(node.get_path()).contains("/Objects/"):
            continue
        var multi: MultiMesh = node.multimesh
        if not multi or not multi.mesh:
            continue
        var centre := multi.mesh.get_aabb().get_center()
        var limit := multi.visible_instance_count if multi.visible_instance_count >= 0 else multi.instance_count
        for i in limit:
            var pose: Transform3D = node.global_transform * multi.get_instance_transform(i)
            if camera.is_position_in_frustum(pose * centre):
                rows.append('"%s","%s"' % [multi.mesh.resource_name.replace('"', '""'), str(pose)])
    rows.sort()
    output.store_line("mesh,transform")
    for row in rows:
        output.store_line(row)
    print("Opening visible instances ", rows.size())

# In the grove, inspect live slots after editor commands and fog reveals. A recycled
# slot may still be within visible_instance_count and must never enlarge the bounds.
func inspect_grove():
    output.store_csv_line(["mesh", "node", "transform", "mirrored", "bounds", "capacity", "bias"])
    for node in root.find_children("*", "MultiMeshInstance3D", true, false):
        if not node.is_visible_in_tree() or not str(node.get_path()).contains("/Level0/Objects/"):
            continue
        var multi: MultiMesh = node.multimesh
        if not multi or not multi.mesh:
            continue
        var mesh := multi.mesh
        var key := mesh.resource_name
        # Reversed ArrayMesh copies can be unnamed. They retain the authored bias.
        if not (key.begins_with("obstacle_") or key.begins_with("scenery_") or mesh.has_meta("scenery_lod_bias")):
            continue
        var fitted := AABB()
        var live := 0
        var reach := wind_reach(mesh)
        var limit := multi.visible_instance_count if multi.visible_instance_count >= 0 else multi.instance_count
        if limit == 0:
            push_error("Empty grove batch left visible: " + key)
        for i in limit:
            var xform := multi.get_instance_transform(i)
            if xform.basis.determinant() == 0.0:
                push_error("Freed slot still submitted in " + key)
                continue
            var box := xform * mesh.get_aabb()
            var margin := Vector3(1, 0, 1) * reach * xform.basis.y.length()
            box = AABB(box.position - margin, box.size + 2.0 * margin)
            fitted = box if live == 0 else fitted.merge(box)
            live += 1
            output.store_csv_line([key, str(node.get_path()), str(xform), str(xform.basis.determinant() < 0),
                str(multi.custom_aabb), str(multi.instance_count), str(node.lod_bias)])
        if live > 0 and not fitted.is_equal_approx(multi.custom_aabb):
            push_error("Loose or clipped grove bounds for %s: %s vs %s" % [key, fitted, multi.custom_aabb])

func wind_reach(mesh: Mesh) -> float:
    # Same gust and passing rider envelope as Foliage.WindReach.
    var reach := 0.0
    for surface in mesh.get_surface_count():
        var mat := mesh.surface_get_material(surface)
        if mat is ShaderMaterial and mat.shader and mat.shader.resource_path.ends_with("/foliage.gdshader"):
            reach = maxf(reach, mat.get_shader_parameter("sway_height") * absf(mat.get_shader_parameter("sway")))
    return reach * (5.4 + 1.65 * 1.09 * 1.8)

# Project the actual LOD0 vertices before vertex shaders. Include both windings.
# Keep triangles with centres inside the viewport. Ignore near-plane crossings.
func measure(node: GeometryInstance3D, mesh: Mesh, multi: MultiMesh):
    var local := camera.global_transform.affine_inverse() * node.global_transform
    var copies := 1
    if multi:
        copies = multi.instance_count if multi.visible_instance_count < 0 else multi.visible_instance_count
    var total := 0
    var inside := 0
    var tiny := 0
    var subpixel := 0
    for surface in mesh.get_surface_count():
        if mesh is ArrayMesh and mesh.surface_get_primitive_type(surface) != Mesh.PRIMITIVE_TRIANGLES:
            continue
        var arrays := mesh.surface_get_arrays(surface)
        var points: PackedVector3Array = arrays[Mesh.ARRAY_VERTEX]
        var indices: PackedInt32Array = arrays[Mesh.ARRAY_INDEX] if arrays[Mesh.ARRAY_INDEX] != null else PackedInt32Array()
        if indices.is_empty():
            indices = PackedInt32Array(range(points.size()))
        total += indices.size() / 3
        for i in copies:
            var transform := local * multi.get_instance_transform(i) if multi else local
            var bounds := transform * mesh.get_aabb()
            if bounds.position.z >= -camera.near or bounds.end.z <= -camera.far:
                continue
            var limit := -bounds.position.z * half / focal
            if bounds.position.x > limit.x or bounds.end.x < -limit.x or bounds.position.y > limit.y or bounds.end.y < -limit.y:
                continue
            var vertices := transform * points
            var projected := PackedVector2Array()
            projected.resize(vertices.size())
            for j in vertices.size():
                var p := vertices[j]
                projected[j] = Vector2(p.x, p.y) * (focal / maxf(camera.near, -p.z))
            for j in range(0, indices.size() - 2, 3):
                var a := indices[j]
                var b := indices[j + 1]
                var c := indices[j + 2]
                if maxf(vertices[a].z, maxf(vertices[b].z, vertices[c].z)) >= -camera.near:
                    continue
                if (vertices[a].z + vertices[b].z + vertices[c].z) / 3 <= -camera.far:
                    continue
                var centre := ((projected[a] + projected[b] + projected[c]) / 3).abs()
                if centre.x >= half.x or centre.y >= half.y:
                    continue
                inside += 1
                var area := absf((projected[b] - projected[a]).cross(projected[c] - projected[a])) * 0.5
                if area < 2:
                    tiny += 1
                    if area < 1:
                        subpixel += 1
    if inside:
        output.store_csv_line([str(node.get_path()), mesh.get_class(), mesh.resource_path, mesh.resource_name,
            str(copies), str(total), str(inside), str(tiny), str(subpixel)])
