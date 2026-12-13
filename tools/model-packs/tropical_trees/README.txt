TROPICAL AND SUBTROPICAL TREES   /   Six static GLBs for Godot 4

Copy the tropical_trees folder into a Godot project. After import,
drag a GLB from the FileSystem dock into a 3D scene. Keep extracted
texture files with the imported models. No external shader is required.

Species                    Botanical name              Height
African baobab             Adansonia digitata           14 m
Chinese fan palm           Livistona chinensis          13 m
Blue jacaranda             Jacaranda mimosifolia        12 m
Canary Island dragon tree  Dracaena draco                8 m
Mango                      Mangifera indica             11 m
Umbrella thorn             Vachellia tortilis           10 m

These trees represent different regions. For a strategy map, group
baobabs and umbrella thorns on dry plains, use dragon trees on rocky
slopes and place the palm, mango and flowering jacaranda in greener
areas. Give the broad umbrella thorn extra room on either side.

Y is up. One unit represents one metre. The origin is at the base of
the trunk. Use uniform scale and vary rotations around Y.

Each mesh uses two surfaces with embedded base colour, tangent-space
normal and packed roughness textures. The palm and dragon tree have
individual leaf blades. The broadleaf trees use curved double-sided
foliage cards. The jacaranda has violet blossoms. No animation, custom
LOD meshes, collision shapes or ground planes are included.

The previews are Blender renders from 4 and 43 degrees above horizontal.
All six GLBs were imported and instantiated in Godot 4.7.2.

Base mesh triangle counts
african_baobab.glb 5036
blue_jacaranda.glb 6872
canary_dragon_tree.glb 7088
chinese_fan_palm.glb 6510
mango.glb 7178
umbrella_thorn.glb 5954
