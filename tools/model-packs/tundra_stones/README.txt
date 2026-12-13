TUNDRA STONES  /  Eight static clutter meshes for Godot 4

Copy tundra_stones into your project. After import, drag each GLB
into a scene. Keep extracted textures with their imported models.
Each GLB contains only one visible mesh. No physics bodies or collision shapes.
No ground plane or baked ground shadows. Intended for walkable terrain.
One unit is one metre. Y up. The pivot is at ground level, centred in XZ.
Embedded colour, normal and roughness textures with vertex colours. No custom LODs.
The previews show Blender renders at 48 and 14 degrees, individually framed.

The CSV gives full visual bounds before rotation and triangle counts.
grid_footprints.json supplies optional rectangular visual bounds in local X/Z
metres, including scrub and small outlying pebbles. Apply the scene transform and
your tile size when mapping bounds to cells. The game controls occupancy.
