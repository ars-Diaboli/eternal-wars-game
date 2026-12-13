DEADWOOD   /   Eight leafless trees for Godot 4

Copy the deadwood folder into your project. Drag any GLB from the
FileSystem dock into a 3D scene after import. Keep extracted textures
beside their models. Each file has an independent set of textures.

Filename                     Height   Triangles
dead_bleached_snag.glb          14 m    1,849
dead_charred_oak.glb             9 m    2,272
dead_dry_spruce.glb             16 m    6,354
dead_gnarled_oak.glb            11 m    7,332
dead_marsh_willow.glb            9 m    6,172
dead_twin_birch.glb             13 m    4,982
dead_windswept_pine.glb         10 m    8,000
dead_winter_elm.glb             14 m    7,484

Trunk bases sit at the origin with Y up. One unit represents one metre.
Scale uniformly to suit your tiles. The pine leans towards local +X.
One opaque material per tree with 512 x 1024 base colour, tangent-space
normal and packed roughness textures. The roots, branches and twigs
are mesh geometry. No foliage cards, collision, wind or custom LODs.

The previews are Blender renders at 4 and 43 degrees above horizontal.
Ground and lighting are preview only. All GLBs were imported and
instantiated in Godot 4.7.2.
