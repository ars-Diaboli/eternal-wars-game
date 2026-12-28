# Isolated Forward+ LOD probe. Run after geometry-audit.cs, see docs/technical/geometry.md.
extends SceneTree

var viewport := SubViewport.new()
var camera := Camera3D.new()
var multi := MultiMesh.new()
var cover := {}
var failures := 0

func _initialize():
    run.call_deferred()

func run():
    var args := OS.get_cmdline_user_args()
    if args.size() != 2 or DisplayServer.get_name() == "headless":
        push_error("Use a renderer and pass -- <audit.csv> <lod.csv>")
        quit(1)
        return
    var source := FileAccess.open(args[0], FileAccess.READ)
    var header := source.get_csv_line() if source else PackedStringArray()
    if header.size() != 21 or header[14] != "scale_x" or header[19] != "width" or header[20] != "height" or args[0].simplify_path() == args[1].simplify_path():
        push_error("Expected geometry-audit.csv and a separate output path")
        quit(1)
        return
    var results: Array[PackedStringArray] = []
    var pending: Array[PackedStringArray] = []
    header.append_array(["lod_surfaces", "coarsest", "close", "travel", "far", "travel_under_2", "travel_under_1", "travel_under_2_pct", "dense"])
    # Keep the actual 3D render size independent of desktop resolution and window scaling.
    viewport.own_world_3d = true
    viewport.render_target_update_mode = SubViewport.UPDATE_ALWAYS
    root.add_child(viewport)
    viewport.add_child(camera)
    var node := MultiMeshInstance3D.new()
    multi.transform_format = MultiMesh.TRANSFORM_3D
    multi.instance_count = 1
    node.multimesh = multi
    node.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
    var material := StandardMaterial3D.new()
    material.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
    node.material_override = material
    viewport.add_child(node)
    var count := 0
    while not source.eof_reached():
        var row := source.get_csv_line()
        if row.size() == 1 and row[0].is_empty():
            continue
        if row.size() != 21:
            push_error("Invalid geometry row " + str(row))
            quit(1)
            return
        # Town plots use their layout's hero camera, not this adventure camera.
        if row[1] in ["source", "town-screen"]:
            row.resize(header.size())
            results.append(row)
            continue
        pending.append(row)
    # Group by target so the renderer only has to resize once.
    pending.sort_custom(func(a, b): return int(a[19]) < int(b[19]))
    var current := Vector2i.ZERO
    for row in pending:
        var target := Vector2i(int(row[19]), int(row[20]))
        if target not in [Vector2i(1920, 1080), Vector2i(2560, 1440)]:
            push_error("Unexpected resolution for " + row[0])
            quit(1)
            return
        if target != current:
            viewport.size = target
            multi.mesh = BoxMesh.new()
            multi.custom_aabb = AABB()
            multi.set_instance_transform(0, Transform3D.IDENTITY)
            look(16)
            await RenderingServer.frame_post_draw
            if viewport.get_texture().get_size() != Vector2(target) or viewport.scaling_3d_scale != 1.0 or viewport.mesh_lod_threshold != 1.0 or submitted() != 12:
                push_error("Expected native %s, LOD threshold 1 and one draw of a 12 triangle box" % target)
                quit(1)
                return
            print("Calibrated ", target, " after ", count, " models")
            current = target
        var mesh: ArrayMesh = fetch(row[0])
        var basis := Basis(Vector3.UP, deg_to_rad(float(row[17]))).scaled(Vector3(float(row[14]), float(row[15]), float(row[16])))
        var bounds := mesh.get_aabb()
        var pivot := bounds.get_center()
        pivot.y = bounds.position.y
        if row[1] == "guard":
            pivot = Vector3.ZERO
        var place := Transform3D(basis, Vector3.UP * float(row[18]) - basis * pivot)
        multi.set_instance_transform(0, place)
        multi.custom_aabb = place * bounds
        var stats := await measure(mesh, place, row[1] == "guard")
        if stats[0] != int(row[3]):
            push_error("Stale import: " + row[0])
            failures += 1
        for value in stats.slice(1):
            row.append(str(value))
        row.append("%.2f" % (100.0 * stats[6] / maxi(1, stats[4])))
        row.append(str(int(stats[6] * 10 >= stats[4] * 9)))
        results.append(row)
        count += 1
    if not failures and count:
        var rank := header.find("travel_under_2")
        results.sort_custom(func(a, b): return int(a[rank]) > int(b[rank]) if a[rank] != b[rank] else a[0] < b[0])
        var out := FileAccess.open(args[1], FileAccess.WRITE)
        if not out:
            push_error("Cannot write " + args[1])
            quit(1)
            return
        out.store_csv_line(header)
        for row in results:
            out.store_csv_line(row)
        out.close()
    print("Measured ", count, " models, ", failures, " failures")
    quit(1 if failures or not count else 0)

