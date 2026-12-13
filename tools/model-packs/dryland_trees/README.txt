DRYLANDS   /   Six static GLBs for Godot 4

Copy the dryland_trees folder into a Godot project. After import,
drag a GLB from the FileSystem dock into a 3D scene. Keep extracted
texture files with the imported models. No external shader is required.

Species                 Botanical name               Height
Honey mesquite          Neltuma glandulosa             9 m
Date palm               Phoenix dactylifera           14 m
Blue palo verde         Parkinsonia florida            8 m
Joshua tree             Yucca brevifolia               6 m
Wild olive              Olea europaea                  7 m
Desert willow           Chilopsis linearis             6 m

The set mixes species from different dry regions. For a strategy map,
place the date palm around oases, the mesquite and desert willow along
dry washes, the Joshua tree and palo verde on open desert terrain,
and the wild olive on rocky slopes. Rotate and scale instances uniformly
as needed. The origin sits at ground level. Y is up and units are metres.

Each model has two surfaces with embedded base colour, tangent-space
normal and packed roughness textures. The palm and Joshua tree have
individual leaf blades. Broadleaf trees use curved double-sided foliage
cards. The palo verde and desert willow are in bloom. No wind animation,
custom LOD meshes, collision shapes or ground planes are included.

The previews are Blender renders from 4 and 43 degrees above horizontal.
All six GLBs were imported and instantiated in Godot 4.7.2.

Base mesh triangle counts
blue_palo_verde.glb 6328
date_palm.glb 8032
desert_willow.glb 6184
honey_mesquite.glb 6028
joshua_tree.glb 7506
wild_olive.glb 6604
