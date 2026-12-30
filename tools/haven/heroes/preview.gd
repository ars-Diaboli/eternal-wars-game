# Render the exported GLBs directly. No resource imports or game build required.
# godot --audio-driver Dummy --rendering-method forward_plus --script preview.gd -- input_dir output_dir [--travel]
extends SceneTree

const STUDIO := 960
const TRAVEL := 256
const HEIGHT := 1.86
const CAM := Vector3(.60, .087, 1)

var view := SubViewport.new()
var camera := Camera3D.new()
var enamel := ShaderMaterial.new()
var stage := ShaderMaterial.new()
var travel := false
var portrait := false
var motion := false

func _initialize() -> void:
    GLTFDocument.register_gltf_document_extension(GLTFDocumentExtensionConvertImporterMesh.new())
    call_deferred("run")

func light_at(aim: Vector3, tint: String, power: float, key := false) -> void:
    var lamp := DirectionalLight3D.new()
    view.add_child(lamp)
    lamp.light_color = Color(tint)
    lamp.light_energy = power
    lamp.light_cull_mask = 3 if key else 2
    lamp.position = aim
    lamp.look_at(Vector3.ZERO)
    if key:
        # At macro scale the directional shadow map aliases on fine facial relief.
        # Use the baked visibility and short-range contact pass here.
        lamp.shadow_enabled = not portrait
        lamp.shadow_bias = .035
        lamp.shadow_normal_bias = .83
        lamp.directional_shadow_max_distance = 20 if travel else (3.4 if portrait else 11)
        lamp.directional_shadow_mode = DirectionalLight3D.SHADOW_ORTHOGONAL
        lamp.light_angular_distance = 0. if travel or portrait else 1.55

