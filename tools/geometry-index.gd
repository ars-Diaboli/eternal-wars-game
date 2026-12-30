# Offline transfer of Godot's imported vertex order. See docs/technical/geometry.md.
extends SceneTree

var cover := {}

const PILOTS := [
    "nature/obstacle_pine_gate", "nature/obstacle_spruce_bowl", "nature/obstacle_stormfall",
    "nature/obstacle_tumble_snare", "nature/obstacle_rust_window",
    "scenery/scenery_landmark_sootthorn_brake", "scenery/scenery_landmark_heather_court",
    "scenery/scenery_rock_large_rock"
]

func _initialize():
    var args := OS.get_cmdline_user_args()
    if args.size() not in [2, 3, 4] or not args[0] in ["export", "pack", "verify"] or not DirAccess.dir_exists_absolute(args[1]):
        push_error("Use -- export|pack <scratch directory> [rock|family [stem,...]] or -- verify <resource directory> <family> [stem,...]")
        quit(1)
        return
    var models := PackedStringArray(PILOTS)
    if args.size() >= 3:
        models = PackedStringArray(["scenery/scenery_rock_large_rock"]) if args[2] == "rock" else catalog(args[2], args.size() == 4)
    if args.size() == 4:
        var stems := args[3].split(",")
        var selected := PackedStringArray()
        for model in models:
            if model.get_file() in stems:
                selected.append(model)
        if selected.size() != stems.size():
            push_error("Unknown or duplicate model in " + args[3])
            quit(1)
            return
        models = selected
    if models.is_empty() or (args[0] == "verify" and (args.size() < 3 or args[2] == "rock")):
        push_error("Expected a catalog family")
        quit(1)
        return
    for model in models:
        var mesh := load_mesh(model)
        if not mesh:
            push_error("Expected one imported mesh for " + model)
            quit(1)
            return
        var stem := args[1].path_join(model.get_file())
        if args[0] == "export":
            export_mesh(mesh, stem)
            # Keep alpha separate from the geometry fingerprint and the packed levels.
            if model.begins_with("nature/tree_") and mesh.get_surface_count() == 2:
                if not export_leaves(mesh, stem):
                    push_error("Could not export foliage for " + model)
                    quit(1)
                    return
        elif args[0] == "pack" and not pack(mesh, stem):
            push_error("Could not pack " + stem)
            quit(1)
            return
        elif args.size() >= 3 and args[2] != "rock" and not verify_pack(model, stem, mesh):
            push_error("Invalid levels or mismatched light import for " + model)
            quit(1)
            return
    print(args[0], " completed for ", models.size(), " models")
    quit()

func catalog(family: String, targeted := false) -> PackedStringArray:
    var names := PackedStringArray()
    if family == "fossil":
        return PackedStringArray(["scenery/scenery_fossil"])
    var table := FileAccess.open(get_script().resource_path.get_base_dir().path_join("../docs/papers/geometry-targets-2026-12-19.csv"), FileAccess.READ)
    if not table or family not in ["obstacle", "scenery", "tree", "deadtree", "shrub", "pickup",
            "artifact", "guard", "mine", "site", "town", "cover"]:
        return names
    while not table.eof_reached():
        var row := table.get_csv_line()
        # A targeted rebuild can include a pilot whose new material uses the catalogue reducer.
        if row.size() >= 2 and row[1] == family and (targeted or row[0].get_basename() not in PILOTS):
            if row[0].begins_with("objects/object_marketplace_") or row[0].begins_with("objects/object_tavern_"):
                continue  # The dated survey predates the shared roadside designs.
            names.append("cover/" + row[0].get_slice("#", 1) if family == "cover" else row[0].get_basename())
    if family == "town":
        names.append("objects/object_town_conflux")
        names.append("objects/object_town_dragon-utopia")
    # Keep the dated survey immutable. Include regional workshops and authored scenery.
    if family == "site":
        for file in DirAccess.get_files_at("res://shared/models/objects"):
            if file.ends_with(".glb") and (file.begins_with("object_shrine_") or file.begins_with("object_dwelling_")):
                var site := "objects/" + file.get_basename()
                if site not in names:
                    names.append(site)
    if family == "mine":
        for file in DirAccess.get_files_at("res://shared/models/objects"):
            if file.ends_with(".glb") and (file.begins_with("object_mine_ore_") or file.begins_with("object_mine_lumber_") or
                    file.begins_with("object_mine_abandoned_ore_") or file.begins_with("object_mine_abandoned_lumber_")):
                names.append("objects/" + file.get_basename())
    if family == "obstacle":
        var catalog_path: String = get_script().resource_path.get_base_dir().path_join("../src/Core/data/scenery-models.csv")
        var art := FileAccess.open(catalog_path, FileAccess.READ)
        if not art:
            push_error("Missing scenery model catalog")
            return PackedStringArray()
        while not art.eof_reached():
            var entry := art.get_csv_line()
            if entry.size() > 2 and entry[1] == "obstacle" and (entry[0].begins_with("farm_") or entry[0].begins_with("village_") or ".authored-" in entry[2]):
                names.append("nature/" + entry[0])
    return names

