# The reviewed index resources are the source (ADR-842). Export to editable levels, then pack
# into a separate directory. Run with the imported game project, see geometry.md.
extends SceneTree

const PACKS := "res://shared/models/actor_lods"
const BATTLE := "res://shared/scenes/battle"
# FigureMesh generates riders in C#. Pin the reviewed vertex order and original
# triangle count without duplicating the meshes or depending on a player colour.
const HEROES := {
    "hero_mage": [2476, 3408, "8a4ff32393393543dae03b407c7b5148644de430d1709c21c832fe5f198ac514"],
    "hero_warrior": [2500, 3420, "5dc5a33e28dae8bfb2d1e2874be2e627ce26e6ef57de8d6baa57fb54daf55bb8"],
}

func _initialize():
    var args := OS.get_cmdline_user_args()
    if args.is_empty() or not ((args[0] == "export" and args.size() == 2)
            or (args[0] == "pack" and args.size() == 3) or (args[0] == "verify" and args.size() <= 3)):
        push_error("Use -- verify [packs [rider meshes]], export <levels>, or pack <levels> <output packs>")
        quit(1)
        return
    var source := PACKS if args.size() == 1 or args[0] == "export" else args[1]
    var dest := args[-1] if args[0] != "verify" else ""
    var riders := args[2] if args[0] == "verify" and args.size() == 3 else ""
    quit(0 if process_catalog(args[0], source, dest, riders) else 1)

func process_catalog(action: String, source: String, dest: String, riders: String) -> bool:
    var models := {}
    # Keep logical filenames when a build remaps the imported scenes.
    for entry in ResourceLoader.list_directory(BATTLE):
        if not entry.ends_with("/") or entry == "detail/":
            continue
        var faction := entry.trim_suffix("/")
        var folder := BATTLE.path_join(faction)
        for file in ResourceLoader.list_directory(folder):
            if file.ends_with(".glb"):
                models["guard_" + faction + "_" + file.get_basename()] = folder.path_join(file)
    if models.is_empty():
        push_error("Expected imported guard scenes under " + BATTLE)
        return false
    for hero in HEROES:
        models[hero] = riders.path_join(hero + ".res") if riders else ""
    var suffix := ".lod.json" if action == "pack" else ".res"
    var files := ResourceLoader.list_directory(source) if source == PACKS else DirAccess.get_files_at(source)
    for file in files:
        if file.ends_with(suffix) and not models.has(file.trim_suffix(suffix)):
            push_error("Unexpected actor " + file)
            return false
    if dest and DirAccess.make_dir_recursive_absolute(dest) != OK:
        push_error("Cannot create " + dest)
        return false
    var totals := Vector3i.ZERO
    for key in models:
        var shape := source_shape(key, models[key])
        var path := source.path_join(key + suffix)
        if shape.is_empty() or not (FileAccess.file_exists(path) if action == "pack" else ResourceLoader.exists(path)):
            push_error("Missing LOD0 or levels for " + key)
            return false
        var pack: Resource
        if action == "pack":
            pack = from_json(FileAccess.get_file_as_string(path), shape)
        else:
            pack = ResourceLoader.load(path, "", ResourceLoader.CACHE_MODE_IGNORE)
        if not valid(pack, shape):
            push_error("Stale source signature or invalid levels in " + path)
            return false
        var levels: Array = pack.get_meta("main_levels")[0]
        totals += Vector3i(shape[1], levels[1].size() / 6, levels[3].size() / 6)
        if action == "export":
            var out := FileAccess.open(dest.path_join(key + ".lod.json"), FileAccess.WRITE)
            if not out:
                push_error("Cannot export " + key)
                return false
            out.store_string(to_json(pack))
            out.close()
        elif action == "pack":
            if ResourceSaver.save(pack, dest.path_join(key + ".res"), ResourceSaver.FLAG_COMPRESS) != OK:
                push_error("Cannot pack " + key)
                return false
    print(action, " completed for ", models.size(), " actors. LOD0/1/2 triangles ", totals)
    return true

