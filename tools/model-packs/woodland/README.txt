WOODLAND  /  Six trees for Godot 4

Copy the woodland folder into a Godot project. Drag any GLB from the
FileSystem dock into a 3D scene after import. Keep extracted texture
files with the imported models. No external shader is required.

Species                  Scientific name           Height    Triangles
European beech           Fagus sylvatica             16 m        7,246
European silver fir      Abies alba                  19 m        8,252
American sweetgum        Liquidambar styraciflua     15 m        7,246
Western redcedar         Thuja plicata               18 m        7,712
Small-leaved linden      Tilia cordata               14 m        7,246
Eastern hemlock          Tsuga canadensis            17 m        8,132

The sweetgum has autumn foliage. The other five trees are green.
The pivot is at the trunk base. Y is up. One unit represents one metre.
Scale uniformly and rotate around Y to vary placement on the map.

Each GLB contains two mesh surfaces with embedded base color, normal
and packed roughness textures. Bark maps are 512 x 1024. Leaf sprays
use 512 x 512 textures on curved, double-sided alpha-tested cards.
There are no animation tracks, collision shapes or custom LOD meshes.
For dense forests, group repeated instances by species and region with
MultiMesh and check the canopy at your intended zoom level.

Both rows of the preview are Blender renders of these GLBs, from
4 and 43 degrees above horizontal. Ground, cameras and lighting are
preview only. Godot 4.7.2 was used to verify import and instantiation.