func fetch(key: String) -> ArrayMesh:
    if key.contains("#") and not cover.is_empty():
        return cover[key.get_slice("#", 1)]
    var scene: Node = load("res://shared/models/" + key.get_slice("#", 0)).instantiate()
    var nodes := scene.find_children("*", "MeshInstance3D", true, false)
    var mesh: ArrayMesh = nodes[0].mesh
    if key.contains("#"):
        for n in nodes:
            cover[str(n.name)] = n.mesh
        mesh = cover[key.get_slice("#", 1)]
    scene.free()
    return mesh

func submitted() -> int:
    return viewport.get_render_info(Viewport.RENDER_INFO_TYPE_VISIBLE, Viewport.RENDER_INFO_PRIMITIVES_IN_FRAME)

# Select the index buffer by the actual primitive count. For multiple surfaces, keep the
# whole AABB and verify that the individual draws sum to the original at every zoom.
func measure(mesh: ArrayMesh, place: Transform3D, guard: bool) -> Array:
    var surfaces: Array = mesh.get("_surfaces")
    var totals := [0, 0, 0, 0, 0, 0, 0, 0]
    var expected := []
    multi.mesh = mesh
    for distance in [6, 16, 40]:
        look(distance)
        await RenderingServer.frame_post_draw
        expected.append(submitted())
    for i in surfaces.size():
        var surface: Dictionary = surfaces[i]
        var arrays := mesh.surface_get_arrays(i)
        var points: PackedVector3Array = arrays[Mesh.ARRAY_VERTEX]
        var indices: PackedInt32Array = arrays[Mesh.ARRAY_INDEX] if arrays[Mesh.ARRAY_INDEX] != null else PackedInt32Array(range(points.size()))
        var full := indices.size() / 3
        var levels: Array = surface.get("lods", [])
        var width: int = surface.index_data.size() / indices.size() if levels.size() else 0
        totals[0] += full
        totals[1] += int(not levels.is_empty())
        totals[2] += full if levels.is_empty() else levels[-1].size() / width / 3
        if surfaces.size() > 1:
            var piece := ArrayMesh.new()
            piece.set("_surfaces", [surface])
            multi.mesh = piece
        var j := 0
        for distance in [6, 16, 40]:
            var tilt := look(distance)
            var triangles: int = expected[j]
            if surfaces.size() > 1:
                await RenderingServer.frame_post_draw
                triangles = submitted()
            totals[3 + j] += triangles
            j += 1
            if distance != 16:
                continue
            if triangles != full:
                for k in range(1, levels.size(), 2):
                    var bytes: PackedByteArray = levels[k]
                    if bytes.size() == triangles * 3 * width:
                        indices = PackedInt32Array()
                        indices.resize(triangles * 3)
                        for t in indices.size():
                            indices[t] = bytes.decode_u16(t * 2) if width == 2 else bytes.decode_u32(t * 4)
                        break
            if indices.size() != 3 * triangles:
                push_error("Unmatched travel LOD on " + mesh.resource_name)
                failures += 1
                continue
            var transform := place
            if guard:
                transform.basis *= Basis(Vector3.RIGHT, tilt - PI / 2 + 0.24)
            var projected := PackedVector2Array()
            projected.resize(points.size())
            for k in points.size():
                projected[k] = camera.unproject_position(transform * points[k])
            for k in range(0, indices.size(), 3):
                var a := projected[indices[k]]
                var b := projected[indices[k + 1]]
                var c := projected[indices[k + 2]]
                var area := absf((b - a).cross(c - a)) * 0.5
                totals[6] += int(area < 2)
                totals[7] += int(area < 1)
    if totals.slice(3, 6) != expected or expected.min() <= 0:
        push_error("Surface totals differ for " + mesh.resource_name + " " + str(totals) + " vs " + str(expected))
        failures += 1
    return totals

func look(distance: float) -> float:
    var tilt := deg_to_rad(30.0 - (distance - 6.0) * 15.0 / 34.0)
    camera.look_at_from_position(Vector3(0, cos(tilt), sin(tilt)) * distance, Vector3.ZERO)
    return tilt