func load_mesh(model: String) -> ArrayMesh:
    if model.begins_with("cover/"):
        if cover.is_empty():
            var pack := load("res://shared/models/ground_cover.glb") as PackedScene
            var root_node := pack.instantiate()
            for child in root_node.get_children():
                if child is MeshInstance3D:
                    cover[str(child.name)] = child.mesh
            root_node.free()
        return cover.get(model.get_file())
    var source := load("res://shared/models/" + model + ".glb") as PackedScene
    if not source:
        return null
    var scene := source.instantiate()
    var nodes := scene.find_children("*", "MeshInstance3D", true, false)
    var mesh := nodes[0].mesh as ArrayMesh if nodes.size() == 1 else null
    if mesh and scene.has_meta("nature_maps"):
        mesh = painted_nature(mesh, scene.get_meta("nature_maps"), model)
    scene.free()
    return mesh

# Offline silhouette comparisons need the real cutout maps. Check the two tiers
# before painting a private copy so a missing light import cannot silently pass.
func painted_nature(source: ArrayMesh, maps: Array, model: String) -> ArrayMesh:
    var folder := "res://shared/models/" + model.get_base_dir() + "/"
    if maps.size() != source.get_surface_count() or ResourceLoader.exists(folder + "256/" + model.get_file() + ".glb"):
        return null
    var copy := source.duplicate() as ArrayMesh
    for i in maps.size():
        var material := source.surface_get_material(i).duplicate() as BaseMaterial3D
        for channel in BaseMaterial3D.TEXTURE_MAX:
            if material.get_texture(channel):
                return null
        if maps[i].is_empty() and material.resource_name not in ["Stillwater", "Ghostfire"]:
            return null
        for channel in maps[i]:
            var slot = maps[i][channel]
            var full_file: String = slot[0] if slot is PackedStringArray else slot
            var light_file: String = slot[1] if slot is PackedStringArray else slot
            var full := load(folder + "textures/" + full_file) as Texture2D
            var light := load(folder + "256/textures/" + light_file) as Texture2D
            if not full or not light or maxi(light.get_width(), light.get_height()) > 256:
                return null
            material.set_texture(channel, full)
        copy.surface_set_material(i, material)
    return copy

