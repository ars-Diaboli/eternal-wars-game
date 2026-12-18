# Fog of war textures

`FogView` binds the selected artwork to `fog_art` in `shaders/fog_of_war.gdshader` (ADR-636).
Use opaque sRGB colour and generate mipmaps for the two paintings.

| File | Used for | Format |
|---|---|---|
| `parchment.png` | A single sheet under the exploration mask. Keep the compass at the left. | 1672×941 |
| `cumulus.png` | The drifting cloud deck. The shader blends opposite margins before repeating. | 1672×941 |
| `nebula.png` (optional) | Replaces the procedural nebula in Dark. Stars stay procedural. | seamless tile, 2048×2048, RGB, mostly black |

See [art credits](CREDITS.md).