func studio() -> void:
    view.size = Vector2i.ONE * (TRAVEL if travel else (768 if portrait else STUDIO)) * 2
    if motion:
        view.size = Vector2i.ONE * 768
    view.own_world_3d = true
    view.msaa_3d = Viewport.MSAA_DISABLED if travel else Viewport.MSAA_4X
    view.mesh_lod_threshold = 0.
    view.render_target_update_mode = SubViewport.UPDATE_DISABLED
    root.add_child(view)
    RenderingServer.directional_soft_shadow_filter_set_quality(RenderingServer.SHADOW_QUALITY_SOFT_HIGH)
    var env := Environment.new()
    env.background_mode = Environment.BG_COLOR
    env.background_color = Color("fbf6ef")
    env.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
    env.ambient_light_color = Color("e2dce0")
    env.ambient_light_energy = .185
    env.ssao_enabled = not travel
    env.ssao_radius = .052 if portrait else .113
    env.ssao_intensity = 1.82
    env.reflected_light_source = Environment.REFLECTION_SOURCE_DISABLED
    view.add_child(camera)
    camera.environment = env
    camera.far = 35
    light_at(Vector3(1.21, 1.51, .64), "fff3ea", 1.18, true)
    light_at(Vector3(-.66, .05, 1.), "c4d2ec", .274)
    light_at(Vector3(-.85, .86, -.94), "ffefdd", 1.26)
    enamel.shader = Shader.new()
    enamel.shader.code = """
shader_type spatial;
render_mode cull_disabled;
varying vec3 local;
uniform bool detail_in_uv;
uniform sampler2D finish_map : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D relief_map : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
float hash(vec3 p) {
    p = fract(p*.1031);
    p += dot(p,p.yzx+33.33);
    return fract((p.x+p.y)*p.z);
}
float noise3(vec3 p) {
    vec3 a=floor(p), t=fract(p);
    t=t*t*(3.-2.*t);
    vec3 i=vec3(1.,0.,0.);
    return mix(mix(mix(hash(a),hash(a+i),t.x),
                   mix(hash(a+i.yxy),hash(a+i+i.yxy),t.x),t.y),
               mix(mix(hash(a+i.yyx),hash(a+i+i.yyx),t.x),
                   mix(hash(a+i.yxy+i.yyx),hash(a+1.),t.x),t.y),t.z)-.5;
}
void vertex() { local = VERTEX; }
void fragment() {
    vec2 detail = detail_in_uv ? UV : UV2;
    float kind = mod(round(abs(detail_in_uv ? UV2.x : UV.x)),32.0);
    vec3 paint = COLOR.rgb;
    bool metal = kind == 1.0 || kind == 5.0 || kind == 13.0;
    NORMAL = FRONT_FACING ? NORMAL : -NORMAL;
    bool skin = kind == 10.;
    bool fur = kind == 4.;
    bool lock = fur && floor(detail.x*32.) == 26.;
    bool badge = kind == 3. || kind == 2.;
    float grain = noise3(local*671.);
    float clouds = noise3(local*46.)+.55*noise3(local*106.);
    float brush = noise3(vec3(local.x,local.y+.35*local.z,local.z)*vec3(97.,560.,145.));
    float fibre = noise3(vec3(local.x-.37*local.y,local.y,local.z)*vec3(510.,54.,380.));
    float age = .19*clouds + .22*grain + (metal ? .155*brush : fur ? .49*fibre : .09*brush);
    paint *= 1.+(skin ? .064*grain+.047*clouds : age);
    // Keep fine streaks aligned with the lock, filtering them before the
    // distance view becomes too small to resolve the individual strands.
    float u = fract(detail.x*32.)*128.;
    float fiber = u+1.24*sin(detail.y*11.+u*.11)+.66*cos(detail.y*16.38-u*.24);
    float comb = sin(fiber*.46)*.18*(1.-smoothstep(1.7,6.,fwidth(u)))
               + sin(fiber*1.12+.7*cos(fiber*.54))*.26*(1.-smoothstep(.6,2.7,fwidth(u)));
    float grain_map = texture(finish_map,detail).r;
    float thread = grain_map*(1.+comb);
    paint *= lock ? thread : grain_map;
    if (!badge && !skin && !lock) {
        paint = mix(paint,vec3(dot(paint,vec3(.25,.65,.1))),.08);
    }
    // Keep fine relief on the same UV set as the projected grain and locks.
    vec3 dp = dFdx(VERTEX), dq = dFdy(VERTEX);
    vec2 bump = texture(relief_map,detail).rg*2.-1.;
    NORMAL = normalize(NORMAL + bump.x*TANGENT - bump.y*BINORMAL);
    ALBEDO = paint;
    METALLIC = metal ? .71 : 0.0;
    ROUGHNESS = metal ? clamp(.44+.11*grain+.07*clouds+.055*brush+.19*(.77-grain_map),.33,.62) : skin ? .56 : fur ? .62 : kind==7. ? .58 : .87;
    SPECULAR = lock ? .076 : metal ? .29 : skin ? .19 : fur ? .16 : .078;
    float grazing = pow(1.0 - clamp(dot(NORMAL,VIEW),0.0,1.0), 3.0);
    EMISSION = (kind == 2.0 ? 1.05 : 0.0) * paint;
    EMISSION += grazing * (metal ? .196 : fur ? .116 : .051) * (.054 + paint);
    if (skin) {
        EMISSION += paint*vec3(.096,.065,.059)*(.28+.72*grazing);
        BACKLIGHT = paint*vec3(.16,.073,.047);
    }
    // The projected UV gradient gives a tangent along each braid, beard and curl.
    vec3 along = dq*dFdx(detail.x)-dp*dFdy(detail.x);
    vec3 tangent = along * inversesqrt(max(1.e-24,dot(along,along)));
    if (lock) {
        vec3 half_vec = normalize(VIEW+vec3(-.54,.72,.56));
        float c = dot(tangent,half_vec);
        float glint = exp(-85.*c*c)+.45*exp(-21.*c*c);
        EMISSION += (.041+.29*paint)*glint*thread*clamp(dot(NORMAL,half_vec),0.,1.);
    }
    if (metal) {
        vec3 r = reflect(-VIEW,NORMAL);
        float horizon = r.y+r.x*.19+.043*brush+.029*clouds;
        float sky = .063+.43*smoothstep(.01,.5,horizon);
        float strip = 1.16*exp(-pow(abs(horizon-.42)*8.4,2.));
        float bounce = .43*exp(-pow(abs(horizon+.54)*4.,2.));
        float box = .39*exp(-pow(abs(r.x-.54)*3.,2.));
        EMISSION += paint*((sky+strip+box)*vec3(.87,.914,1.)+bounce*vec3(1.,.806,.643));
    }
}
"""
    # Keep the ivory sweep quiet. Only the key light contributes a cast shadow.
    var floor_node := MeshInstance3D.new()
    var plane := PlaneMesh.new()
    plane.size = Vector2(70, 70)
    floor_node.mesh = plane
    floor_node.position.y = -.001
    floor_node.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
    floor_node.layers = 1
    stage.shader = Shader.new()
    stage.shader.code = """
shader_type spatial;
render_mode ambient_light_disabled;
varying vec2 ground;
void vertex() {
    ground = VERTEX.xz;
}
void fragment() {
    vec2 delta = ground * vec2(1.05, 2.8);
    float contact = exp(-2.2*dot(delta,delta));
    vec3 paper = vec3(.94,.89,.86) - .09 * min(1., length(SCREEN_UV-.5));
    ALBEDO = paper * (1.-.32*contact);
    EMISSION = ALBEDO * .74;
}
void light() {
    DIFFUSE_LIGHT += ALBEDO * .26 * ATTENUATION;
}
"""
    floor_node.material_override = stage
    view.add_child(floor_node)

