# Isolated comparison of the original rock, reduced mesh and normal bake. See geometry-rock.ps1.
extends SceneTree

const ROCK := "scenery_rock_large_rock"
const SOURCE := "res://original/"
const TRIAL := "res://shared/models/scenery/"
const FINISHES := {"rock": 0, "green": 180, "cold": 10, "dry": 190, "fire": 350, "deep": 170}
var folder: String
var output: FileAccess
var samples: Array[MeshInstance3D] = []
var failed := false

func _initialize():
    folder = OS.get_cmdline_user_args()[0]
    root.gui_disable_input = true
    root.unfocusable = true
    run.call_deferred()

func run():
    output = FileAccess.open(folder.path_join("rock.csv"), FileAccess.WRITE)
    output.store_csv_line(["tier", "height", "finish", "light", "yaw", "distance", "full", "selected",
        "covered", "changed", "outside_1px", "outside_2px", "unbaked_rmse", "baked_rmse"])
    var coverage := FileAccess.open(folder.path_join("coverage.csv"), FileAccess.WRITE)
    coverage.store_csv_line(["height", "level", "triangles", "under_2", "under_1", "median_px2"])
    for i in 3:
        var view := SubViewport.new()
        view.transparent_bg = true
        view.own_world_3d = true
        view.mesh_lod_threshold = 0.0
        view.render_target_update_mode = SubViewport.UPDATE_ALWAYS
        root.add_child(view)
        view.add_child(Camera3D.new())
        var sun := DirectionalLight3D.new()
        sun.name = "Sun"
        view.add_child(sun)
        var sample := MeshInstance3D.new()
        view.add_child(sample)
        samples.append(sample)

    var cuts: Resource = load(folder.path_join("indices/" + ROCK + ".res"))
    for tier in ["", "256/"]:
        var original := imported(SOURCE + tier)
        var reduced := imported(TRIAL + tier)
        var levels := [reduced, level(reduced, cuts, 0), level(reduced, cuts, 1)]
        if not original.get_aabb().is_equal_approx(reduced.get_aabb()):
            push_error("Fit changed on the reduced rock")
            failed = true
        for finish in FINISHES:
            var old := material(original, tier, finish)
            var baked: BaseMaterial3D = reduced.surface_get_material(0) if finish == "rock" else old
            for light in (["day", "grazing", "snow"] if finish == "rock" else ["grazing"]):
                var previous: Material = snow(old, original.get_aabb()) if light == "snow" else old
                var current: Material = snow(baked, reduced.get_aabb()) if light == "snow" else baked
                for i in samples.size():
                    var sample := samples[i]
                    sample.material_override = current if i == 2 else previous
                    sample.rotation_degrees.y = FINISHES[finish]
                    sample.get_viewport().get_node("Sun").rotation_degrees = Vector3(-12 if light == "grazing" else -60, -35, 0)
                for height in ([1440, 1080] if finish == "rock" else [1440]):
                    var angles := [-45, 0, 45] if finish == "rock" else [0]
                    # Check the whole outline once. Light textures share the same opaque geometry.
                    if tier == "" and finish == "rock" and light == "day":
                        angles = range(-180, 180, 15)
                    for yaw in angles:
                        for k in 3:
                            samples[0].mesh = original
                            samples[1].mesh = levels[k]
                            samples[2].mesh = levels[k]
                            await render(["light" if tier else "full", str(height), finish, light, str(yaw)],
                                height, yaw, [6, 16, 40][k])
                            if tier == "" and finish == "rock" and light == "day" and yaw == 0 and k == 1:
                                var camera := samples[0].get_viewport().get_camera_3d()
                                measure_coverage(coverage, camera, height, "original", original)
                                for i in levels.size():
                                    measure_coverage(coverage, camera, height, "LOD" + str(i), levels[i])
    coverage.close()
    output.close()
    quit(1 if failed else 0)

