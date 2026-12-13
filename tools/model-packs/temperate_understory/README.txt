TEMPERATE UNDERSTORY  /  Six shrubs and small trees for Godot 4

Copy the temperate_understory folder into your Godot project. After
import, drag a GLB from the FileSystem dock into your 3D scene.
Each file contains its own textures. Keep any extracted PNGs alongside
the model. No custom shaders are required.

Model               Botanical name          Height    Triangles
common_hazel        Corylus avellana         2.60 m       3,564
dog_rose            Rosa canina              1.45 m       4,004
common_box          Buxus sempervirens       1.15 m       5,096
black_elder         Sambucus nigra           2.35 m       2,940
scotch_broom        Cytisus scoparius        1.65 m       4,704
common_barberry     Berberis vulgaris        1.35 m       3,920

These are independent seasonal variants. The rose, elder and broom
are in bloom, the barberry is in fruit and the hazel and box are green.

One unit represents one metre. The pivot sits at ground level, with
Y up. Scale uniformly for your tiles and vary rotations around Y.

Each GLB has two surfaces with base colour, tangent-space normal and
packed roughness maps. Branches are opaque meshes. Leaf and flower
sprays use curved, double-sided cutouts. The flowers and fruit are part of
the foliage texture. No wind, collision shapes or custom LOD meshes.

All six models were instantiated in Godot 4.7.2. The previews show
Blender renders at 4 and 43 degrees above horizontal with a consistent
scale across the six plants. Ground and lighting are preview only.