func fit(points: PackedVector3Array, angle: int) -> void:
    var centre := Vector3.UP * HEIGHT * .44
    if travel:
        var tilt := deg_to_rad(24.29)
        var direction := Vector3(0, cos(tilt), sin(tilt)).rotated(Vector3.UP, deg_to_rad(angle))
        camera.position = centre + 15.0 * direction
        # A centre crop of the 2560 × 1440 perspective frustum.
        camera.set_perspective(rad_to_deg(2*atan(tan(deg_to_rad(37.5))*TRAVEL/1440.)), .05, 35.)
        camera.look_at(centre)
        return
    camera.position = centre + CAM.normalized() * 9.
    camera.look_at(centre)
    var basis := camera.basis.inverse()
    var offset := basis * (points[0] - centre)
    var box := Rect2(Vector2(offset.x, offset.y), Vector2.ZERO)
    for p in points:
        var q := basis * (p - centre)
        box = box.expand(Vector2(q.x, q.y))
    var c := box.get_center()
    camera.position += camera.basis * Vector3(c.x, c.y, 0)
    camera.set_orthogonal(maxf(box.size.x, box.size.y)*1.055, .05, 35.)

func frame_vertices(source: String) -> PackedVector3Array:
    # Register a studio LOD comparison to the master, even if simplification
    # removed a few outlying hairs that affected the horizontal centre.
    var doc := GLTFDocument.new()
    var data := GLTFState.new()
    var points := PackedVector3Array()
    if doc.append_from_file(source, data) != OK:
        return points
    var actor := doc.generate_scene(data)
    if actor == null:
        return points
    view.add_child(actor)
    for node in actor.find_children("*", "MeshInstance3D", true, false):
        var part := node as MeshInstance3D
        for i in part.mesh.get_surface_count():
            var vertices: PackedVector3Array = part.mesh.surface_get_arrays(i)[Mesh.ARRAY_VERTEX]
            points.append_array(part.global_transform * vertices)
    actor.free()
    return points

func contact_sheet(actor: Node3D, points: PackedVector3Array, target: String) -> bool:
    var player := actor.find_children("*", "AnimationPlayer", true, false)[0] as AnimationPlayer
    var sheet := Image.create_empty(view.size.x * 4, view.size.y * 2, false, Image.FORMAT_RGB8)
    fit(points, 0)
    camera.size *= 1.16
    # Hold the framing fixed across opposite contacts, wind-up, release and recovery.
    for row in 2:
        var clip := "Move" if row == 0 else "Cast"
        var samples := [0., .25, .5, .75] if row == 0 else [0., .265, .45, .70]
        if not player.has_animation(clip):
            printerr("Missing ", clip, " in ", target)
            return false
        player.play(clip, 0., 0.)
        for i in 4:
            player.seek(samples[i], true)
            await process_frame
            view.render_target_update_mode = SubViewport.UPDATE_ONCE
            await RenderingServer.frame_post_draw
            var image := view.get_texture().get_image()
            image.convert(Image.FORMAT_RGB8)
            sheet.blit_rect(image, Rect2i(Vector2i.ZERO, view.size), view.size * Vector2i(i, row))
    sheet.resize(sheet.get_width()/2, sheet.get_height()/2, Image.INTERPOLATE_LANCZOS)
    return sheet.save_png(target) == OK

