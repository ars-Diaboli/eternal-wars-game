# Run by check-landscapes.ps1 against the actual game camera.
extends SceneTree

var folder := OS.get_environment("LANDSCAPE_OUTPUT")
var scene := OS.get_environment("LANDSCAPE_SCENE")
var camera: Camera3D

func _initialize():
    change_scene_to_file.call_deferred("res://Main.tscn")
    capture()

func frames(count: int):
    for i in count:
        await RenderingServer.frame_post_draw

func save_frame(label: String):
    var image := root.get_texture().get_image()
    image.convert(Image.FORMAT_RGB8)
    image.resize(800, 450, Image.INTERPOLATE_LANCZOS)
    if image.save_png(folder.path_join(label + ".png")) != OK:
        push_error("Could not save " + label)
        quit(1)
    print("Landscape ", label, " camera ", camera.global_position)

func capture():
    await frames(46)
    camera = root.get_camera_3d()
    if not camera or not camera.has_method("FocusOn"):
        push_error("Missing adventure camera")
        quit(1)
        return
    if scene in ["forest", "settlement"]:
        # Wall clock, excluding startup and PNG readback. The engine's CPU
        # sample can still include the first scene load at fixed simulation FPS.
        await frames(30)
        var start := Time.get_ticks_usec()
        await frames(60)
        print("Landscape mean frame ms ", (Time.get_ticks_usec() - start) / 60000.0)
        save_frame(scene)
        quit()
        return
    for down in [true, false]:
        var key := InputEventKey.new()
        key.keycode = KEY_F11
        key.pressed = down
        root.push_input(key)
    for i in (6 if scene == "atlas" else 4):
        var wheel := InputEventMouseButton.new()
        wheel.position = Vector2(root.size) / 2
        wheel.button_index = MOUSE_BUTTON_WHEEL_UP
        wheel.pressed = true
        root.push_input(wheel)
        wheel.pressed = false
        root.push_input(wheel)
    await frames(32)
    if scene == "atlas":
        var names := OS.get_environment("LANDSCAPE_BIOMES").split(",")
        for i in names.size():
            camera.call("FocusOn", Vector3(8 + 16 * (i % 7), 1, 8 + 16 * floori(i / 7.0)))
            await frames(12)
            save_frame(names[i])
    else:
        save_frame(scene)
    quit()