# Use the frozen intake placement (large fire boulders) for the 2 px² check. The unscaled
# silhouette renders above intentionally stress the larger outline at a matching camera pose.
func measure_coverage(file: FileAccess, camera: Camera3D, height: int, label: String, mesh: ArrayMesh):
    var box := mesh.get_aabb()
    var pivot := box.get_center()
    pivot.y = box.position.y
    var basis := Basis(Vector3.UP, deg_to_rad(FINISHES.fire)).scaled(Vector3.ONE * 0.8737881)
    var arrays := mesh.surface_get_arrays(0)
    var pixels := PackedVector2Array()
    for point in arrays[Mesh.ARRAY_VERTEX]:
        pixels.append(camera.unproject_position(basis * (point - pivot)))
    var indices: PackedInt32Array = arrays[Mesh.ARRAY_INDEX]
    var areas := PackedFloat32Array()
    for i in range(0, indices.size(), 3):
        var a := pixels[indices[i]]
        var b := pixels[indices[i + 1]]
        var c := pixels[indices[i + 2]]
        areas.append(absf((b - a).cross(c - a)) * 0.5)
    areas.sort()
    var mid := areas.size() / 2
    file.store_csv_line([str(height), label, str(areas.size()), str(areas.bsearch(2.0)), str(areas.bsearch(1.0)),
        "%.3f" % ((areas[mid] + areas[(areas.size() - 1) / 2]) * 0.5)])

func imported(prefix: String) -> ArrayMesh:
    var model := (load(prefix + ROCK + ".glb") as PackedScene).instantiate()
    var mesh: ArrayMesh = model.find_children("*", "MeshInstance3D", true, false)[0].mesh
    model.free()
    return mesh

# Draw exactly the reviewed slot at each distance. The live grove separately checks the selector.
func level(source: ArrayMesh, cuts: Resource, slot: int) -> ArrayMesh:
    var surface: Dictionary = source.get("_surfaces")[0]
    var indices: PackedByteArray = cuts.get_meta("main_levels")[0][2 * slot + 1]
    surface.erase("lods")
    surface.index_data = indices
    surface.index_count = indices.size() / 2
    var result := ArrayMesh.new()
    result.set("_surfaces", [surface])
    return result

func material(mesh: ArrayMesh, tier: String, finish: String) -> BaseMaterial3D:
    var base: BaseMaterial3D = mesh.surface_get_material(0)
    if finish == "rock":
        return base
    var mat := base.duplicate() as BaseMaterial3D
    var prefix := SOURCE + tier + "textures/scenery_rock_large_" + finish
    mat.albedo_texture = load(prefix + "_albedo.png")
    mat.normal_texture = load(prefix + "_normal.png")
    mat.roughness_texture = load(prefix + "_orm.png")
    mat.ao_texture = mat.roughness_texture
    mat.metallic_texture = mat.roughness_texture
    if finish == "fire":
        mat.emission_enabled = true
        mat.emission = Color.WHITE
        mat.emission_operator = BaseMaterial3D.EMISSION_OP_MULTIPLY
        mat.emission_energy_multiplier = 1.1
        mat.emission_texture = load(prefix + "_emissive.png")
    return mat

func snow(base: BaseMaterial3D, box: AABB) -> ShaderMaterial:
    var mat := ShaderMaterial.new()
    mat.shader = load("res://shared/shaders/foliage.gdshader")
    var params := {"albedo": base.albedo_color, "albedo_texture": base.albedo_texture,
        "metallic": base.metallic, "roughness": base.roughness, "roughness_texture": base.roughness_texture,
        "use_roughness_texture": true, "roughness_channel": Vector4(0, 1, 0, 0),
        "normal_texture": base.normal_texture, "use_normal_map": true, "normal_scale": base.normal_scale,
        "sway": 0.0, "sway_base": box.position.y, "sway_height": box.size.y, "snow_covered": true}
    for key in params:
        mat.set_shader_parameter(key, params[key])
    return mat

