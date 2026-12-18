# Fog of war textures

`FogView` binds the selected artwork to `fog_art` in `shaders/fog_of_war.gdshader` (ADR-636).
Use opaque sRGB colour and generate mipmaps for all three paintings.

| File | Used for | Format |
|---|---|---|
| `parchment.png` | A single sheet under the exploration mask. Keep the compass at the left. | 1672×941 |
| `cumulus.png` | The drifting cloud deck. The shader blends opposite margins before repeating. | 1672×941 |
| `nebula.png` | Violet dust lanes for Celestial Abyss. The shader blends opposite margins and adds stars and meteors. | 1254×1254 |

See [art credits](CREDITS.md).
