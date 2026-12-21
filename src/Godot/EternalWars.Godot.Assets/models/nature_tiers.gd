@tool
extends EditorScenePostImport

# Keep Godot's imported surfaces, sampler settings, wind data and tangent generation.
# Only the image references depend on the viewer. Store filenames, never Texture2Ds.
const FOLDER := "res://shared/models/nature/textures/"

func _post_import(scene: Node) -> Object:
    var parts := scene.find_children("*", "MeshInstance3D", true, false)
    if scene is MeshInstance3D:
        parts.append(scene)
    if parts.size() != 1:
        push_error("Expected one nature mesh in " + get_source_file())
        return null
    var mesh: ArrayMesh = parts[0].mesh
    var maps: Array[Dictionary] = []
    for surface in mesh.get_surface_count():
        var material := mesh.surface_get_material(surface) as BaseMaterial3D
        var slots := {}
        for channel in BaseMaterial3D.TEXTURE_MAX:
            var texture := material.get_texture(channel)
            if not texture:
                continue
            var file := texture.resource_path.get_file()
            if texture.resource_path != FOLDER + file or not file.ends_with(".png"):
                push_error("Expected an external nature map in " + get_source_file())
                return null
            slots[channel] = file
            material.set_texture(channel, null)
        # Stillwater and Ghostfire are untextured effect surfaces.
        if not slots.has(BaseMaterial3D.TEXTURE_ALBEDO) and material.resource_name not in ["Stillwater", "Ghostfire"]:
            push_error("Missing surface colour in " + get_source_file())
            return null
        maps.append(slots)
    scene.set_meta("nature_maps", maps)
    return scene
