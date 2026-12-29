# Offline cloud lighting for the town sky. Run with a GPU, outside the game loop.
extends SceneTree

const SIZE := Vector2i(4096, 768)
# Noise offset, cloud cover, vertical scale, wind shear, light from the right.
const WEATHER := {
    "haven": [5.0, .45, 1.01, .16, -1.0],
    "sylvan": [22.0, .58, 1.14, .27, -1.0],
    "academy": [39.0, .46, .82, .21, -1.0],
    "necropolis": [48.0, .62, .92, .44, -1.0],
    "inferno": [64.0, .55, 1.58, -.21, -1.0],
    "dungeon": [73.0, .60, .91, -.36, 1.0],
    "stronghold": [89.0, .48, .85, -.47, 1.0],
    "swamp-bestiary": [105.0, .58, 1.31, .23, 1.0],
}

func binding(kind: int, slot: int, resources: Array) -> RDUniform:
    var uniform := RDUniform.new()
    uniform.uniform_type = kind
    uniform.binding = slot
    for resource in resources:
        uniform.add_id(resource)
    return uniform

func _initialize():
    var args := OS.get_cmdline_user_args()
    if args.is_empty() or DirAccess.make_dir_recursive_absolute(args[0]) != OK:
        printerr("Supply the destination texture directory.")
        quit(1)
        return
    var gpu := RenderingServer.create_local_rendering_device()
    if not gpu:
        printerr("Cloud baking needs a RenderingDevice.")
        quit(1)
        return
    var source := RDShaderSource.new()
    source.source_compute = FileAccess.get_file_as_string(get_script().resource_path.get_basename() + ".glsl")
    var code := gpu.shader_compile_spirv_from_source(source)
    if not code.compile_error_compute.is_empty():
        printerr(code.compile_error_compute)
        quit(1)
        return
    var shader := gpu.shader_create_from_spirv(code)
    var pipeline := gpu.compute_pipeline_create(shader)

    var lattice := RDTextureFormat.new()
    lattice.texture_type = RenderingDevice.TEXTURE_TYPE_3D
    lattice.format = RenderingDevice.DATA_FORMAT_R8_UNORM
    lattice.width = 128
    lattice.height = 128
    lattice.depth = 128
    lattice.usage_bits = RenderingDevice.TEXTURE_USAGE_SAMPLING_BIT
    var rng := RandomNumberGenerator.new()
    rng.seed = 827
    var data := PackedByteArray()
    data.resize(128 * 128 * 128)
    for i in data.size():
        data[i] = rng.randi() & 255
    var field := gpu.texture_create(lattice, RDTextureView.new(), [data])
    var state := RDSamplerState.new()
    state.mag_filter = RenderingDevice.SAMPLER_FILTER_LINEAR
    state.min_filter = RenderingDevice.SAMPLER_FILTER_LINEAR
    state.repeat_u = RenderingDevice.SAMPLER_REPEAT_MODE_REPEAT
    state.repeat_v = RenderingDevice.SAMPLER_REPEAT_MODE_REPEAT
    state.repeat_w = RenderingDevice.SAMPLER_REPEAT_MODE_REPEAT
    var sampler := gpu.sampler_create(state)
    var target := gpu.storage_buffer_create(SIZE.x * SIZE.y * 4)
    var inputs := gpu.uniform_set_create([
        binding(RenderingDevice.UNIFORM_TYPE_SAMPLER_WITH_TEXTURE, 0, [sampler, field]),
        binding(RenderingDevice.UNIFORM_TYPE_STORAGE_BUFFER, 1, [target])], shader, 0)
    var status := OK
    for town in WEATHER:
        if args.size() > 1 and not args.has(town):
            continue
        # Submit strips so a slow graphics card still services the desktop.
        for y in range(0, SIZE.y, 48):
            var params := PackedFloat32Array(WEATHER[town] + [SIZE.x, SIZE.y, y]).to_byte_array()
            var list := gpu.compute_list_begin()
            gpu.compute_list_bind_compute_pipeline(list, pipeline)
            gpu.compute_list_bind_uniform_set(list, inputs, 0)
            gpu.compute_list_set_push_constant(list, params, params.size())
            gpu.compute_list_dispatch(list, SIZE.x >> 3, 6, 1)
            gpu.compute_list_end()
            gpu.submit()
            gpu.sync()
        var image := Image.create_from_data(SIZE.x, SIZE.y, false, Image.FORMAT_RGBA8, gpu.buffer_get_data(target))
        image.convert(Image.FORMAT_RGB8)
        status = image.save_png(args[0].path_join(town + ".png"))
        if status != OK:
            printerr("Could not save ", town)
            break
        print("Baked ", town)
    for resource in [inputs, target, sampler, field, pipeline, shader]:
        gpu.free_rid(resource)
    gpu.free()
    quit(status)
