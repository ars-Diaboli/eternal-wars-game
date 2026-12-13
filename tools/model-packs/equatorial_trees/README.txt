EQUATORIAL TREES   /   Six static GLBs for Godot 4

Copy the equatorial_trees folder into your project. After import, drag
a GLB from the FileSystem dock into a 3D scene. Keep extracted texture
files with the imported models. No external shader is required.

Species                 Botanical name               Height
Kapok                   Ceiba pentandra               23 m
Coconut palm            Cocos nucifera                17 m
Red mangrove            Rhizophora mangle             10 m
Banyan                  Ficus benghalensis            14 m
African oil palm        Elaeis guineensis             12 m
Royal poinciana         Delonix regia                 12 m

This is a mixed tropical set for a strategy map. Each model uses Y up,
one metre per unit and a ground-level origin at the base of its trunk.
Scale uniformly and rotate around Y. The coconut palm leans toward +X.
Place mangrove roots on the bed or muddy shore and set the water height
independently. The banyan's aerial roots extend to the ground across
a wide area and suit relatively level terrain.

Each file contains bark and foliage surfaces with embedded base colour,
normal and packed roughness textures. The palms have individual curved
leaflets. Broadleaf trees use curved double-sided alpha-tested sprays.
The poinciana is in flower. No animation, custom LOD meshes, collision,
ground planes or water surfaces are included.

The previews are Blender renders at 4 and 43 degrees above horizontal.
All six GLBs were imported and instantiated in Godot 4.7.2.

Base mesh triangle counts
african_oil_palm.glb 7854
banyan.glb 7840
coconut_palm.glb 6036
kapok.glb 6072
red_mangrove.glb 7056
royal_poinciana.glb 6636
