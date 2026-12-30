extends RefCounted

# Use imported detail levels just for the repeated scenery inside a town. At
# 1440p / 15 m the 0.25-0.47 m boulders are ~16-30 px, the 0.29-0.54 m brush
# ~18-34 px. Preserve the full silhouette of buildings, banners and trees.
# The complete layout including fittings stays within 75% of each study count.
const LEVELS = {
    "scenery/scenery_boulder": 2,
    "scenery/scenery_shelf_rock": 2,
    "scenery/scenery_rock_large_rock": 1,
    "scenery/scenery_rock_huge_rock": 1,
    "nature/obstacle_fern_ledge": 2,
    "nature/obstacle_lichen_erratic": 2,
    "nature/obstacle_basalt_organ": 1,
    "nature/obstacle_basalt_fangs": 1,
    "nature/wild_ice_serac": 1,
    "nature/winter_brush": 1,
}

static func reduce(key: String, mesh: ArrayMesh) -> ArrayMesh:
    if not LEVELS.has(key):
        return null

    # Godot 4.8 serializes each LOD as a distance and an index buffer. Keep
    # every more distant level at its original threshold, using the same packed
    # normals, tangents, colours and UVs. Materials are bound by surface at load.
    var surfaces: Array = mesh.get("_surfaces")
    for s in surfaces:
        var lods: Array = s.lods
        var offset: int = 2 * LEVELS[key]
        assert(lods.size() >= offset, "Reimport %s and review its detail levels" % key)
        s.index_data = lods[offset - 1]
        s.lods = lods.slice(offset)
        s.erase("material")
        _trim_vertices(s)

    var result := ArrayMesh.new()
    result.set("_surfaces", surfaces)
    return result

static func _trim_vertices(s: Dictionary) -> void:
    # Each static prop has 16-bit indices. Godot orders the vertices used by
    # coarser levels first. Check all retained levels before dropping the tail.
    var count: int = s.vertex_count
    assert(count < 65536 and not s.has("skin_data"))
    s.index_count = s.index_data.size() / 2
    var last := _last_index(s.index_data)
    for i in range(1, s.lods.size(), 2):
        last = maxi(last, _last_index(s.lods[i]))
    var used := last + 1
    assert(used <= count)

    # The vertex buffer holds a block of positions followed by normal/tangent
    # data. Leave the original AABB intact for decoding compressed positions.
    var pos := RenderingServer.mesh_surface_get_format_vertex_stride(s.format, count)
    var normal := RenderingServer.mesh_surface_get_format_normal_tangent_stride(s.format, count)
    var attr := RenderingServer.mesh_surface_get_format_attribute_stride(s.format, count)
    var packed: PackedByteArray = s.vertex_data
    assert(packed.size() == count * (pos + normal))
    assert(s.attribute_data.size() == count * attr)
    s.vertex_data = packed.slice(0, used * pos) + packed.slice(count * pos, count * pos + used * normal)
    s.attribute_data = s.attribute_data.slice(0, used * attr)
    s.vertex_count = used

static func _last_index(indices: PackedByteArray) -> int:
    var last := 0
    for i in range(0, indices.size(), 2):
        last = maxi(last, indices.decode_u16(i))
    return last
