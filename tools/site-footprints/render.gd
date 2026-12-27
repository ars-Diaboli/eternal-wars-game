# Offline previews of the imported site meshes. The browser uses the same orthographic
# camera basis and cell scale to register the editable grid with each view.
extends SceneTree

var stage := SubViewport.new()
var camera := Camera3D.new()

func _initialize():
    call_deferred("run")

func run():
    var folder := OS.get_cmdline_user_args()[0]
    var catalog = JSON.parse_string(FileAccess.get_file_as_string(folder.path_join("catalog.json")))
    stage.size = Vector2i(640, 640)
    stage.transparent_bg = true
    stage.msaa_3d = Viewport.MSAA_4X
    stage.render_target_update_mode = SubViewport.UPDATE_ALWAYS
    root.add_child(stage)
    var world := WorldEnvironment.new()
    var env := Environment.new()
    env.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
    env.ambient_light_color = Color("dbe5ff")
    env.ambient_light_energy = .68
    env.tonemap_mode = Environment.TONE_MAPPER_ACES
    env.tonemap_white = 4.0
    world.environment = env
    stage.add_child(world)
    var sun := DirectionalLight3D.new()
    sun.rotation_degrees = Vector3(-54, -32, 0)
    sun.light_energy = 1.31
    sun.shadow_enabled = true
    stage.add_child(sun)
    camera.projection = Camera3D.PROJECTION_ORTHOGONAL
    stage.add_child(camera)
    var result := {}
    for site in catalog.sites:
        for model in site.models:
            if result.has(model.file):
                continue
            var view = await capture(site, model, catalog)
            if not view:
                push_error("Could not render " + model.file)
                quit(1)
                return
            result[model.file] = view
        if result.size() % 10 == 0:
            print("Rendered ", result.size(), " models")
    var output := FileAccess.open(folder.path_join("views.json"), FileAccess.WRITE)
    output.store_string(JSON.stringify(result))
    output.close()
    print("Rendered all ", result.size(), " models")
    quit()

func capture(site, model, catalog):
    var asset = load("res://shared/models/objects/" + model.file + ".glb") as PackedScene
    if not asset:
        return null
    var scene = asset.instantiate()
    var meshes = scene.find_children("*", "MeshInstance3D", true, false)
    if meshes.size() != 1:
        scene.free()
        return null
    var piece := meshes[0] as MeshInstance3D
    if (site.yard or site.kind == "Town") and piece.get_aabb().position.y < 0:
        # On level terrain the part below the work floor is buried. Flatten it on
        # a private preview mesh so the grid meets the same ground line.
        var above := ArrayMesh.new()
        for i in piece.mesh.get_surface_count():
            var arrays := piece.mesh.surface_get_arrays(i)
            var points: PackedVector3Array = arrays[Mesh.ARRAY_VERTEX]
            for j in points.size():
                points[j].y = maxf(points[j].y, 0)
            arrays[Mesh.ARRAY_VERTEX] = points
            above.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, arrays)
            above.surface_set_material(i, piece.get_active_material(i))
        piece.mesh = above
    for i in piece.mesh.get_surface_count():
        var base = piece.get_active_material(i) as BaseMaterial3D
        if base:
            var paint = base.duplicate()
            paint.vertex_color_use_as_albedo = true
            if base.resource_name.begins_with("Artifact_"):
                var id: String = base.resource_name.trim_prefix("Artifact_")
                var icon = load("res://shared/textures/ui/icons/game/colour/artifacts/icon_artifact_%s.png" % id)
                if not icon:
                    scene.free()
                    return null
                paint.albedo_texture = icon
                paint.albedo_color = Color.WHITE
                paint.vertex_color_use_as_albedo = false
                paint.metallic = .33
                paint.roughness = .52
            piece.set_surface_override_material(i, paint)
    var bounds := piece.get_aabb()
    var size := bounds.size
    var width: int = site.rows[0].length()
    var depth: int = site.rows.size()
    var plan := Vector3.ONE
    var rotation := 0.0
    if site.yard:
        plan.x = minf(1, catalog.yardWidth / size.x)
        plan.z = minf(1, catalog.yardDepth / size.z)
        rotation = deg_to_rad(15)
    elif site.kind == "ResourcePile":
        rotation = deg_to_rad(-37.5 if site.id == "pile.lumber" else 37.5)
    var turned := Basis(Vector3.UP, -rotation) * Basis.from_scale(plan)
    var span := (Transform3D(turned, Vector3.ZERO) * bounds).size
    var fit := minf(.96 if site.kind == "Town" else 1.0, minf(width / span.x, depth / span.z))
    if model.layout:
        var layout = model.layout
        turned = Basis.from_scale(Vector3(-layout.stretchX if layout.mirrorArt else layout.stretchX, 1, layout.stretchZ))
        fit = layout.scale
    # Same visual overhang as the pickups in SceneryModels.
    if site.kind == "Artifact":
        fit *= .7
    match site.id:
        "pile.gold": fit *= 1.3
        "pile.lumber": fit *= .8
        "loot.travelers-wagon": fit *= 1.5
        "loot.supply-crates", "pandoras-box": fit *= 1.2
    var basis := turned.scaled(Vector3.ONE * fit)
    piece.transform = Transform3D(basis, -(basis * bounds.get_center()))
    stage.add_child(scene)
    var height := span.y * fit
    var images := []
    await views(bounds, basis, images)
    if site.canRotate or site.canMirror:
        var facing := Basis(Vector3.UP, -PI / 2) if site.canRotate else Basis.from_scale(Vector3(-1, 1, 1))
        basis = facing * basis
        piece.transform = Transform3D(basis, -(basis * bounds.get_center()))
        await views(bounds, basis, images)
    scene.free()
    return {"height": height, "images": images}

func views(bounds: AABB, basis: Basis, images: Array):
    for pose in [[0, 49], [38, 38], [180, 46], [0, 90]]:
        var yaw := deg_to_rad(pose[0])
        var pitch := deg_to_rad(pose[1])
        var right := Vector3(cos(yaw), 0, -sin(yaw))
        var back := Vector3(sin(yaw) * cos(pitch), sin(pitch), cos(yaw) * cos(pitch))
        var view := Basis(right, back.cross(right), back)
        camera.transform = Transform3D(view, back * 20)
        var projected := (Transform3D(view.transposed() * basis, Vector3.ZERO) * bounds).size
        camera.size = maxf(projected.x, projected.y) * 1.055
        await RenderingServer.frame_post_draw
        var image := stage.get_texture().get_image()
        if image.is_invisible():
            return
        var packed := image.save_webp_to_buffer(true, .91)
        images.append({"yaw": pose[0], "pitch": pose[1], "size": camera.size, "data": Marshalls.raw_to_base64(packed)})
