# Offline cost and fidelity experiment on small, fully revealed single-level fixtures.
# Freeze weather and animation. Never expose a baked surface to a player or editor.
extends "terrain-water.gd"

const SOURCE := "res://shared/shaders/terrain_splat.gdshaderinc"
const BAKE := """
uniform int channel;
void fragment() {
    vec3 normal, base, glow;
    float spec, rough, occ;
    ground_surface(UV, UV2, normal, base, glow, spec, rough, occ);
    ALBEDO = base;
    if (channel == 1) ALBEDO = normal * 0.5 + 0.5;
    if (channel == 2) ALBEDO = vec3(spec, rough, occ);
    if (channel == 3) ALBEDO = glow / 8.0;
}
"""
const REPLAY := """
uniform sampler2D baked0 : source_color, filter_linear_mipmap_anisotropic;
uniform sampler2D baked1 : source_color, filter_linear_mipmap_anisotropic;
uniform sampler2D baked2 : source_color, filter_linear_mipmap_anisotropic;
uniform sampler2D baked3 : source_color, filter_linear_mipmap_anisotropic;
void fragment() {
    vec2 uv = (local_position.xz / tile_size + vec2(1.5)) / (map_size + vec2(2.0));
    vec3 bent = normalize(texture(baked1, uv).rgb * 2.0 - 1.0);
    NORMAL = normalize((VIEW_MATRIX * (MODEL_MATRIX * vec4(bent, 0.0))).xyz);
    ALBEDO = texture(baked0, uv).rgb;
    vec3 packed = texture(baked2, uv).rgb;
    SPECULAR = packed.x;
    ROUGHNESS = packed.y;
    AO = packed.z;
    AO_LIGHT_AFFECT = occlusion_light_affect;
    EMISSION = texture(baked3, uv).rgb * 8.0;
    if (map_bounce.w > 0.0) {
        apply_map_irradiance(local_position.xz, bent.y, ALBEDO, EMISSION, AO, AO_LIGHT_AFFECT);
    }
}
"""

var ground: Array[MeshInstance3D] = []
var original: ShaderMaterial
var report: FileAccess
var tiles: Vector2i
var zoom := 15

func variant(body: String, unshaded: bool) -> ShaderMaterial:
    var source := FileAccess.get_file_as_string(SOURCE).get_slice("void fragment()", 0)
    var shader := Shader.new()
    shader.code = "shader_type spatial;\n" + ("render_mode unshaded;\n" if unshaded else "") + \
        "const bool cheap_ground = false;\n" + source.replace('#include "', '#include "res://shared/shaders/') + body
    var mat := ShaderMaterial.new()
    mat.shader = shader
    for entry in original.shader.get_shader_uniform_list():
        var value = original.get_shader_parameter(entry.name)
        if value != null:
            mat.set_shader_parameter(entry.name, value)
    return mat

func compare_at(density: int, mat: ShaderMaterial, cost: float, memory: int):
    for piece in ground:
        piece.material_override = mat
    await settle(55)
    var gpu: Array[float] = []
    for frame in 100:
        await RenderingServer.frame_post_draw
        gpu.append(RenderingServer.viewport_get_measured_render_time_gpu(root.get_viewport_rid()))
    gpu.sort()
    report.store_csv_line([zoom, density, cost, memory, gpu[49], gpu[94]])
    report.flush()
    if gpu[49] <= 0 or root.get_texture().get_image().save_png(folder.path_join("%s-%s.png" % [zoom, density])) != OK:
        push_error("Missing capture or timestamps")
        quit(1)

func measure():
    await settle(180)
    for node in root.get_node("Main/Game/World/Level0").find_children("*", "MeshInstance3D", true, false):
        if not node.mesh or not node.is_visible_in_tree() or not node.mesh.get_surface_count():
            continue
        var mat := node.get_active_material(0) as ShaderMaterial
        if mat and mat.shader.resource_path.ends_with("/terrain_splat.gdshader"):
            original = mat
            ground.append(node)
    if not original or not OS.get_cmdline_user_args().has("--reveal"):
        push_error("Use High with a fully revealed small test map")
        quit(1)
        return
    tiles = Vector2i(original.get_shader_parameter("map_size")) + Vector2i(2, 2)
    if tiles.x > 66 or tiles.y > 66:
        push_error("Use a map up to 64 tiles on each axis")
        quit(1)
        return
    var camera := root.get_camera_3d()
    Engine.max_fps = 0
    RenderingServer.viewport_set_measure_render_time(root.get_viewport_rid(), true)
    paused = true
    Engine.time_scale = 0
    report = FileAccess.open(folder.path_join("times.csv"), FileAccess.WRITE)
    report.store_csv_line(["zoom", "texels_per_tile", "bake_ms", "image_bytes", "gpu50", "gpu95"])
    var output := SubViewport.new()
    output.world_3d = World3D.new()
    output.render_target_update_mode = SubViewport.UPDATE_DISABLED
    root.add_child(output)
    var top := Camera3D.new()
    output.add_child(top)
    var centre := Vector3((tiles.x - 3) * .5, 0, (tiles.y - 3) * .5)
    top.look_at_from_position(centre + Vector3.UP * 30, centre, Vector3.FORWARD)
    top.set_orthogonal(tiles.y, .1, 80)
    var bake := variant(BAKE, true)
    for piece in ground:
        var clone := MeshInstance3D.new()
        clone.mesh = piece.mesh
        clone.material_override = bake
        clone.transform = piece.global_transform
        output.add_child(clone)
    var replay := variant(REPLAY, false)
    await compare_at(0, null, 0, 0)
    for density in [32, 64]:
        var start := Time.get_ticks_usec()
        var bytes := 0
        output.size = tiles * density
        for i in 4:
            bake.set_shader_parameter("channel", i)
            output.render_target_update_mode = SubViewport.UPDATE_ONCE
            await settle(2)
            var img := output.get_texture().get_image()
            img.convert(Image.FORMAT_RGBA8)
            img.generate_mipmaps()
            bytes += img.get_data_size()
            replay.set_shader_parameter("baked%s" % i, ImageTexture.create_from_image(img))
        await compare_at(density, replay, (Time.get_ticks_usec() - start) / 1000.0, bytes)
    for distance in [28, 7]:
        zoom = distance
        paused = false
        Engine.time_scale = 1.0
        camera.call("Zoom", -24 if distance == 28 else 24)
        await settle(90)
        paused = true
        Engine.time_scale = 0.0
        if absf(rad_to_deg(acos(camera.global_basis.z.y)) - (15 if distance == 28 else 30)) > .01:
            push_error("Camera did not reach %s m" % distance)
            quit(1)
            return
        await compare_at(0, null, 0, 0)
        await compare_at(64, replay, 0, 0)
    report.close()
    for piece in ground:
        piece.material_override = null
    output.queue_free()
    Engine.time_scale = 1.0
    paused = false
    root.close_requested.emit()
