# Offline Forward+ prototype (ADR-716). Run with the imported game project, --audio-driver Dummy
# and -- --geometry-dir=<existing output folder>. The game and its native cascades are untouched.
extends SceneTree

const STILL := 2
const LIVE := 4
const RESOLUTION := 1024
const SPAN := 32.0
const DEPTH := 48.0

# Encode nearest light-space depth in a floating-point colour attachment. White is empty.
const DEPTH_SHADER := """
shader_type spatial;
render_mode unshaded, cull_disabled;
uniform float depth_range;
void fragment() {
    ALBEDO = vec3(-VERTEX.z / depth_range);
}
"""

const RECEIVER_SHADER := """
shader_type spatial;
render_mode unshaded;
uniform sampler2D diffuse : source_color, hint_default_white, repeat_enable;
uniform sampler2D static_depth : filter_nearest, repeat_disable;
uniform sampler2D moving_depth : filter_nearest, repeat_disable;
uniform mat4 world_to_sun;
uniform vec2 span_depth;
uniform vec3 towards_sun;
uniform vec2 uv_scale = vec2(1.0);
uniform vec3 tint : source_color = vec3(1.0);
uniform bool vertex_colour;
varying vec3 position;
varying vec3 normal;

void vertex() {
    position = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
    normal = MODEL_NORMAL_MATRIX * NORMAL;
}

float visibility(vec3 point) {
    vec3 p = (world_to_sun * vec4(point, 1.0)).xyz;
    vec2 uv = vec2(0.5) + vec2(p.x, -p.y) / span_depth.x;
    float z = (-p.z - 0.035) / span_depth.y;
    vec2 texel = 1.0 / vec2(textureSize(static_depth, 0));
    if (any(lessThan(uv, texel)) || any(greaterThan(uv, 1.0 - texel))) {
        return 1.0;
    }
    float lit = 0.0;
    for (int x = -1; x <= 1; x++) {
        for (int y = -1; y <= 1; y++) {
            vec2 tap = uv + vec2(float(x), float(y)) * texel;
            // Merge before filtering. Overlapping casters must only block a sample once.
            float nearest = min(texture(static_depth, tap).r, texture(moving_depth, tap).r);
            lit += step(z, nearest);
        }
    }
    return lit / 9.0;
}

void fragment() {
    vec3 n = normalize(normal);
    float direct = max(0.0, dot(n, towards_sun)) * visibility(position + n * 0.036);
    vec3 base = texture(diffuse, UV * uv_scale).rgb * tint;
    if (vertex_colour) {
        base *= COLOR.rgb;
    }
    ALBEDO = base * (vec3(0.24, 0.28, 0.35) + vec3(1.35, 1.23, 1.05) * direct);
}
"""

var folder: String
var failed := false
var viewer := Camera3D.new()
var sun := Vector3(-0.88, 1, -0.5).normalized()
var still: SubViewport
var live: SubViewport
var reference: SubViewport
var depth_material := ShaderMaterial.new()
var receiver := Shader.new()
var surfaces: Array[ShaderMaterial] = []
var fixed_casters: Array[MeshInstance3D] = []
var previous_key: Array = []
var report: FileAccess
var hits := 0
var saved := 0

func _initialize():
    for arg in OS.get_cmdline_user_args():
        if arg.begins_with("--geometry-dir="):
            folder = arg.trim_prefix("--geometry-dir=")
    if not DirAccess.dir_exists_absolute(folder) or RenderingServer.get_current_rendering_method() != "forward_plus":
        push_error("Use Forward+ and an existing --geometry-dir")
        viewer.free()
        quit(1)
        return
    root.gui_disable_input = true
    root.unfocusable = true
    run.call_deferred()

func check(ok: bool, message: String):
    if not ok:
        failed = true
        push_error(message)

func layer(mask: int) -> SubViewport:
    var viewport := SubViewport.new()
    viewport.size = Vector2i(RESOLUTION, RESOLUTION)
    viewport.use_hdr_2d = true
    viewport.render_target_update_mode = SubViewport.UPDATE_DISABLED
    root.add_child(viewport)
    var camera := Camera3D.new()
    camera.cull_mask = mask
    camera.set_orthogonal(SPAN, 0.1, DEPTH)
    camera.environment = Environment.new()
    camera.environment.background_mode = Environment.BG_COLOR
    camera.environment.background_color = Color.WHITE
    viewport.add_child(camera)
    return viewport

