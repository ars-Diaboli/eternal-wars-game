CONIFERS   /   Static models for Godot 4

Copy the conifers folder into your Godot project. After import, drag any GLB
from the FileSystem dock into a 3D scene. Each file is self-contained.
Keep any textures Godot extracts beside the models during import.

The pivot sits at the trunk base. Y is up. One unit represents one metre.
Scale uniformly to suit your tiles. The windswept pine leans toward local +X.
Rotate about Y to vary the trees or align the lean with a prevailing wind.

Model                 Height     Base mesh triangles
norway_spruce          16 m           7,516
scots_pine             17 m           4,076
italian_cypress        13 m           2,620
blue_spruce            12 m           6,700
european_larch         16 m           5,132
windswept_pine          9 m           4,076

Each model has one mesh with two surfaces. The tapered wood geometry uses
opaque bark. The crown uses double-sided, alpha-tested branch cards with
vertex shading. These are fixed in 3D space. There are no camera-facing
billboards, wind animations, collision shapes or custom LOD meshes.

For forests, group repeated instances by species and region with MultiMesh.
Check canopy coverage at your smallest zoom if using generated mesh LODs.
The preview shows Blender renders of these GLBs from near ground level
and 43 degrees above horizontal. Ground, cameras and lighting are preview only.