func render(row: Array, height: int, yaw: int, distance: int):
    var tilt := deg_to_rad(30.0 - (distance - 6.0) * 15.0 / 34.0)
    var offset := Vector3(0, cos(tilt), sin(tilt)).rotated(Vector3.UP, deg_to_rad(yaw))
    for sample in samples:
        var view := sample.get_viewport()
        view.size = Vector2i(height * 16 / 9, height)
        view.get_camera_3d().global_transform = Transform3D(Basis.looking_at(-offset), distance * offset)
    await RenderingServer.frame_post_draw
    var images: Array[Image] = []
    var clip := Rect2i()
    var counts := PackedStringArray()
    for sample in samples:
        var view := sample.get_viewport()
        var count := view.get_render_info(Viewport.RENDER_INFO_TYPE_VISIBLE, Viewport.RENDER_INFO_PRIMITIVES_IN_FRAME)
        if count <= 0 or count * 3 != sample.mesh.surface_get_array_index_len(0):
            push_error("Unexpected rock draw")
            failed = true
        counts.append(str(count))
        var image := view.get_texture().get_image()
        clip = image.get_used_rect() if images.is_empty() else clip.merge(image.get_used_rect())
        images.append(image)
    clip = clip.grow(4)
    if not Rect2i(Vector2i.ZERO, images[0].get_size()).encloses(clip):
        push_error("Rock clipped")
        failed = true
        return
    for i in images.size():
        images[i] = images[i].get_region(clip)
    row.append_array([str(distance), counts[0], counts[2]])
    var diff := compare(images)
    output.store_csv_line(PackedStringArray(row) + diff)
    if height == 1440 and yaw == 0:
        var strip := Image.create_empty(clip.size.x * 3, clip.size.y, false, images[0].get_format())
        for i in images.size():
            strip.blit_rect(images[i], Rect2i(Vector2i.ZERO, clip.size), Vector2i(i * clip.size.x, 0))
        if strip.save_png(folder.path_join("-".join(row.slice(0, 6)) + ".png")) != OK:
            failed = true

# Euclidean silhouette limits in both directions. RGB errors use only the shared opaque pixels.
func compare(images: Array[Image]) -> PackedStringArray:
    var a := BitMap.new()
    var b := BitMap.new()
    a.create_from_image_alpha(images[0], 0.5)
    b.create_from_image_alpha(images[2], 0.5)
    var errors := Vector2.ZERO
    var common := 0
    var diff := Vector3i.ZERO
    for y in range(3, images[0].get_height() - 3):
        for x in range(3, images[0].get_width() - 3):
            if a.get_bit(x, y) and b.get_bit(x, y):
                var c := images[0].get_pixel(x, y)
                errors.x += squared(c - images[1].get_pixel(x, y))
                errors.y += squared(c - images[2].get_pixel(x, y))
                common += 1
            elif a.get_bit(x, y) != b.get_bit(x, y):
                var other := b if a.get_bit(x, y) else a
                diff.x += 1
                if not nearby(other, x, y, 1):
                    diff.y += 1
                    if not nearby(other, x, y, 2):
                        diff.z += 1
    if common == 0:
        push_error("Empty comparison")
        failed = true
        common = 1
    return PackedStringArray([str(a.get_true_bit_count()), str(diff.x), str(diff.y), str(diff.z),
        "%.3f" % (255 * sqrt(errors.x / (common * 3))), "%.3f" % (255 * sqrt(errors.y / (common * 3)))])

func squared(c: Color) -> float:
    return c.r * c.r + c.g * c.g + c.b * c.b

func nearby(mask: BitMap, x: int, y: int, radius: int) -> bool:
    for i in range(-radius, radius + 1):
        for j in range(-radius, radius + 1):
            if i * i + j * j <= radius * radius and mask.get_bit(x + i, y + j):
                return true
    return false
