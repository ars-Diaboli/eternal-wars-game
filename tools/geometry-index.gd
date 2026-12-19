# Offline transfer of Godot's imported vertex order. See docs/technical/geometry.md.
extends SceneTree

const PILOTS := [
    "nature/obstacle_pine_gate", "nature/obstacle_spruce_bowl", "nature/obstacle_stormfall",
    "nature/obstacle_tumble_snare", "nature/obstacle_rust_window",
    "scenery/scenery_landmark_sootthorn_brake", "scenery/scenery_landmark_heather_court",
    "scenery/scenery_rock_large_rock"
]

func _initialize():
    var args := OS.get_cmdline_user_args()
    var rock_only := args.size() == 3 and args[2] == "rock"
    if (args.size() != 2 and not rock_only) or not args[0] in ["export", "pack"] or not DirAccess.dir_exists_absolute(args[1]):
        push_error("Use -- export|pack <existing scratch directory> [rock]")
        quit(1)
        return
    for model in PILOTS:
        if rock_only and model != "scenery/scenery_rock_large_rock":
            continue
        var scene := (load("res://shared/models/" + model + ".glb") as PackedScene).instantiate()
        var nodes := scene.find_children("*", "MeshInstance3D", true, false)
        if nodes.size() != 1 or not nodes[0].mesh is ArrayMesh:
            push_error("Expected one imported mesh for " + model)
            quit(1)
            return
        var mesh: ArrayMesh = nodes[0].mesh
        scene.free()
        var stem := args[1].path_join(model.get_file())
        if args[0] == "export":
            export_mesh(mesh, stem)
        elif not pack(mesh, stem):
            push_error("Could not pack " + stem)
            quit(1)
            return
    quit()

func export_mesh(mesh: ArrayMesh, stem: String):
    var surfaces := []
    for i in mesh.get_surface_count():
        var arrays := mesh.surface_get_arrays(i)
        var points: PackedVector3Array = arrays[Mesh.ARRAY_VERTEX]
        var normals: PackedVector3Array = arrays[Mesh.ARRAY_NORMAL]
        var uv: PackedVector2Array = arrays[Mesh.ARRAY_TEX_UV] if arrays[Mesh.ARRAY_TEX_UV] != null else PackedVector2Array()
        surfaces.append({
            "positions": Array(points.to_byte_array().to_float32_array()),
            "normals": Array(normals.to_byte_array().to_float32_array()),
            "uv": Array(uv.to_byte_array().to_float32_array()),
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
    if not shadow or not data is Dictionary or data.get("signature") != fingerprint(mesh).hex_encode():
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
    resource.set_meta("main_signature", fingerprint(mesh))
    resource.set_meta("shadow_signature", fingerprint(shadow))
    resource.set_meta("main_levels", colors)
    resource.set_meta("shadow_levels", shadows)
    return ResourceSaver.save(resource, stem + ".res", ResourceSaver.FLAG_COMPRESS) == OK
