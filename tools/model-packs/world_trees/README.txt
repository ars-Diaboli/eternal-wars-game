WORLD TREES   /   Six non-blooming trees for Godot 4

Copy the world_trees folder into a Godot project. Drag any GLB
from the FileSystem dock into a scene after import. Keep extracted texture
files with the imported models. No external shader is required.

Tree                       Height     Suggested map use
Bald cypress                 19 m     Marsh and river margins
Traveller’s tree             12 m     Tropical paths and clearings
Ginkgo                       15 m     Autumn groves and temple gardens
Queensland bottle tree       10 m     Dry woodland
Rainbow eucalyptus           24 m     Humid rainforest
Monkey puzzle                16 m     Mountain slopes

No flowers or fruit. Ginkgo is shown in autumn. These are artistic
game-scale interpretations. The traveller’s tree has a narrow profile
when viewed edge-on. Turn the broad fan towards your main camera.
Y is up. One unit represents one metre.
The pivot sits at ground level. Rotate around Y and scale uniformly.

Each file contains bark and foliage surfaces with embedded base colour,
normal and packed roughness textures. The traveller’s tree has modeled
leaf blades. Other trees use curved double-sided foliage cards.
No collision shapes, animations, custom LOD meshes or ground planes.

The previews are Blender renders at 4 and 43 degrees above horizontal.
All six GLBs were imported and instantiated in Godot 4.7.2.

Base mesh triangle counts
bald_cypress.glb 9100
ginkgo.glb 6976
monkey_puzzle.glb 7696
queensland_bottle_tree.glb 5776
rainbow_eucalyptus.glb 6976
travellers_tree.glb 2962
