# Inspect the exact, post-import streams that SceneryLod uses. Run via geometry-order.ps1.
extends "geometry-index.gd"

const CONTROL := "scenery/scenery_landmark_scarlet_hollow"

func _initialize():
    var args := OS.get_cmdline_user_args()
    if args.size() != 3 or args[0] not in ["inspect", "reorder"] or not DirAccess.dir_exists_absolute(args[1]):
        push_error("Use -- inspect|reorder <scratch directory> <input levels directory>")
        quit(1)
        return
    for model in PILOTS + [CONTROL]:
        if not visit(model, args[0], args[1], args[2]):
            push_error("Invalid imported mesh, levels or permutation for " + model)
            quit(1)
            return
    quit()

func imported(model: String) -> ArrayMesh:
    var tree := (load("res://shared/models/" + model + ".glb") as PackedScene).instantiate()
    var nodes := tree.find_children("*", "MeshInstance3D", true, false)
    var mesh: ArrayMesh = nodes[0].mesh if nodes.size() == 1 else null
    tree.free()
    return mesh

func visit(model: String, mode: String, folder: String, source: String) -> bool:
    var name := model.get_file()
    var stem := folder.path_join(name)
    var path := source.path_join(name + ".res")
    var mesh := imported(model)
    var levels: Resource = load(path) if model != CONTROL else null
    if not mesh or not mesh.shadow_mesh or (model != CONTROL and not levels):
        return false
    var light_name := model.get_base_dir().path_join("256").path_join(name)
    var light := imported(light_name) if ResourceLoader.exists("res://shared/models/" + light_name + ".glb") else mesh
    if not light or not light.shadow_mesh:
        return false
    for role in ["main", "shadow"]:
        var target: ArrayMesh = mesh if role == "main" else mesh.shadow_mesh
        var other: ArrayMesh = light if role == "main" else light.shadow_mesh
        var signature := fingerprint(target)
        if signature != fingerprint(other) or (levels and signature != levels.get_meta(role + "_signature")):
            return false
    if mode == "reorder":
        return not levels or reorder(levels, path, stem)

    var data := {"model": name, "authored": levels != null, "surfaces": []}
    for role in ["main", "shadow"]:
        var target: ArrayMesh = mesh if role == "main" else mesh.shadow_mesh
        var surfaces: Array = target.get("_surfaces")
        for i in surfaces.size():
            var surface: Dictionary = surfaces[i]
            var cuts: Array = levels.get_meta(role + "_levels")[i] if levels else surface.get("lods", [])
            var material := mesh.surface_get_material(i) as BaseMaterial3D
            var record := describe(surface, target.surface_get_arrays(i), cuts)
            if record.is_empty() or not material:
                return false
            record.merge({"role": role, "surface": i, "material": material.resource_name,
                "opaque": material.transparency == BaseMaterial3D.TRANSPARENCY_DISABLED})
            data.surfaces.append(record)
    var file := FileAccess.open(stem + ".buffers.json", FileAccess.WRITE)
    if not file:
        return false
    file.store_string(JSON.stringify(data))
    return file.get_error() == OK

func describe(surface: Dictionary, arrays: Array, cuts: Array) -> Dictionary:
    var n: int = surface.vertex_count
    if n < 1 or n >= 65536 or surface.primitive != Mesh.PRIMITIVE_TRIANGLES or surface.has("skin_data") or cuts.size() % 2:
        return {}
    var points: PackedVector3Array = arrays[Mesh.ARRAY_VERTEX]
    var format: int = surface.format
    var pos := RenderingServer.mesh_surface_get_format_vertex_stride(format, n)
    var normal := RenderingServer.mesh_surface_get_format_normal_tangent_stride(format, n)
    var attrib := RenderingServer.mesh_surface_get_format_attribute_stride(format, n)
    var raw: PackedByteArray = surface.vertex_data
    var attributes: PackedByteArray = surface.get("attribute_data", PackedByteArray())
    if raw.size() != n * (pos + normal) or attributes.size() != n * attrib or points.size() != n:
        return {}
    var streams := [raw.slice(0, n * pos), raw.slice(n * pos), attributes]
    var data := {"streams": [], "positions": Marshalls.raw_to_base64(points.to_byte_array()),
        "levels": [[0, Marshalls.raw_to_base64(surface.index_data)]]}
    for stream in streams:
        if stream.size():
            data.streams.append(Marshalls.raw_to_base64(stream))
    for j in range(0, cuts.size(), 2):
        data.levels.append([cuts[j], Marshalls.raw_to_base64(cuts[j + 1])])
    return data

# Trust only a permutation of the exact oriented triangles, including multiplicity.
func triangles(data: PackedByteArray) -> PackedInt64Array:
    var keys := PackedInt64Array()
    for i in range(0, data.size(), 6):
        keys.append(data.decode_u32(i) | (data.decode_u16(i + 4) << 32))
    keys.sort()
    return keys

func reorder(levels: Resource, path: String, stem: String) -> bool:
    var proposal = JSON.parse_string(FileAccess.get_file_as_string(stem + ".order.json"))
    if not proposal is Dictionary or FileAccess.file_exists(stem + ".res"):
        return false
    var changed := false
    for role in ["main", "shadow"]:
        var surfaces: Array = levels.get_meta(role + "_levels")
        for i in surfaces.size():
            var cuts: Array = surfaces[i]
            for j in range(0, cuts.size(), 2):
                var key := "%s/%d/%d" % [role, i, j / 2]
                if not proposal.has(key):
                    continue
                var before: PackedByteArray = cuts[j + 1]
                var after := Marshalls.base64_to_raw(proposal[key])
                if after.size() != before.size() or after.size() % 6 or triangles(after) != triangles(before):
                    return false
                cuts[j + 1] = after
                proposal.erase(key)
                changed = true
        levels.set_meta(role + "_levels", surfaces)
    if not proposal.is_empty():
        return false
    if not changed:
        return DirAccess.copy_absolute(path, stem + ".res") == OK
    return ResourceSaver.save(levels, stem + ".res", ResourceSaver.FLAG_COMPRESS) == OK
