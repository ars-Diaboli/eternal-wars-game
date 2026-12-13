MEDIEVAL HAMLET II  /  6 static GLBs for Godot 4

Copy medieval_hamlet_ii into your project. After import, drag each GLB
into a scene. Keep extracted textures with their imported models.
Use the default scene import with node type suffixes enabled.

Each GLB contains one visible textured mesh and a simplified convex hull
named Block-convcolonly. Godot 4.7.2 converts that hull to a StaticBody3D
with one ConvexPolygonShape3D. Other viewers may display the helper mesh.
Hide Block-convcolonly in those viewers to see the art.

The blockers cover the solid core, leaving minor overhangs free.
Static exteriors only. The overgrown ruin and open bays also block passage.
Match the player's collision mask to the static body's layer.
Custom grid movement requires marking occupied cells in your game.
For navigation baking, use static colliders and rebake after placement.
One unit is one metre. Y up. The pivot is at ground level, centred in XZ.
The CSV gives full visual bounds before rotation and visual triangle counts.
Each mesh uses embedded colour, normal and roughness maps and vertex colours. No animation
or custom LOD meshes. The previews show Blender renders at 48 and 14 degrees.
collision_footprints.json lists the hull height and ordered local X/Z polygon
vertices in metres for each model. Apply the scene transform before grid use.
Visible gaps are decorative and do not provide passages.

The preview sizes are normalized for comparison. Models have different game scales. See CSV for dimensions.
