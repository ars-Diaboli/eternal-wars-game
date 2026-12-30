# Render the packed pairs at both switch sizes, including meshes selected by terrain.
# Pass -- <resource directory> <levels.csv with family,model> <output directory> [--sun].
extends "geometry-index.gd"

const Comparison = preload("geometry-pilots.gd")
var views: Array[SubViewport] = []
var samples: Array[MeshInstance3D] = []
var output: FileAccess
var errors: FileAccess
var failed := false
var sun_review := false

func _initialize():
    review.call_deferred()

func review():
    var args := OS.get_cmdline_user_args()
    if args.size() == 4 and args[3] == "--sun":
        sun_review = true
        args = args.slice(0, 3)
    if args.size() != 3 or DisplayServer.get_name() == "headless" or not DirAccess.dir_exists_absolute(args[2]):
        push_error("Use a renderer and pass -- <resources> <levels.csv> <output directory> [--sun]")
        quit(1)
        return
    var source := FileAccess.open(args[1], FileAccess.READ)
    var header := source.get_csv_line() if source else PackedStringArray()
    if header.slice(0, 2) != PackedStringArray(["family", "model"]):
        push_error("Expected family and model columns")
        quit(1)
        return
    var columns := [header.find("full"), header.find("medium"), header.find("low")]
    if sun_review:
        output = FileAccess.open(args[2].path_join("sun.csv"), FileAccess.WRITE)
        output.store_csv_line(["model", "mesh", "level", "pixels", "elevation", "yaw", "covered", "outside", "eligible"])
    else:
        output = FileAccess.open(args[2].path_join("coverage.csv"), FileAccess.WRITE)
        errors = FileAccess.open(args[2].path_join("misses.csv"), FileAccess.WRITE)
        errors.store_csv_line(["model", "pixels", "yaw", "x", "y"])
        output.store_csv_line(["model", "pixels", "yaw", "covered", "changed", "outside_1px", "outside_2px"])
    for i in 2:
        var view := SubViewport.new()
        view.own_world_3d = true
        view.transparent_bg = true
        view.render_target_update_mode = SubViewport.UPDATE_ALWAYS
        root.add_child(view)
        view.add_child(Camera3D.new())
        var sun := DirectionalLight3D.new()
        sun.rotation_degrees = Vector3(-60, -35, 0)
        view.add_child(sun)
        var sample := MeshInstance3D.new()
        view.add_child(sample)
        samples.append(sample)
        views.append(view)
    var count := 0
    var paths := {}
    while not source.eof_reached():
        var row := source.get_csv_line()
        if row.size() == 1 and row[0].is_empty():
            continue
        if not paths.has(row[0]):
            for path in catalog(row[0], true):
                paths[path.get_file()] = path
            paths[row[0]] = true
        var name := row[1]
        if not paths.has(name) or not verify_pack(paths[name], args[0].path_join(name), load_mesh(paths[name])):
            push_error("Invalid pack for " + name)
            quit(1)
            return
        var mesh := grove_materials(load_mesh(paths[name]), name)
        var levels := load(args[0].path_join(name + ".res"))
        var expected := PackedInt32Array()
        if -1 not in columns:
            for column in columns:
                if column >= row.size() or not row[column].is_valid_int():
                    push_error("Missing triangle count for " + name)
                    quit(1)
                    return
                expected.append(int(row[column]))
        await inspect_pair(mesh, levels, name, args[2], expected)
        count += 1
    output.close()
    if errors:
        errors.close()
    print("Reviewed ", count, " models")
    quit(1 if failed or not count else 0)

