# Render the same frozen editor pose with and without the depth mesh (ADR-682).
# A fragment in front of the visible map must fail the comparison.
extends SceneTree

var folder := ""

func _initialize():
    for arg in OS.get_cmdline_user_args():
        if arg.begins_with("--geometry-dir="):
            folder = arg.get_slice("=", 1)
    if not DirAccess.dir_exists_absolute(folder) or DisplayServer.get_name() == "headless":
        push_error("Provide a capture directory and a renderer")
        quit(1)
        return
    root.gui_disable_input = true
    root.unfocusable = true
    change_scene_to_file.call_deferred("res://Main.tscn")
    compare()

func compare():
    for frame in 32:
        await RenderingServer.frame_post_draw
    var mask := root.find_child("DockDepth", true, false) as MeshInstance3D
    var preview := "--geometry-preview" in OS.get_cmdline_user_args()
    if not mask or not mask.mesh or mask.is_visible_in_tree() == preview:
        push_error("Unexpected editor dock visibility")
        quit(1)
        return
    paused = true
    Engine.time_scale = 0.0
    var saved := mask.mesh
    var images: Array[Image] = []
    var submitted: Array[int] = []
    var failed := false
    for label in ["enabled", "disabled", "restored"]:
        mask.mesh = null if label == "disabled" else saved
        for frame in 4:
            await RenderingServer.frame_post_draw
        submitted.append(root.get_render_info(Viewport.RENDER_INFO_TYPE_VISIBLE, Viewport.RENDER_INFO_PRIMITIVES_IN_FRAME))
        var image := root.get_texture().get_image()
        if image.save_png(folder.path_join(label + ".png")) != OK:
            failed = true
        images.append(image)
    if submitted[0] != submitted[2] or (submitted[0] > submitted[1]) == preview:
        push_error("Unexpected dock geometry submission: " + str(submitted))
        failed = true
    for index in [0, 2]:
        if images[index].get_data() != images[1].get_data():
            push_error("Dock depth changed the editor image in " + folder)
            failed = true
    print("Editor dock primitives ", submitted)
    Engine.time_scale = 1.0
    paused = false
    await process_frame
    quit(1 if failed else 0)