func verify_pack(model: String, stem: String, mesh: ArrayMesh) -> bool:
    var levels := ResourceLoader.load(stem + ".res", "", ResourceLoader.CACHE_MODE_IGNORE)
    var light_name := model.get_base_dir().path_join("256").path_join(model.get_file())
    var light := load_mesh(light_name) if ResourceLoader.exists("res://shared/models/" + light_name + ".glb") else mesh
    if not levels or not light or not light.shadow_mesh:
        return false
    if model.begins_with("objects/") and not check_object_finishes(model, mesh):
        return false
    if model.begins_with("creatures/"):
        if mesh.surface_get_material(0).albedo_texture or light != mesh:
            return false
        var id := model.get_file().trim_prefix("guard_").replace("_", ".")
        var paint := "textures/icon_creature_" + id + ".png"
        var portrait := load("res://shared/textures/ui/creatures/icon_creature_" + id + ".png") as Texture2D
        if not check_paint(portrait, 512, false):
            return false
        if not check_paint(load("res://shared/models/creatures/" + paint), 512) or not check_paint(load("res://shared/models/creatures/256/" + paint), 256):
            return false
    var paint_name := mesh.surface_get_material(0).resource_name
    if paint_name.begins_with("Artifact_"):
        var icon := "res://shared/textures/ui/icons/game/colour/artifacts/icon_artifact_%s.png" % paint_name.trim_prefix("Artifact_")
        if not check_paint(load(icon), 512):
            return false
    var side := float(levels.get_meta("side", 0.0))
    var count := light.get_surface_count()
    if not is_finite(side) or side <= 0.0 or levels.get_meta("main_levels", []).size() != count or levels.get_meta("shadow_levels", []).size() != count:
        return false
    if not mesh.shadow_mesh or fingerprint(mesh) != levels.get_meta("main_signature") or fingerprint(mesh.shadow_mesh) != levels.get_meta("shadow_signature"):
        return false
    if light != mesh and (fingerprint(light) != levels.get_meta("main_signature") or fingerprint(light.shadow_mesh) != levels.get_meta("shadow_signature")):
        return false
    for i in light.get_surface_count():
        var main: Array = levels.get_meta("main_levels")[i]
        var depth: Array = levels.get_meta("shadow_levels")[i]
        var points: PackedVector3Array = light.surface_get_arrays(i)[Mesh.ARRAY_VERTEX]
        var reduced: PackedVector3Array = light.shadow_mesh.surface_get_arrays(i)[Mesh.ARRAY_VERTEX]
        if main.size() != depth.size() or main.size() not in [0, 2, 4]:
            return false
        var previous := 0.0
        var limit := light.surface_get_array_index_len(i) * 2
        for j in range(0, main.size(), 2):
            var a: PackedByteArray = main[j + 1]
            var b: PackedByteArray = depth[j + 1]
            if main[j] != depth[j] or main[j] not in [1.0, 3.5] or main[j] <= previous:
                return false
            if a.size() != b.size() or a.is_empty() or a.size() >= limit or a.size() % 6:
                return false
            previous = main[j]
            limit = a.size()
            for k in range(0, a.size(), 2):
                var vertex := a.decode_u16(k)
                var depth_vertex := b.decode_u16(k)
                if vertex >= points.size() or depth_vertex >= reduced.size() or points[vertex] != reduced[depth_vertex]:
                    return false
    return true

# Check what the importer actually bound. A stale scene can still have valid LOD buffers.
func check_object_finishes(model: String, mesh: ArrayMesh) -> bool:
    var config := ConfigFile.new()
    if config.load("res://shared/models/" + model + ".glb.import") != OK:
        return false
    var options: Dictionary = config.get_value("params", "_subresources", {})
    var slots: Dictionary = options.get("materials", {})
    for i in mesh.get_surface_count():
        var material := mesh.surface_get_material(i)
        if material.resource_name not in ["Alloy", "Timber", "Weathered"]:
            continue
        var binding: Dictionary = slots.get(material.resource_name, {})
        var path: String = binding.get("use_external/path", "")
        if not path.begins_with("res://shared/models/objects/finishes/") or material != load(path):
            return false
        slots.erase(material.resource_name)
    return slots.is_empty()

func check_paint(paint: Texture2D, side: int, mipmaps := true) -> bool:
    if not paint or maxi(paint.get_width(), paint.get_height()) != side:
        return false
    var image := paint.get_image()
    return image != null and image.has_mipmaps() == mipmaps

# Some grove models get their materials from the shared finish library at runtime.
func grove_materials(mesh: ArrayMesh, name: String) -> ArrayMesh:
    if name not in ["tree_norway_maple", "tree_pedunculate_oak", "shrub_black_elder", "shrub_common_hazel"]:
        return mesh
    var copy := mesh.duplicate() as ArrayMesh
    var finish := "res://shared/models/materials/finishes/" + name.substr(name.find("_") + 1)
    copy.surface_set_material(0, load(finish + "_bark.tres"))
    copy.surface_set_material(1, load(finish + "_leaves.tres"))
    return copy

func export_leaves(mesh: ArrayMesh, stem: String) -> bool:
    var painted := grove_materials(mesh, stem.get_file())
    var leaves := painted.surface_get_material(1) as BaseMaterial3D
    if not leaves or not leaves.albedo_texture:
        return false
    if painted != mesh:
        # The finish library retains the source PNG for these external cutouts.
        return DirAccess.copy_absolute(ProjectSettings.globalize_path(leaves.albedo_texture.resource_path), stem + ".leaves.png") == OK
    var image := leaves.albedo_texture.get_image()
    if not image or (image.is_compressed() and image.decompress() != OK):
        return false
    image.convert(Image.FORMAT_RGBA8)
    return image.save_png(stem + ".leaves.png") == OK

