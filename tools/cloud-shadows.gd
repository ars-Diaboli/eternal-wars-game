# Run the game on tools/smoke/coasts.ewmap.json with --fixed-fps 24,
# --autoinput=7:key:Enter and --geometry-tier=High or Low matching the settings.
# Check the actual map materials (ADR-716, ADR-719), then compare the shared include against its
# procedural control in the same frame so both paths use the same shader TIME.
extends SceneTree

const SIDE := 256
const SAMPLE := """
shader_type canvas_item;
render_mode unshaded;
#include "res://shared/shaders/cloud_shadows.gdshaderinc"
void fragment() {
    float light = clouds_at(floor(UV * 256.0) - 1.0);
    COLOR = vec4(vec3(light), 1.0);
}
"""

var failed := false

func _initialize():
    root.gui_disable_input = true
    root.unfocusable = true
    change_scene_to_file.call_deferred("res://Main.tscn")
    run()

func check(ok: bool, message: String):
    if not ok:
        failed = true
        push_error(message)

func shared_field(level: Node) -> Texture2D:
    var low := OS.get_cmdline_user_args().has("--geometry-tier=Low")
    var ground := "terrain_splat_low.gdshader" if low else "terrain_splat.gdshader"
    var count := {ground: 0, "water.gdshader": 0}
    var field: Texture2D
    for node in level.find_children("*", "MeshInstance3D", true, false):
        if not node.is_visible_in_tree() or not node.mesh or node.mesh.get_surface_count() == 0:
            continue
        var material := node.get_active_material(0) as ShaderMaterial
        if not material or not material.shader:
            continue
        var file := material.shader.resource_path.get_file()
        if not count.has(file):
            continue
        count[file] += 1
        var texture := material.get_shader_parameter("cloud_field") as Texture2D
        check(texture != null and material.get_shader_parameter("use_cloud_field") == true, "Missing cloud field on " + file)
        if not field:
            field = texture
        check(field == texture, "Different cloud textures bound across the shore")
    print("Cloud receivers ", count)
    check(count[ground] > 0 and count["water.gdshader"] > 0, "Expected live terrain and water on the same level")
    check(field != null and field.get_size() == Vector2(SIDE, SIDE), "Unexpected cloud texture size")
    return field

func sample_rect(port: SubViewport, column: int, shader: Shader, texture: Texture2D):
    var material := ShaderMaterial.new()
    material.shader = shader
    material.set_shader_parameter("use_cloud_field", texture != null)
    if texture:
        material.set_shader_parameter("cloud_field", texture)
    var rect := ColorRect.new()
    rect.position.x = column * SIDE
    rect.size = Vector2(SIDE, SIDE)
    rect.material = material
    port.add_child(rect)

func compare(image: Image, previous: Image):
    var peak := 0.0
    var total := 0.0
    var drift := 0.0
    var blank := 0.0
    for y in SIDE:
        for x in SIDE:
            var actual := image.get_pixel(x, y).r
            var delta := absf(actual - image.get_pixel(x + SIDE, y).r)
            peak = maxf(peak, delta)
            total += delta
            blank += image.get_pixel(x + SIDE * 2, y).r
            if previous:
                drift += absf(actual - previous.get_pixel(x, y).r)
    var samples := float(SIDE * SIDE)
    print("Cloud factor peak error ", peak, " mean ", total / samples, " mean drift ", drift / samples)
    check(peak < 0.02 and total / samples < 0.002, "Cloud texture diverged from procedural control")
    check(blank == 0.0, "Shader bypassed the cloud texture")
    check(not previous or drift / samples > 0.0005, "Cloud field did not drift")

func run():
    for frame in 46:
        await RenderingServer.frame_post_draw
    var level := root.get_node_or_null("Main/Game/World/Level0")
    if not level:
        push_error("No game map")
        quit(1)
        return
    var field := shared_field(level)
    if failed:
        quit(1)
        return

    var port := SubViewport.new()
    port.size = Vector2i(SIDE * 3, SIDE)
    port.disable_3d = true
    port.use_hdr_2d = true
    port.render_target_update_mode = SubViewport.UPDATE_ALWAYS
    root.add_child(port)
    var shader := Shader.new()
    shader.code = SAMPLE
    sample_rect(port, 0, shader, field)
    sample_rect(port, 1, shader, null)
    # A black lattice must remove every cloud. This catches accidental use of the
    # procedural path for both columns, even when the real texture is still bound.
    var black := Image.create(1, 1, false, Image.FORMAT_RGH)
    black.fill(Color.BLACK)
    sample_rect(port, 2, shader, ImageTexture.create_from_image(black))
    var previous: Image
    for delay in [6, 24]:
        for frame in delay:
            await RenderingServer.frame_post_draw
        var current := port.get_texture().get_image()
        compare(current, previous)
        previous = current
    check(shared_field(level) == field, "Cloud texture replaced during drift")
    port.queue_free()
    if failed:
        quit(1)
    else:
        root.close_requested.emit()