func source_shape(key: String, path: String) -> Array:
    var hero := HEROES.has(key)
    var mesh: ArrayMesh
    if hero:
        if path.is_empty():
            return HEROES[key]
        mesh = ResourceLoader.load(path)
    else:
        var packed := load(path) as PackedScene
        if not packed:
            return []
        var scene := packed.instantiate()
        var parts := scene.find_children("*", "MeshInstance3D", true, false)
        if parts.size() == 1 and parts[0].skin:
            mesh = parts[0].mesh
        scene.free()
    if not mesh or mesh.get_surface_count() != 1 or mesh.surface_get_primitive_type(0) != Mesh.PRIMITIVE_TRIANGLES:
        return []
    var vertices := mesh.surface_get_array_len(0)
    if vertices <= 0 or vertices >= 65536:
        return []
    var shape := [vertices, mesh.surface_get_array_index_len(0) / 3, signature(mesh.get("_surfaces")[0], hero)]
    return [] if hero and shape != HEROES[key] else shape

func signature(surface: Dictionary, hero: bool) -> String:
    var digest := HashingContext.new()
    digest.start(HashingContext.HASH_SHA256)
    for field in ["vertex_data", "attribute_data", "index_data", "skin_data"]:
        if hero and field in ["attribute_data", "skin_data"]:
            continue
        if surface.has(field) and not surface[field].is_empty():
            digest.update(surface[field])
        elif field != "attribute_data":
            return ""
    return digest.finish().hex_encode()

func valid(pack: Resource, shape: Array) -> bool:
    if not pack or pack.has_meta("shadow_levels") or pack.has_meta("shadow_signature"):
        return false
    var side = pack.get_meta("side", 0.0)
    var hash_bytes = pack.get_meta("main_signature", PackedByteArray())
    var surfaces = pack.get_meta("main_levels", [])
    if not side is float or not is_finite(side) or side <= 0.0 or not hash_bytes is PackedByteArray \
            or hash_bytes.size() != 32 or hash_bytes.hex_encode() != shape[2]:
        return false
    if not surfaces is Array or surfaces.size() != 1 or not surfaces[0] is Array or surfaces[0].size() != 4:
        return false
    var cuts: Array = surfaces[0]
    var limit: int = shape[1] * 6
    for slot in [0, 2]:
        var data = cuts[slot + 1]
        if cuts[slot] != (1.0 if slot == 0 else 3.5) or not data is PackedByteArray \
                or data.is_empty() or data.size() >= limit or data.size() % 6:
            return false
        limit = data.size()
        for i in range(0, limit, 6):
            var a: int = data.decode_u16(i)
            var b: int = data.decode_u16(i + 2)
            var c: int = data.decode_u16(i + 4)
            if a >= shape[0] or b >= shape[0] or c >= shape[0] or a == b or a == c or b == c:
                return false
    return true

func to_json(pack: Resource) -> String:
    var cuts: Array = pack.get_meta("main_levels")[0]
    var levels := []
    for slot in [1, 3]:
        var data: PackedByteArray = cuts[slot]
        var indices := PackedInt32Array()
        indices.resize(data.size() / 2)
        for i in indices.size():
            indices[i] = data.decode_u16(i * 2)
        levels.append(indices)
    return JSON.stringify({"signature": pack.get_meta("main_signature").hex_encode(),
            "side": pack.get_meta("side"), "surfaces": [levels]}, "", true, true)

func from_json(text: String, shape: Array) -> Resource:
    var data = JSON.parse_string(text)
    if not data is Dictionary or data.get("signature") != shape[2] or not data.get("side") is float:
        return null
    var surfaces = data.get("surfaces")
    if not surfaces is Array or surfaces.size() != 1 or not surfaces[0] is Array or surfaces[0].size() != 2:
        return null
    var levels := []
    for indices in surfaces[0]:
        if not indices is Array:
            return null
        var blob := PackedByteArray()
        blob.resize(indices.size() * 2)
        for i in indices.size():
            var v = indices[i]
            if not v is float or v < 0 or v >= shape[0] or v != int(v):
                return null
            blob.encode_u16(i * 2, int(v))
        levels.append_array([1.0 if levels.is_empty() else 3.5, blob])
    var pack := Resource.new()
    pack.set_meta("side", data.side)
    pack.set_meta("main_signature", shape[2].hex_decode())
    pack.set_meta("main_levels", [levels])
    return pack