func surface(texture: Texture2D) -> ShaderMaterial:
    var material := ShaderMaterial.new()
    material.shader = receiver
    material.set_shader_parameter("diffuse", texture)
    material.set_shader_parameter("span_depth", Vector2(SPAN, DEPTH))
    surfaces.append(material)
    return material

# Explicit opaque fixtures only. Trees, cloth, animated attachments and cutouts are never
# eligible for this cache. Shared meshes remain immutable throughout the experiment.
func model(path: String, width: float, point: Vector3, mask: int) -> Node3D:
    var anchor := Node3D.new()
    root.add_child(anchor)
    anchor.position = point
    var scene := load("res://shared/models/" + path + ".glb") as PackedScene
    if not scene:
        check(false, "Missing model " + path)
        return anchor
    var imported := scene.instantiate()
    var parts := imported.find_children("*", "MeshInstance3D", true, false)
    var mesh: ArrayMesh = parts[0].mesh if parts.size() == 1 else null
    imported.free()
    if not mesh:
        check(false, "Expected one mesh in " + path)
        return anchor
    var box := mesh.get_aabb()
    var scale := width / maxf(box.size.x, box.size.z)
    var visible := MeshInstance3D.new()
    visible.mesh = mesh
    visible.scale = Vector3.ONE * scale
    visible.position = Vector3(-box.get_center().x, -box.position.y, -box.get_center().z) * scale
    for i in mesh.get_surface_count():
        var source := mesh.surface_get_material(i) as BaseMaterial3D
        if not source or source.transparency != BaseMaterial3D.TRANSPARENCY_DISABLED:
            check(false, "Expected opaque surfaces in " + path)
            visible.free()
            return anchor
        var paint := source.albedo_texture
        if path.begins_with("creatures/guard_"):
            var id := path.get_file().trim_prefix("guard_").replace("_", ".")
            paint = load("res://shared/models/creatures/textures/icon_creature_" + id + ".png")
            check(paint != null, "Missing guard paint for " + path)
        var material := surface(paint)
        material.set_shader_parameter("tint", source.albedo_color)
        material.set_shader_parameter("vertex_colour", source.vertex_color_use_as_albedo)
        visible.set_surface_override_material(i, material)
    anchor.add_child(visible)
    var caster := MeshInstance3D.new()
    caster.mesh = mesh
    caster.transform = visible.transform
    caster.material_override = depth_material
    caster.layers = mask
    anchor.add_child(caster)
    if mask == STILL:
        fixed_casters.append(caster)
    return anchor

