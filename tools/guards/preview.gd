# Run with --script after importing shared assets in Game.
extends SceneTree

func _initialize():
    call_deferred("render")

func render():
    var material := ShaderMaterial.new()
    material.shader = load("res://shared/shaders/guard_idle.gdshader")
    var world := WorldEnvironment.new()
    world.environment = Environment.new()
    world.environment.background_mode = Environment.BG_COLOR
    world.environment.background_color = Color("292b30")
    world.environment.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
    world.environment.ambient_light_color = Color("dde5ff")
    world.environment.ambient_light_energy = 0.66
    root.add_child(world)
    var light := DirectionalLight3D.new()
    light.rotation_degrees = Vector3(-42, -36, 0)
    light.light_energy = 1.65
    root.add_child(light)
    var camera := Camera3D.new()
    camera.projection = Camera3D.PROJECTION_ORTHOGONAL
    camera.size = 4.35
    root.add_child(camera)
    camera.position = Vector3(0, 4, 10)
    camera.look_at(Vector3.ZERO)
    var args = OS.get_cmdline_user_args()
    var out = args[0]
    var animate = args.has("idle")
    var light_set = args.has("light")
    if animate:
        camera.position = Vector3(3.2, 10, 3.2)
        camera.look_at(Vector3.ZERO)
    var looks := FileAccess.open(get_script().resource_path.get_base_dir().path_join("motion.txt"), FileAccess.READ)
    if looks == null:
        push_error("Missing tools/guards/motion.txt")
        quit(1)
        return
    var models := []
    var total := 0
    var page := 0
    var biggest := 0
    for line in looks.get_as_text().strip_edges().split("\n"):
        var id = line.get_slice(" ",0)
        var folder = "res://shared/models/creatures/256/" if light_set else "res://shared/models/creatures/"
        var scene = load("res://shared/models/creatures/guard_" + id.replace(".", "_") + ".glb")
        if scene == null:
            quit(1)
            return
        var model = scene.instantiate()
        var parts = model.find_children("*","MeshInstance3D")
        if model is MeshInstance3D:
            parts.append(model)
        var triangles := 0
        for part in parts:
            triangles += part.mesh.get_faces().size() / 3
            var instance = material.duplicate()
            var paint = load(folder + "textures/icon_creature_" + id + ".png")
            if paint == null:
                push_error(id+" missing texture")
                quit(1)
                return
            instance.set_shader_parameter("paint",paint)
            part.material_override = instance
        if triangles <= 0 or triangles >= 25000 or parts.size() != 1:
            push_error(id)
            quit(1)
            return
        biggest = max(biggest, triangles)
        root.add_child(model)
        var i := models.size()
        model.position = Vector3((i%6-2.5)*1.45,-.49, (i/6-1)*1.35)
        model.position += camera.global_basis.y * (1-i/6)*.92
        if animate:
            model.position = camera.global_basis.x * (i%6-2.5)*1.45 + camera.global_basis.y * ((1-i/6)*1.39-.47)
        models.append(model)
        total += 1
        if models.size() == 18 or total == 189:
            var moving = animate and page==1
            for frame in range(96 if moving else 2):
                for tick in range(1 if moving else 10):
                    await process_frame
                await RenderingServer.frame_post_draw
                var image = root.get_texture().get_image()
                var filename = "/guards-%02d-%d.png" % [page, frame]
                if moving:
                    filename = "/idle-%03d.png" % frame
                elif light_set:
                    filename = "/light-%02d-%d.png" % [page, frame]
                elif animate:
                    filename = "/orbit-%02d-%d.png" % [page, frame]
                if image.save_png(out + filename) != OK:
                    quit(1)
                    return
            for m in models:
                m.queue_free()
            models.clear()
            page += 1
    print("Validated ",total," guards. Maximum triangle count ",biggest)
    quit(0 if total == 189 else 1)
