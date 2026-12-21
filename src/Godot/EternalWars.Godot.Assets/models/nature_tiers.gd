@tool
extends EditorScenePostImport

# Keep Godot's imported surfaces, sampler settings, wind data and tangent generation.
# Only the image references depend on the viewer. Store filenames, never Texture2Ds.
func _post_import(scene: Node) -> Object:
    var folder := get_source_file().get_base_dir()
    if folder not in ["res://shared/models/nature", "res://shared/models/scenery", "res://shared/models/clutter"]:
        push_error("Unsupported tier folder: " + folder)
        return null
    var parts := scene.find_children("*", "MeshInstance3D", true, false)
    if scene is MeshInstance3D:
        parts.append(scene)
    if parts.size() != 1:
        push_error("Expected one nature mesh in " + get_source_file())
        return null
    var mesh: ArrayMesh = parts[0].mesh
    var maps: Array[Dictionary] = []
    var light_files := {}
    if get_source_file().get_file().begins_with("obstacle_"):
        var aliases = JSON.parse_string(FileAccess.get_file_as_string("res://shared/models/nature_foliage.json"))
        if not aliases is Dictionary:
            push_error("Missing foliage texture aliases")
            return null
        for pair in aliases.values():
            if pair[0] != pair[1]:
                light_files[pair[0]] = pair[1]
    for surface in mesh.get_surface_count():
        var material := mesh.surface_get_material(surface) as BaseMaterial3D
        var slots := {}
        for channel in BaseMaterial3D.TEXTURE_MAX:
            var texture := material.get_texture(channel)
            if not texture:
                continue
            var file := texture.resource_path.get_file()
            if texture.resource_path != folder + "/textures/" + file or not file.ends_with(".png"):
                push_error("Expected an external nature map in " + get_source_file())
                return null
            # Only divergent tiers need a pair. Keep the original string for all other slots.
            slots[channel] = PackedStringArray([file, light_files[file]]) if light_files.has(file) else file
            material.set_texture(channel, null)
        # Stillwater and Ghostfire are untextured effect surfaces.
        if not slots.has(BaseMaterial3D.TEXTURE_ALBEDO) and material.resource_name not in ["Stillwater", "Ghostfire"]:
            push_error("Missing surface colour in " + get_source_file())
            return null
        maps.append(slots)
    scene.set_meta("nature_maps", maps)
    return scene
