SILK HOLLOW  /  Nine static obstacle meshes for Godot 4

Copy silk_hollow into your project. After import, drag each GLB
into a scene. Keep extracted textures with their imported models.
Each GLB contains only one visible mesh with embedded materials. No physics bodies or collision shapes.
No ground plane or baked ground shadows. Set blocked cells in the game grid.
One unit is one metre. Y up. The pivot is at ground level, centred in XZ.
Embedded colour, normal and roughness textures with vertex colours. No custom LODs.
The previews show Blender renders at 48 and 14 degrees, individually framed.

The CSV gives full visual bounds before rotation and triangle counts.
grid_footprints.json supplies optional visual bounds and suggested blocked polygons in local X/Z
metres. Apply the scene transform and
your tile size when mapping bounds to cells. The game controls occupancy.
Use blocked_xz_m to mark non-walkable space. This polygon samples the lower part of each obstacle,
bridging narrow gaps. The larger bounds_xz_m rectangle also includes loose
pebbles and vegetation. Neither field creates physics or edits navigation.

The optional full_xz_m outline includes overhangs for map spacing.
Silk_Hollow_scale.jpg shows all nine obstacles at the same scale.

Each model has two surfaces. The second uses alpha-cutout silk. Keep the transparency mode when overriding materials. Very fine strands can fade with distance and mipmapping.
