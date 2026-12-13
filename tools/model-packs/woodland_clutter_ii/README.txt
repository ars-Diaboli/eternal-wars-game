WOODLAND FLOOR II   /   12 walkable clutter meshes for Godot 4

Copy woodland_clutter_ii into the project. Allow the GLBs to import and drag
individual models into a scene. Keep imported textures beside the models.
Each GLB is independent. The CSV lists dimensions in metres and triangle counts.

Y up, pivot centred at ground level. One unit represents one metre.
No collision bodies, navigation obstacles, ground planes, animation or LOD meshes.
Exclude decorative meshes from navigation baking if your bake uses visual geometry.
Use uniform scale and vary rotation around Y for scattering.

One opaque double-sided material per model with embedded base colour atlas
and vertex colours. Keep vertex colour modulation when overriding materials.
Leaves, twigs, stems, caps, wood and acorns are modeled geometry.
Previews show Blender renders from 48 and 14 degrees above horizontal.
