# Run on the revealed forest with Low graphics, --fixed-fps 24 and --autoinput=7:key:Enter.
# Compare the live shared texels to the original vertex math with the same shader TIME (ADR-729).
# With Fsr2 selected, pass --expect-fsr2 to verify the motion-vector fallback instead.
extends SceneTree

const CONTROL := """
shader_type canvas_item;
render_mode unshaded, blend_disabled;
#define TREE_WIND
#include "res://shared/shaders/foliage_motion.gdshaderinc"
uniform sampler2D transforms : filter_nearest, repeat_disable;
void fragment() {
    ivec2 at = ivec2(FRAGCOORD.xy) * ivec2(4, 1);
    mat4 model = mat4(texelFetch(transforms, at, 0), texelFetch(transforms, at+ivec2(1,0), 0),
                      texelFetch(transforms, at+ivec2(2,0), 0), texelFetch(transforms, at+ivec2(3,0), 0));
    COLOR = vec4(bend_tree(vec3(0.0), model, 1.0, vec4(0.0)), 1.0);
}
"""

var failed := false

func _initialize():
    root.gui_disable_input = true
    root.unfocusable = true
    root.content_scale_size = Vector2i(1280,720)
    root.content_scale_mode = Window.CONTENT_SCALE_MODE_VIEWPORT
    root.content_scale_aspect = Window.CONTENT_SCALE_ASPECT_KEEP
    change_scene_to_file.call_deferred("res://Main.tscn")
    run()

func check(ok: bool, message: String):
    if not ok:
        failed = true
        push_error(message)

func gather(objects: Node, data: Image) -> Dictionary:
    var slots := {}
    var shared := 0
    for node in objects.find_children("*", "MultiMeshInstance3D", true, false):
        if not node.is_visible_in_tree() or not node.multimesh: continue
        var multi: MultiMesh = node.multimesh
        if not multi.use_custom_data or not multi.mesh.resource_name.begins_with("tree_"): continue
        for i in multi.visible_instance_count:
            var value := multi.get_instance_custom_data(i)
            check(value.a == -1, "Missing shared wind slot")
            var cell := Vector2i(int(value.r), int(value.g))
            var t := multi.get_instance_transform(i)
            if slots.has(cell):
                check(slots[cell] == t, "Slot collision")
                shared += 1
                continue
            slots[cell] = t
            var col := cell.x * 4
            for v in [t.basis.x, t.basis.y, t.basis.z, t.origin]:
                data.set_pixel(col, cell.y, Color(v.x, v.y, v.z, 1 if col % 4 == 3 else 0))
                col += 1
    print("Wind slots ", slots.size(), " reused ", shared)
    check(shared > 0, "No shared shadow and colour wind slots")
    return slots

func compare(actual: Image, control: Image, slots: Dictionary, previous: Image):
    var error := 0.0
    var motion := 0.0
    for cell in slots:
        var a := actual.get_pixelv(cell)
        var b := control.get_pixelv(cell)
        error = maxf(error, Vector3(a.r-b.r, a.g-b.g, a.b-b.b).length())
        if previous: motion += absf(previous.get_pixelv(cell).r - a.r)
    print("Peak wind error ", error, " motion ", motion)
    check(error < 0.01, "Cached bend and shader differ")
    check(not previous or motion > 0.01, "Tree motion froze")

func run():
    for frame in 48: await RenderingServer.frame_post_draw
    var fog := root.get_node("Main/Game/World/Level0/Fog/FogPass") as MeshInstance3D
    var material_fog := fog.material_override as ShaderMaterial
    var field := material_fog.get_shader_parameter("edge_field") as Texture2D
    check(material_fog.get_shader_parameter("use_edge_cache") and field and field.get_size() == Vector2(768,1280),
        "Missing Low sky and cliff field")
    var objects := root.get_node("Main/Game/World/Level0/Objects")
    var live := objects.get_node_or_null("TreeWind") as SubViewport
    if OS.get_cmdline_user_args().has("--expect-fsr2"):
        check(root.scaling_3d_mode == Viewport.SCALING_3D_MODE_FSR2, "FSR2 expected")
        check(not live or live.render_target_update_mode == SubViewport.UPDATE_DISABLED,
            "Temporal scaling needs the previous wind too")
        if failed: quit(1)
        else: root.close_requested.emit()
        return
    if not live:
        push_error("No live wind cache")
        quit(1)
        return
    var data := Image.create(live.size.x * 4, live.size.y, false, Image.FORMAT_RGBAF)
    var slots := gather(objects, data)
    var port := SubViewport.new()
    port.size = live.size
    port.use_hdr_2d = true
    port.disable_3d = true
    port.render_target_update_mode = SubViewport.UPDATE_ALWAYS
    root.add_child(port)
    var material := ShaderMaterial.new()
    material.shader = Shader.new()
    material.shader.code = CONTROL
    material.set_shader_parameter("sway", 1.0)
    material.set_shader_parameter("transforms", ImageTexture.create_from_image(data))
    var rect := ColorRect.new()
    rect.material = material
    rect.size = Vector2(port.size)
    port.add_child(rect)
    var previous: Image
    for delay in [6, 15]:
        for frame in delay: await RenderingServer.frame_post_draw
        var actual := live.get_texture().get_image()
        compare(actual, port.get_texture().get_image(), slots, previous)
        previous = actual
    port.queue_free()
    root.get_camera_3d().call("FrameCinematic")
    for frame in 6: await RenderingServer.frame_post_draw
    check(live.render_target_update_mode == SubViewport.UPDATE_DISABLED, "Wind cache stayed enabled in cinematic")
    check(not material_fog.get_shader_parameter("use_edge_cache"), "Cinematic view kept cached sky and cliff cells")
    if failed: quit(1)
    else: root.close_requested.emit()
