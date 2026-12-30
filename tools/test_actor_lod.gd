# Run against the imported game project as described in geometry.md.
extends "actor-lod.gd"

var failures := 0

func check(ok: bool, message: String):
    if not ok:
        push_error(message)
        failures += 1

func _initialize():
    var raw := {
        "vertex_data": PackedByteArray([10, 11]),
        "attribute_data": PackedByteArray([20]),
        "index_data": PackedByteArray([30]),
        "skin_data": PackedByteArray([40]),
    }
    var guard := signature(raw, false)
    var rider := signature(raw, true)
    raw.skin_data = PackedByteArray([41])
    check(signature(raw, false) != guard, "Changed skin must invalidate guard cuts")
    raw.skin_data = PackedByteArray([40])
    raw.attribute_data = PackedByteArray([21])
    check(signature(raw, true) == rider, "Player colours must share rider cuts")
    check(signature(raw, false) != guard, "Changed guard attributes must invalidate cuts")
    raw.index_data = PackedByteArray([31])
    check(signature(raw, true) != rider, "Changed rider indices must invalidate cuts")

    var shape := [4, 4, guard]
    var source := {"side": 1.25, "signature": guard, "surfaces": [[[0,1,2, 1,3,2], [0,1,2]]]}
    var pack := from_json(JSON.stringify(source), shape)
    check(valid(pack, shape), "Expected valid two-step pack")
    if pack:
        var copy := from_json(to_json(pack), shape)
        check(valid(copy, shape) and pack.get_meta("main_levels") == copy.get_meta("main_levels")
                and copy.get_meta("side") == source.side, "Round trip changed a level or fitted size")
        check(not valid(pack, [4, 4, rider]), "Stale signature accepted")
        check(not valid(pack, [3, 4, guard]), "Out-of-bounds binary index accepted")
        pack.get_meta("main_levels")[0][2] = 2.0
        check(not valid(pack, shape), "Wrong native distance accepted")

    for bad in [[], [0,1], [1,1,2], [0,1,4], [-1,1,2], [0.5,1,2], [0,1,2, 1,3,2]]:
        source.surfaces[0][1] = bad
        check(not valid(from_json(JSON.stringify(source), shape), shape), "Bad cut accepted " + str(bad))
    print("Actor LOD checks finished with ", failures, " failures")
    quit(1 if failures else 0)
