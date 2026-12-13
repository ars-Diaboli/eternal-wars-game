WALKABLE CLUTTER 02   /   16 low vegetation meshes for Godot 4

Copy the walkable_clutter_02 folder into your Godot project. Drag GLBs from
the FileSystem dock into a scene after import. Keep extracted textures
with the models. The CSV lists the dimensions and triangle count for
each file at its original scale.

The pivot is at the centre of each footprint on the ground plane.
Y points up. One unit represents one metre. Each item fits inside a
0.30 by 0.30 unit square in its default orientation. Rotate around Y
for variation. Align the local Y axis with the surface normal on slopes.

The GLBs contain only visible meshes. No collision, navigation obstacles,
ground planes, lights, animation or custom LOD meshes are included.
Place these as decorative instances and leave their terrain walkable in
your map logic. Exclude decorative geometry from navigation mesh baking.

Each file contains one opaque, double-sided rough material with vertex
colours and an embedded detail texture. Leaves, petals, fruit and blades
are geometry. For repeated instances use MultiMesh by kind and region.

Tested by importing and instantiating the 16 GLBs in Godot 4.7.2.
The two previews show Blender renders of those files at 7 and 48 degrees
above horizontal at the same scale. The backdrop is for preview only.

Suggested placement

Wet meadow and shore     Soft rush, sweet flag, cottongrass, horsetail
Meadows and field edges  Quaking grass, yarrow, field poppy, cornflower
Shaded forest floor      Trailing ivy, wood sorrel, primrose, sweet violet
Exposed rocky sites      Stonecrop, creeping juniper
Cool heath and moor      Crowberry
Damp grassland           Wild mint

These are compact game-scale patches. Some species are intentionally
shortened to keep them below the height limit for walkable ground.
