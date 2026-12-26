# Godot --script with the absolute staging folder after --.
extends SceneTree

func _initialize():
    call_deferred("render")

func render():
    var out = OS.get_cmdline_user_args()[0]
    var table = FileAccess.open(out+"/landmarks.csv",FileAccess.READ)
    var finishes = {}
    var materials = FileAccess.open(out+"/landmark-materials.csv",FileAccess.READ)
    while not materials.eof_reached():
        var binding = materials.get_csv_line()
        if binding.size() in [5,8]:
            finishes[binding[0]] = binding
    var world = WorldEnvironment.new()
    var env = Environment.new()
    env.background_mode = Environment.BG_COLOR
    env.background_color = Color("21252d")
    env.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
    env.ambient_light_color = Color("cddcff")
    env.ambient_light_energy = .66
    world.environment = env
    root.add_child(world)
    var sun = DirectionalLight3D.new()
    sun.rotation_degrees = Vector3(-47,-38,0)
    sun.light_energy = 1.53
    sun.shadow_enabled = true
    root.add_child(sun)
    var cam = Camera3D.new()
    cam.projection = Camera3D.PROJECTION_ORTHOGONAL
    cam.size = 17.4
    root.add_child(cam)
    cam.position = Vector3(3,25,18)
    cam.look_at(Vector3.ZERO)
    var models=[]
    var count=0
    var low=99999
    var high=0
    while not table.eof_reached():
        var row=table.get_csv_line()
        if not row[0].begins_with("scenery_landmark_"):
            continue
        var art = finishes.get(row[0])
        var folder = "res://shared/models/scenery/"
        var source=(folder+(art[1] if art else row[0])+".glb").simplify_path()
        var model=load(source).instantiate()
        var scree = art != null and art.size()==8
        if art:
            model.rotation_degrees.y = float(art[3])
            if art[4]=="1":
                model.scale.x = -1
        var triangles=0
        var parts=model.find_children("*","MeshInstance3D")
        if model is MeshInstance3D:
            parts.append(model)
        for part in parts:
            var maps = model.get_meta("nature_maps", [])
            for surface in maps.size():
                var painted = part.mesh.surface_get_material(surface).duplicate()
                for channel in maps[surface]:
                    var names = maps[surface][channel]
                    var file = names if names is String else names[0]
                    var texture = load(source.get_base_dir() + "/textures/" + file)
                    if not texture:
                        push_error(row[0]+" missing "+file)
                        quit(1)
                        return
                    painted.set_texture(channel, texture)
                part.set_surface_override_material(surface, painted)
            if art:
                var finish = part.get_active_material(0).duplicate()
                finish.albedo_texture = load(folder+art[2])
                finish.vertex_color_use_as_albedo = not scree or art[1].begins_with("scenery_")
                part.material_override = finish
            triangles+=part.mesh.get_faces().size()/3
            var box=part.mesh.get_aabb()
            if scree:
                # Fit the shared mesh to the original bounds after rotation.
                var placed = model.transform if part==model else model.transform*part.transform
                var bounds = placed*box
                var size = Vector3(float(art[5]),float(art[6]),float(art[7]))
                var ratio = size/bounds.size
                var offset = Vector3.ZERO if art[1].begins_with("scenery_") else Vector3.UP*size.y*.5-bounds.get_center()*ratio
                var fit = Transform3D(Basis.from_scale(ratio), offset)
                var pivot = Node3D.new()
                pivot.add_child(model)
                model.transform = fit*model.transform
                model = pivot
                box = fit*bounds
            var cells=row[3].split("/")
            if box.size.x>cells[0].length()+.005 or box.size.z>cells.size()+.005:
                push_error(row[0]+" outside footprint")
                quit(1)
                return
        if triangles<100 or triangles>20000:
            push_error(row[0]+" triangle count")
            quit(1)
            return
        low=min(low,triangles)
        high=max(high,triangles)
        var i=models.size()
        root.add_child(model)
        model.position=cam.global_basis.x*(i%5-2)*3.49+cam.global_basis.y*((2-i/5)*3.47-.43)
        models.append(model)
        count+=1
        if i==24 or count==230:
            for j in range(5):
                await process_frame
            await RenderingServer.frame_post_draw
            root.get_texture().get_image().save_png(out+"/sheet-%d.png"%((count-1)/25))
            for obj in models:
                # Detach the meshes before releasing the per-surface finishes used by the shadow pass.
                for part in obj.find_children("*", "MeshInstance3D", true, false):
                    part.mesh = null
                root.remove_child(obj)
                obj.queue_free()
            models.clear()
            await RenderingServer.frame_post_draw
    print("Validated ",count," models, ",low," to ",high," triangles")
    quit(0 if count==230 else 1)
