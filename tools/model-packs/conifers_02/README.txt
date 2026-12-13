CONIFERS 02   /   Static models for Godot 4

Copy the conifers_02 folder into your Godot project. After import, drag
a GLB from the FileSystem dock into your 3D scene. Each GLB contains
its own textures. Keep any PNG files Godot extracts while importing.

The trunk base is at the origin. Y is up and one unit represents one
metre. Scale uniformly for your map and rotate about Y for variation.

Model                    Height    Base mesh triangles
black_spruce              15 m          5,696
engelmann_spruce          16 m          6,848
red_pine                  17 m          4,524
eastern_white_pine        14 m          4,460
italian_stone_pine        13 m          6,536

Each model has one mesh with two surfaces. The trunk and main branches
use opaque bark. The needle sprays use double-sided alpha-tested cards
arranged in 3D. They stay fixed as the camera moves. Wind, collisions
and custom LOD meshes are not included.

For repeated trees, group instances by species and region with MultiMesh.
Check canopy coverage at your smallest zoom if using generated LODs.

The preview shows Blender renders of the actual GLBs from near ground
level and 43 degrees above horizontal. The lights, ground and camera
appear only in the preview. All five models were imported and instantiated
in Godot 4.7.2.
