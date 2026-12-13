BROADLEAF 01   /   Summer trees for Godot 4

Copy the broadleaf_01 folder into your Godot project. After import, drag
a GLB from the FileSystem dock into a 3D scene. Each file includes its own
textures. Keep any PNG files that Godot extracts while importing.

Y is up. Each trunk begins at the origin and one unit represents one metre.
Scale uniformly for your tiles and rotate around Y to vary the canopy.

Model                Species                 Height   Base triangles
pedunculate_oak      Quercus robur             15 m       5,980
silver_birch         Betula pendula            16 m       5,596
eurasian_aspen       Populus tremula           18 m       5,212
norway_maple         Acer platanoides          14 m       5,980
white_willow         Salix alba                12 m       5,980
rowan                Sorbus aucuparia          10 m       5,212

One mesh per tree with two materials. The trunk and main branches use
opaque bark. The leaf sprays use fixed double-sided alpha-tested cards.
There are no collision shapes, custom LOD meshes or wind animations.
For repeated trees, group instances by region and species with MultiMesh.

All six GLBs were imported and instantiated in Godot 4.7.2. The preview
shows Blender renders of those files at 4 and 43 degrees above horizontal.
Ground, cameras and lighting are for the preview only.
