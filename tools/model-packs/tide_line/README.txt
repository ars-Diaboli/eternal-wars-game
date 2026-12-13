TIDE LINE  /  Twelve walkable ground details for Godot 4
Copy tide_line into the project and instance the GLBs on the terrain.
Origin at ground level, centred in X/Z. Y is up. One unit equals one metre.
One static mesh and one material per asset with embedded colour, normal and
roughness maps. No ground plane, collision shapes, navigation or custom LODs.
Leave the underlying grid cells walkable. visual_bounds.json gives only the
local visual extent in metres. The CSV lists dimensions and triangle counts.
The previews show the exported meshes at 48 and 14 degrees, individually framed.
Tide_Line_scale.jpg shows all twelve together at a common scale.
