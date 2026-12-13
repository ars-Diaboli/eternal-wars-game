extends SceneTree
## Renders each listed model beside its original (ADR-563, ADR-565), driven by tools/compare-models.py:
##   godot --path <work copy of this folder> -s compare.gd -- <shots folder> <list file>
## The list holds one `<folder>/<name>.glb` a line under res://models/; the original is `<name>__orig.glb` beside it. Each shot is
## `<shots folder>/<name>.jpg`: the original on the left, the model on the right, framed on the original's bounds, lit by one sun.


func bounds(n: Node) -> AABB:
	var box := AABB()
	var first := true
	for m in n.find_children("*", "MeshInstance3D", true, false):
		var b: AABB = m.global_transform * m.get_aabb()
		box = b if first else box.merge(b)
		first = false
	return box


## The nature models' colours come from their vertex colours, which Godot's glTF import leaves off (as SceneryModels.TintByVertices).
func tint_by_vertices(n: Node) -> void:
	for m in n.find_children("*", "MeshInstance3D", true, false):
		var mesh := (m as MeshInstance3D).mesh as ArrayMesh
		if mesh == null:
			continue
		for s in mesh.get_surface_count():
			var material := mesh.surface_get_material(s) as BaseMaterial3D
			if material != null and (mesh.surface_get_format(s) & Mesh.ARRAY_FORMAT_COLOR) != 0:
				material.vertex_color_use_as_albedo = true


func _initialize() -> void:
	_run.call_deferred()


func _run() -> void:
	var a := OS.get_cmdline_user_args()
	var out_dir: String = a[0]
	var names := FileAccess.get_file_as_string(a[1]).split("\n", false)
	var world := Node3D.new()
	root.add_child(world)
	var env := WorldEnvironment.new()
	env.environment = Environment.new()
	env.environment.background_mode = Environment.BG_COLOR
	env.environment.background_color = Color(0.32, 0.34, 0.38)
	env.environment.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
	env.environment.ambient_light_color = Color(0.55, 0.55, 0.6)
	world.add_child(env)
	var sun := DirectionalLight3D.new()
	sun.rotation_degrees = Vector3(-50, -35, 0)
	sun.shadow_enabled = true
	world.add_child(sun)
	var cam := Camera3D.new()
	cam.projection = Camera3D.PROJECTION_ORTHOGONAL
	world.add_child(cam)
	for f in names:
		f = f.strip_edges()
		var left: Node3D = (load("res://models/" + f.replace(".glb", "__orig.glb")) as PackedScene).instantiate()
		var right: Node3D = (load("res://models/" + f) as PackedScene).instantiate()
		tint_by_vertices(left)
		tint_by_vertices(right)
		world.add_child(left)
		world.add_child(right)
		await process_frame
		var box := bounds(left)
		var w: float = max(box.size.x, box.size.z)
		var c := box.get_center()
		left.position = Vector3(-c.x - w * 0.55, -box.position.y, -c.z)
		right.position = Vector3(-c.x + w * 0.55, -box.position.y, -c.z)
		cam.size = max(w * 1.15, box.size.y * 1.25)
		var target := Vector3(0, box.size.y * 0.5, 0)
		cam.position = target + Vector3(0, w * 1.0, w * 2.0)
		cam.look_at(target)
		for i in 4:
			await process_frame
		root.get_texture().get_image().save_jpg(out_dir + "/" + f.get_file().get_basename() + ".jpg", 0.92)
		left.queue_free()
		right.queue_free()
		await process_frame
	quit()
