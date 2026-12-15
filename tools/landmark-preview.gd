# Godot --script with the absolute staging folder after --.
extends SceneTree

func _initialize():
    call_deferred("render")

func render():
    var out = OS.get_cmdline_user_args()[0]
    var table = FileAccess.open(out+"/landmarks.csv",FileAccess.READ)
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
        var model=load("res://shared/models/scenery/"+row[0]+".glb").instantiate()
        var triangles=0
        var parts=model.find_children("*","MeshInstance3D")
        if model is MeshInstance3D:
            parts.append(model)
        for part in parts:
            triangles+=part.mesh.get_faces().size()/3
            var box=part.mesh.get_aabb()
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
                obj.queue_free()
            models.clear()
    print("Validated ",count," models, ",low," to ",high," triangles")
    quit(0 if count==230 else 1)