func inspect_pair(mesh: ArrayMesh, levels: Resource, name: String, folder: String, expected: PackedInt32Array):
    var side := float(levels.get_meta("side"))
    var bounds := mesh.get_aabb()
    var extent := bounds.size.length()
    var previous := 0
    var variants: Array[ArrayMesh] = []
    for level in 3:
        var variant := ArrayMesh.new()
        var count := 0
        for i in mesh.get_surface_count():
            var arrays := mesh.surface_get_arrays(i)
            var cuts: Array = levels.get_meta("main_levels")[i]
            for j in range(0, cuts.size(), 2):
                if level == 2 or (level == 1 and cuts[j] == 1.0):
                    var bytes: PackedByteArray = cuts[j + 1]
                    var indices := PackedInt32Array()
                    indices.resize(bytes.size() / 2)
                    for k in indices.size():
                        indices[k] = bytes.decode_u16(k * 2)
                    arrays[Mesh.ARRAY_INDEX] = indices
            count += arrays[Mesh.ARRAY_INDEX].size() / 3
            variant.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, arrays)
            variant.surface_set_material(i, mesh.surface_get_material(i))
        if not expected.is_empty() and count != expected[level]:
            push_error("%s level %s expected %s triangles, got %s" % [name, level, expected[level], count])
            failed = true
        if level and count > previous:
            push_error("Triangle count increased for " + name)
            failed = true
        previous = count
        variants.append(variant)
    # Model-local sun directions from WeekLight. The ordinary camera test
    # still requires zero misses and keeps its original switch sizes.
    var angles := [[32, -80], [42, -55], [55, -35], [34, 10], [24, 35]] if sun_review else [[63.5, -45], [63.5, 0], [63.5, 45]]
    for level in [1, 2]:
        var pixels := 160 if level == 1 else 50
        if sun_review:
            pixels = 240 if level == 1 else 75
        var size := ceili(extent * pixels / side) + (16 if sun_review else 12)
        for i in 2:
            samples[i].mesh = variants[level - 1 + i]
            views[i].size = Vector2i(size, size)
            views[i].get_camera_3d().set_orthogonal(size * side / pixels, .001, extent * 4)
        for angle in angles:
            var yaw := int(angle[1])
            var tilt := deg_to_rad(90.0 - float(angle[0]))
            var direction := Vector3(0, cos(tilt), sin(tilt)).rotated(Vector3.UP, deg_to_rad(yaw))
            for view in views:
                view.get_camera_3d().look_at_from_position(bounds.get_center() + direction * extent * 2, bounds.get_center())
            await RenderingServer.frame_post_draw
            var a := views[0].get_texture().get_image()
            var b := views[1].get_texture().get_image()
            var clip := a.get_used_rect().merge(b.get_used_rect()).grow(3)
            if not Rect2i(0, 0, size, size).encloses(clip):
                push_error("Clipped mesh " + name)
                failed = true
                continue
            a = a.get_region(clip)
            b = b.get_region(clip)
            var misses := []
            var diff := Comparison.compare_coverage(a, b, misses, 3 - level)
            if sun_review:
                # Eligibility requires every sun direction to pass this band.
                var eligible := diff.x > 0 and misses.size() * 100 <= diff.x
                output.store_csv_line([name, mesh.resource_name, str(level), str(pixels), str(angle[0]),
                    str(yaw), str(diff.x), str(misses.size()), str(eligible)])
                if diff.x == 0:
                    push_error("Empty sun silhouette for " + name)
                    failed = true
                continue
            for point in misses:
                # Pixel centres relative to the AABB centre in this orthographic projection.
                var p := Vector2(clip.position + point) + Vector2.ONE * (0.5 - size * 0.5)
                errors.store_csv_line([name, str(pixels), str(yaw), str(p.x), str(p.y)])
            output.store_csv_line([name, str(pixels), str(yaw), str(diff.x), str(diff.y), str(diff.z), str(diff.w)])
            var bad: bool = diff.x == 0 or diff.w > 0 or (level == 2 and diff.z > 0)
            if bad:
                push_error("Check %s at %s px yaw %s" % [name, pixels, yaw])
                failed = true
            if bad or yaw == 0:
                var pair := Image.create_empty(2 * clip.size.x, clip.size.y, false, a.get_format())
                pair.blit_rect(a, Rect2i(Vector2i.ZERO, clip.size), Vector2i.ZERO)
                pair.blit_rect(b, Rect2i(Vector2i.ZERO, clip.size), Vector2i(clip.size.x, 0))
                if pair.save_png(folder.path_join("%s-%s-%s.png" % [name, pixels, yaw])) != OK:
                    failed = true