func draw(label: String, expect_hit: bool):
    var focus := viewer.project_position(viewer.get_viewport().get_visible_rect().size * 0.5, 15.0)
    var light_pose := Transform3D(Basis.looking_at(-sun), focus + sun * DEPTH * 0.5)
    var key := [light_pose, viewer.global_transform, viewer.get_camera_projection(), still.size]
    for caster in fixed_casters:
        key.append([caster.mesh, caster.global_transform, caster.is_visible_in_tree()])
    var hit := previous_key == key
    check(hit == expect_hit, "Unexpected cache state on " + label)
    for viewport in [still, live, reference]:
        viewport.get_camera_3d().transform = light_pose
    still.render_target_update_mode = SubViewport.UPDATE_DISABLED if hit else SubViewport.UPDATE_ONCE
    if not hit:
        previous_key = key
    live.render_target_update_mode = SubViewport.UPDATE_ONCE
    # A third, independent full redraw is for verification only.
    reference.render_target_update_mode = SubViewport.UPDATE_ONCE
    for material in surfaces:
        material.set_shader_parameter("world_to_sun", light_pose.affine_inverse())
        material.set_shader_parameter("towards_sun", sun)
        material.set_shader_parameter("static_depth", still.get_texture())
        material.set_shader_parameter("moving_depth", live.get_texture())
    await RenderingServer.frame_post_draw
    var full := triangles(reference)
    var moving := triangles(live)
    var rebuilt := 0 if hit else triangles(still)
    check(moving > 0 and full > moving, "Depth pass missing on " + label)
    check(hit or full == moving + rebuilt, "Unexpected static submissions on " + label)
    if hit:
        check(still.render_target_update_mode == SubViewport.UPDATE_DISABLED, "Static layer still updating")
        hits += 1
        saved += full - moving
    var frame := root.get_texture().get_image()
    check(frame.save_png(folder.path_join(label + ".png")) == OK, "Cannot write capture")
    for material in surfaces:
        material.set_shader_parameter("static_depth", reference.get_texture())
        material.set_shader_parameter("moving_depth", reference.get_texture())
    await RenderingServer.frame_post_draw
    var matches := frame.get_data() == root.get_texture().get_image().get_data()
    check(matches, "Merged shadows differ from full redraw on " + label)
    report.store_csv_line([label, hit, rebuilt, moving, full, matches])
    if hit:
        # A blank or disconnected shadow pass would also match the reference.
        # Both maps must independently contribute shadows to the ground.
        for only in [still, live]:
            surfaces[0].set_shader_parameter("static_depth", only.get_texture())
            surfaces[0].set_shader_parameter("moving_depth", only.get_texture())
            await RenderingServer.frame_post_draw
            check(frame.get_data() != root.get_texture().get_image().get_data(), "Missing shadow contribution on " + label)

func triangles(viewport: SubViewport) -> int:
    return viewport.get_render_info(Viewport.RENDER_INFO_TYPE_VISIBLE, Viewport.RENDER_INFO_PRIMITIVES_IN_FRAME)

func run():
    report = FileAccess.open(folder.path_join("static-shadow-cache.csv"), FileAccess.WRITE)
    if not report:
        push_error("Cannot write report")
        viewer.free()
        quit(1)
        return
    report.store_csv_line(["pose", "cache_hit", "static_triangles", "live_triangles", "reference_triangles", "same_pixels"])
    receiver.code = RECEIVER_SHADER
    depth_material.shader = Shader.new()
    depth_material.shader.code = DEPTH_SHADER
    depth_material.set_shader_parameter("depth_range", DEPTH)
    viewer.cull_mask = 1
    root.add_child(viewer)
    # Adventure map travel pose, 15 m, without HUD or time-dependent effects.
    viewer.position = Vector3(0, 13.67259, 6.16931)
    viewer.look_at(Vector3.ZERO)
    still = layer(STILL)
    live = layer(LIVE)
    reference = layer(STILL | LIVE)
    var ground := MeshInstance3D.new()
    var plane := PlaneMesh.new()
    plane.size = Vector2(80, 80)
    ground.mesh = plane
    ground.material_override = surface(load("res://shared/textures/terrain/grass.png"))
    ground.material_override.set_shader_parameter("uv_scale", Vector2(10, 10))
    ground.material_override.set_shader_parameter("tint", Color(0.7, 0.59, 0.72))
    root.add_child(ground)
    var home := model("nature/building_alpine_home", 4, Vector3(-3, 0, -2), STILL)
    model("nature/building_bell_chapel", 3, Vector3(4, 0, -2), STILL)
    model("scenery/scenery_rock_large_rock", 2.5, Vector3(-5, 0, 3), STILL)
    var guard := model("creatures/guard_academy_iron-golem", 1.4, Vector3(0, 0, 1), LIVE)
    if not failed:
        await draw("cold", false)
        guard.position.x += 2
        await draw("moving", true)
        home.position.x -= 2
        await draw("edited", false)
        home.hide()
        await draw("hidden", false)
        home.show()
        await draw("restored", false)
        sun = sun.rotated(Vector3.UP, 1.2)
        await draw("afternoon", false)
        viewer.position.x += 1.25
        await draw("pan", false)
        guard.position.z += 2
        await draw("moving_again", true)
        check(hits == 2 and saved > 0, "No static work saved")
    report.close()
    print("Static shadow cache: ", hits, " hits, ", saved, " avoided depth triangles across hits")
    quit(1 if failed else 0)
