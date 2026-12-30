extends SceneTree
## Run headless against an imported app. Check the actual animation tracks and
## bone bindings Godot will use when replacing just the mounted mesh on zoom.

const ROOT = "res://shared/scenes/mounted-heroes/"
const TIERS = ["travel", "lod1", "lod0", "combat"]

func _initialize() -> void:
	_run.call_deferred()

func _pose(skeleton: Skeleton3D) -> Array[Transform3D]:
	var result: Array[Transform3D] = []
	for i in skeleton.get_bone_count():
		result.append(skeleton.get_bone_pose(i))
	return result

func _different(a: Array[Transform3D], b: Array[Transform3D]) -> int:
	var count := 0
	for i in a.size():
		if not a[i].is_equal_approx(b[i]):
			count += 1
	return count

func _check(actor: Node3D, bindings: Array) -> String:
	var rig := actor.find_children("*", "Skeleton3D", true, false)[0] as Skeleton3D
	var mesh := actor.find_children("*", "MeshInstance3D", true, false)[0] as MeshInstance3D
	var player := actor.find_children("*", "AnimationPlayer", true, false)[0] as AnimationPlayer
	var layout := []
	for i in rig.get_bone_count():
		layout.append([rig.get_bone_name(i), rig.get_bone_parent(i), rig.get_bone_rest(i)])
	for i in mesh.skin.get_bind_count():
		layout.append([mesh.skin.get_bind_name(i), mesh.skin.get_bind_bone(i), mesh.skin.get_bind_pose(i)])
	if bindings.is_empty():
		bindings.assign(layout)
	elif layout != bindings:
		return "different rig or skin binding"
	for clip in ["Idle", "Move", "Cast"]:
		if not player.has_animation(clip):
			return "missing " + clip
	player.play("Idle", 0.0)
	player.seek(0.0, true)
	var rest := _pose(rig)
	for clip in ["Move", "Cast"]:
		player.play(clip, 0.0, 0.0)
		player.seek(0.0, true)
		var start := _pose(rig)
		player.seek(0.45, true)
		if _different(start, _pose(rig)) < 3:
			return "no substantial pose change in " + clip
		player.play("Idle", 0.0)
		player.seek(0.0, true)
		if _different(rest, _pose(rig)) > 0:
			return "residual pose after " + clip
	return ""

func _run() -> void:
	var checked := 0
	for file in DirAccess.get_files_at(ROOT + "travel"):
		if not file.ends_with(".glb"):
			continue
		var bindings := []
		for tier in TIERS:
			var path: String = ROOT + tier + "/" + file
			var actor := (load(path) as PackedScene).instantiate()
			root.add_child(actor)
			var issue := _check(actor, bindings)
			actor.free()
			if issue != "":
				printerr(path, " ", issue)
				quit(1)
				return
			checked += 1
	print("Checked ", checked, " imported mounted hero scenes")
	quit(0 if checked == 144 else 1)
