SOUTHEAST ASIA   /   Six non-blooming trees for Godot 4

Copy the southeast_asia_trees folder into a Godot project. Drag any GLB
from the FileSystem dock into a scene after import. Keep extracted texture
files with the imported models. No external shader is required.

Tree                     Height     Suggested map use
Meranti                    23 m     Tall rainforest canopy
Betel nut palm             16 m     Groves and settlement edges
Teak                       16 m     Seasonal forest
Tropical almond            12 m     Beach margins and coastal roads
Coastal pandanus            7 m     Sandy shores and estuary edges
Durian                     17 m     Orchard and lowland forest

All six have green foliage with no flowers or fruit. They are stylized
game-scale interpretations. The meranti represents a general tree form.
Y is up. One unit represents one metre.
The pivot sits at ground level. Rotate around Y and scale uniformly.

Each file contains bark and foliage surfaces with embedded base colour,
normal and packed roughness textures. The palm and pandanus have modeled
leaf blades. Broadleaf trees use curved double-sided foliage cards.
No collision shapes, animations, custom LOD meshes or ground planes.

The previews are Blender renders at 4 and 43 degrees above horizontal.
All six GLBs were imported and instantiated in Godot 4.7.2.

Base mesh triangle counts
betel_nut_palm.glb 6964
coastal_pandanus.glb 4988
durian.glb 6900
meranti.glb 6684
teak.glb 6000
tropical_almond.glb 7200
