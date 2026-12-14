# Road and river strips

Painted strips, PNG with transparency, generated for this project by the owner (2026-11-29) from the prompts in
`docs/content/prompts/road-river-prompts.md`, each cut to its visible width (the transparent sides off, a little margin left) and scaled
to 512 px wide, keeping its proportions. River art is laid along the map by `EternalWars.Godot.Shared.Map.PathStrips`
(ADR-428); a kind without its file shows its flat colour. Imported with mipmaps.

| File | Used for |
|---|---|
| road_dirt.png / road_gravel.png / road_cobblestone.png | reference art for the three roads, including their joints (now procedural, ADR-572) |
| river_clear.png / river_icy.png / river_muddy.png / river_lava.png | the four rivers (a tile wide; the lava glows from its own picture) |
| `<strip>_joint.png` (seven) | a round patch, as wide as its strip, over the centre of every fork, end and lone tile of a road (its bends are curves, ADR-482) and every bend, fork, end and lone tile of a river; each cut to a square around its patch and scaled to 512 × 512 |