func export_mesh(mesh: ArrayMesh, stem: String):
    var surfaces := []
    for i in mesh.get_surface_count():
        var arrays := mesh.surface_get_arrays(i)
        var points: PackedVector3Array = arrays[Mesh.ARRAY_VERTEX]
        var normals: PackedVector3Array = arrays[Mesh.ARRAY_NORMAL]
        var uv: PackedVector2Array = arrays[Mesh.ARRAY_TEX_UV] if arrays[Mesh.ARRAY_TEX_UV] != null else PackedVector2Array()
        var motion = arrays[Mesh.ARRAY_TEX_UV2]
        surfaces.append({
            "positions": Array(points.to_byte_array().to_float32_array()),
            "normals": Array(normals.to_byte_array().to_float32_array()),
            "cutout": mesh.surface_get_material(i) is BaseMaterial3D and mesh.surface_get_material(i).transparency != BaseMaterial3D.TRANSPARENCY_DISABLED,
            "uv": Array(uv.to_byte_array().to_float32_array()),
            "uv2": Array(motion.to_byte_array().to_float32_array()) if motion != null else [],
            "indices": Array(arrays[Mesh.ARRAY_INDEX]),
            "material": mesh.surface_get_material(i).resource_name,
        })
    var file := FileAccess.open(stem + ".json", FileAccess.WRITE)
    file.store_string(JSON.stringify({"signature": fingerprint(mesh).hex_encode(), "surfaces": surfaces}))


# The runtime checks the same streams before accepting any indices. Light imports use
# the same geometry. Shadow meshes have their own vertex and triangle order.
func fingerprint(mesh: ArrayMesh) -> PackedByteArray:
    var digest := HashingContext.new()
    digest.start(HashingContext.HASH_SHA256)
    for surface in mesh.get("_surfaces"):
        for key in ["vertex_data", "attribute_data", "index_data"]:
            if surface.has(key) and surface[key].size() > 0:
                digest.update(surface[key])
    return digest.finish()

func pack(mesh: ArrayMesh, stem: String) -> bool:
    var data = JSON.parse_string(FileAccess.get_file_as_string(stem + ".lod.json"))
    var shadow := mesh.shadow_mesh
    if not shadow or not data is Dictionary or data.get("signature") != fingerprint(mesh).hex_encode() or data.get("surfaces", []).size() != mesh.get_surface_count():
        return false
    var colors := []
    var shadows := []
    for i in mesh.get_surface_count():
        var points: PackedVector3Array = mesh.surface_get_arrays(i)[Mesh.ARRAY_VERTEX]
        var reduced: PackedVector3Array = shadow.surface_get_arrays(i)[Mesh.ARRAY_VERTEX]
        if maxi(points.size(), reduced.size()) >= 65536:
            return false
        var remap := {}
        for j in reduced.size():
            remap[reduced[j]] = j
        var levels := []
        var depth := []
        var count := mesh.surface_get_array_index_len(i)
        var cuts: Array = data.surfaces[i]
        if cuts.size() > 2:
            return false
        for level in cuts.size():
            var indices := PackedInt32Array(cuts[level])
            if indices.size() > count or indices.is_empty() or indices.size() % 3 != 0:
                return false
            count = indices.size()
            if count == mesh.surface_get_array_index_len(i):
                continue
            var primary := PackedByteArray()
            var secondary := PackedByteArray()
            primary.resize(count * 2)
            secondary.resize(count * 2)
            for k in count:
                var index := indices[k]
                if index < 0 or index >= points.size() or not remap.has(points[index]):
                    return false
                primary.encode_u16(k * 2, index)
                secondary.encode_u16(k * 2, remap[points[index]])
            # Screen-size cuts at approximately 150 and 45 px. The batch supplies
            # model scale and effective width through its local LOD bias.
            var edge := 1.0 if level == 0 else 3.5
            levels.append_array([edge, primary])
            depth.append_array([edge, secondary])
        colors.append(levels)
        shadows.append(depth)
    var resource := Resource.new()
    if data.has("side"):
        resource.set_meta("side", float(data.side))
    resource.set_meta("main_signature", fingerprint(mesh))
    resource.set_meta("shadow_signature", fingerprint(shadow))
    resource.set_meta("main_levels", colors)
    resource.set_meta("shadow_levels", shadows)
    return ResourceSaver.save(resource, stem + ".res", ResourceSaver.FLAG_COMPRESS) == OK
