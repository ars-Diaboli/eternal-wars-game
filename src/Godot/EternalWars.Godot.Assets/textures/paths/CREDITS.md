# Road and river strips

Painted strips, PNG with transparency, generated for this project by the owner (2026-11-29) from the prompts in
`docs/content/prompts/road-river-prompts.md`, each cut to its visible width (the transparent sides off, a little margin left) and scaled
to 512 px wide, keeping its proportions. Laid along the adventure map's roads and rivers by `EternalWars.Godot.Shared.Map.PathStrips`
(ADR-428); a kind without its file shows its flat colour. Imported with mipmaps.

| File | Used for |
|---|---|
| road_dirt.png / road_gravel.png / road_cobblestone.png | the three roads (0.65 of a tile wide) |
| river_clear.png / river_icy.png / river_muddy.png / river_lava.png | the four rivers (a tile wide; the lava glows from its own picture) |

The joints (`<strip>_joint.png`, a round patch over bends, forks and ends) are not drawn yet; the game uses each as soon as its file is
here.
