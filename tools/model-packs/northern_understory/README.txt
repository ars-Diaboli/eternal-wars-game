NORTHERN UNDERSTORY  /  Six shrubs and small trees for Godot 4

Copy the northern_understory folder into your Godot project. After
import, drag a GLB from the FileSystem dock into your 3D scene.
Each file contains its own textures. Keep any extracted PNGs alongside
the model. No custom shaders are required.

Model               Botanical name           Height    Triangles
green_alder         Alnus alnobetula          3.20 m       2,940
common_juniper      Juniperus communis        2.40 m       3,920
dwarf_birch         Betula nana               0.90 m       4,704
mountain_pine       Pinus mugo                1.70 m       3,920
downy_willow        Salix lapponum            1.35 m       3,528
red_currant         Ribes rubrum              1.20 m       3,920

One unit represents one metre. The pivot sits at ground level, with
Y up. Scale uniformly for your tiles and vary rotations around Y.

Each GLB has two surfaces with base colour, tangent-space normal and
packed roughness maps. Branches are opaque meshes. Leaf and needle
sprays use curved, double-sided cutouts. Currant berries are part of
the foliage texture. No wind, collision shapes or custom LOD meshes.

All six models were instantiated in Godot 4.7.2. The previews show
Blender renders at 4 and 43 degrees above horizontal with a consistent
scale across the six plants. Ground and lighting are preview only.
