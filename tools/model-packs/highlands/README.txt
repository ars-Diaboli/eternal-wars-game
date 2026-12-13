HIGHLANDS  /  Six mountain trees for Godot 4

Copy the highlands folder into a Godot project and drag the imported
GLBs from the FileSystem dock into your scene. Keep extracted texture
files with the imported models. No external shader is required.

Species                 Scientific name                        Height
Swiss stone pine        Pinus cembra                             12 m
Subalpine fir           Abies lasiocarpa                         16 m
Mountain birch          Betula pubescens subsp. czerepanovii       9 m
Alpine larch            Larix lyallii                            14 m
Bristlecone pine        Pinus longaeva                            8 m
Mountain hemlock        Tsuga mertensiana                        11 m

The larch has autumn needles. All other crowns are green.
The pivot sits at the trunk base with Y up and one metre per unit.
Keep trunks upright on the slopes. Align the hemlock's local +X
with the direction in which wind blows across exposed ridges.
The birch and bristlecone suit rocky outcrops and the upper tree line.
The taller fir, larch and Swiss stone pine suit sheltered slopes.

Each GLB contains two mesh surfaces with embedded base color, normal
and packed roughness textures. Bark maps are 512 x 1024. Foliage uses
512 x 512 textures on curved, double-sided alpha-tested cards.
There are no animation tracks, collision shapes or custom LOD meshes.

The preview shows Blender renders of these GLBs at 4 and 43 degrees
above horizontal. Ground, cameras and lighting are preview only.
Godot 4.7.2 was used to verify import and instantiation.

Base mesh triangle counts
alpine_larch.glb 6272
bristlecone_pine.glb 5270
mountain_birch.glb 6290
mountain_hemlock.glb 5692
subalpine_fir.glb 7784
swiss_stone_pine.glb 7028
