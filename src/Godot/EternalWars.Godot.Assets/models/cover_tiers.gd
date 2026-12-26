@tool
extends EditorScenePostImport

# Preserve tangents, tint and roughness. Store the pack's original Low path
# on each shared material so loading the meshes never loads another tier.
func _post_import(scene: Node) -> Object:
    for node in scene.find_children("*", "MeshInstance3D", true, false):
        var mesh: ArrayMesh = node.mesh
        if mesh.get_surface_count() != 1:
            push_error("Expected one ground cover surface on " + str(node.name))
            return null
        var material: BaseMaterial3D = mesh.surface_get_material(0)
        if material.has_meta("cover_albedo"):
            continue
        if not material.albedo_texture:
            push_error("Missing ground cover albedo on " + str(node.name))
            return null
        var path := material.albedo_texture.resource_path.trim_prefix("res://shared/models/")
        material.set_meta("cover_albedo", path)
        material.albedo_texture = null
    return scene