func shoot(source: String, target: String) -> bool:
    var document := GLTFDocument.new()
    var state := GLTFState.new()
    var status := document.append_from_file(source, state)
    if status != OK:
        printerr("GLTFDocument: ", error_string(status))
        return false
    # Match the game's import settings. Cast needs the neutral leg tracks
    # to plant the feet after the last stride on the motion sheet.
    var actor := document.generate_scene(state, 30, false, false) as Node3D
    if not actor:
        printerr("No model root in ", source)
        return false
    view.add_child(actor)
    var points := PackedVector3Array()
    for node in actor.find_children("*", "MeshInstance3D", true, false):
        var part := node as MeshInstance3D
        part.layers = 2
        var original := part.mesh.surface_get_material(0) as BaseMaterial3D
        # A GLTF importer may promote the sampled UV set. The finish codes
        # are integral, the detail coordinates are strictly inside each strip.
        var first_uv: PackedVector2Array = part.mesh.surface_get_arrays(0)[Mesh.ARRAY_TEX_UV]
        enamel.set_shader_parameter("detail_in_uv", first_uv[0].x != roundf(first_uv[0].x))
        enamel.set_shader_parameter("finish_map",original.albedo_texture)
        enamel.set_shader_parameter("relief_map",original.normal_texture)
        part.material_override = enamel
        for i in part.mesh.get_surface_count():
            var vertices: PackedVector3Array = part.mesh.surface_get_arrays(i)[Mesh.ARRAY_VERTEX]
            points.append_array(part.global_transform * vertices)
    if not travel and not portrait and source.get_base_dir().get_file() == "lod0":
        var master := source.get_base_dir().get_base_dir().path_join("combat").path_join(source.get_file())
        if FileAccess.file_exists(master):
            points = frame_vertices(master)
    if points.is_empty():
        printerr("No geometry in ", source)
        actor.free()
        return false
    var low := INF
    var high := -INF
    for p in points:
        low = minf(low, p.y)
        high = maxf(high, p.y)
    var factor := HEIGHT / (high-low)
    var correction := Transform3D(Basis.IDENTITY.scaled(Vector3.ONE*factor), Vector3.DOWN*low*factor)
    actor.transform = correction * actor.transform
    points = correction * points
    if motion:
        var ok := await contact_sheet(actor, points, target)
        actor.free()
        return ok
    var angles := [-45, 0, 45] if travel else [0]
    var result := Image.create_empty(view.size.x * angles.size(), view.size.y, false, Image.FORMAT_RGB8)
    for i in angles.size():
        if portrait:
            var skel := actor.find_children("*","Skeleton3D",true,false)[0] as Skeleton3D
            var neck := skel.get_bone_global_rest(skel.find_bone("Skull_C_hero")).origin
            var centre := skel.global_transform * neck + Vector3(.016,.006,.01)
            camera.position = centre + Vector3(.83,.059,1.)*2.
            camera.look_at(centre)
            camera.set_orthogonal(.695 if source.get_file().begins_with("swamp-bestiary-magic") else .602,.01,12.)
        else:
            fit(points, angles[i])
        view.render_target_update_mode = SubViewport.UPDATE_ONCE
        await RenderingServer.frame_post_draw
        var image := view.get_texture().get_image()
        image.convert(Image.FORMAT_RGB8)
        result.blit_rect(image, Rect2i(Vector2i.ZERO, view.size), Vector2i(i*view.size.x, 0))
    actor.free()
    result.resize(result.get_width()/2, result.get_height()/2, Image.INTERPOLATE_LANCZOS)
    status = result.save_png(target)
    if status != OK:
        printerr("Saving ", target, " failed: ", error_string(status))
    return status == OK

func run() -> void:
    var args := OS.get_cmdline_user_args()
    travel = args.has("--travel")
    portrait = args.has("--portrait")
    motion = args.has("--motion")
    if args.size() < 2 or not DirAccess.dir_exists_absolute(args[0]) or DirAccess.make_dir_recursive_absolute(args[1]) != OK:
        printerr("Expected input and output directories followed by optional --travel")
        quit(1)
        return
    studio()
    var count := 0
    for file in DirAccess.get_files_at(args[0]):
        if file.get_extension().to_lower() != "glb":
            continue
        if not await shoot(args[0].path_join(file), args[1].path_join(file.get_basename()+".png")):
            printerr("Failed to render ", file)
            quit(1)
            return
        count += 1
        print("Rendered ", file)
    print("Rendered ", count, " mounted hero models")
    quit(0 if count > 0 else 1)
