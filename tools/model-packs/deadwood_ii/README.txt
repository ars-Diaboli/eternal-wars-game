DEADWOOD   /   Nine leafless trees for Godot 4

Copy the deadwood_ii folder into your project. Drag any GLB from the
FileSystem dock into a 3D scene after import. Keep extracted textures
beside their models. Each file has an independent set of textures.

Filename                     Height   Triangles
dead2_burnt_cedar.glb            13 m    3,586
dead2_crooked_juniper.glb         8 m    3,624
dead2_dry_thorn.glb               9 m   11,884
dead2_hanging_crown.glb           9 m    2,739
dead2_shattered_chestnut.glb      6 m    1,663
dead2_silver_poplar.glb          14 m    5,176
dead2_split_ash.glb              12 m    2,810
dead2_storm_pine.glb             15 m    8,800
dead2_windthrow.glb               4 m    3,971

Standing trunks sit at the origin with Y up. One unit represents one metre.
Scale uniformly to suit your tiles. Windthrow is centred under the fallen log.
Windthrow spans 19.06 by 8.87 metres along local X and Z, including twigs.
One opaque material per tree with 512 x 1024 base colour, tangent-space
normal and packed roughness textures. The roots, branches and twigs
are mesh geometry. No foliage cards, collision, wind or custom LODs.

The previews are Blender renders at 4 and 43 degrees above horizontal.
Ground and lighting are preview only. All GLBs were imported and
instantiated in Godot 4.7.2.
