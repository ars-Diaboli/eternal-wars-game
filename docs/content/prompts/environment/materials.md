# Materials

Part of the [environment prompts](../environment-prompts.md): read its [Use a prompt](../environment-prompts.md#use-a-prompt) and
[Output](../environment-prompts.md#output) first, and paste [`MAT-NEG`](../environment-prompts.md#negative-prompt) as the negative
prompt with every block.

Shared tileable materials for the models, so pieces of one family match; 2048 px, saved as `mat_<id>.png` and its maps.

Treat the 2048 px images as authoring masters. For [converted deadwood](../../../technical/development.md#deadwood-finish)
provide matching albedo, normal and packed ORM maps with the registered stems. Ship at most 1024 px and
generate the 256 px set. Preserve green roughness, blue metallic and the original vertex tint.

**`mat_bark-oak.png`**

```text
Seamless tileable PBR material seen straight on, evenly lit with flat ambient light, no shadows, no perspective, rich natural colour,
crisp detail, covering about 2 by 2 metres of surface. Albedo without lighting, with matching normal, roughness, ambient occlusion and
height maps. Bark: thick deeply furrowed dark grey-brown oak bark, green moss in the furrows.
```

**`mat_bark-pine.png`**

```text
Seamless tileable PBR material seen straight on, evenly lit with flat ambient light, no shadows, no perspective, rich natural colour,
crisp detail, covering about 2 by 2 metres of surface. Albedo without lighting, with matching normal, roughness, ambient occlusion and
height maps. Bark: reddish-brown pine bark in flaking plates, resin streaks.
```

**`mat_bark-dead.png`**

```text
Seamless tileable PBR material seen straight on, evenly lit with flat ambient light, no shadows, no perspective, rich natural colour,
crisp detail, covering about 2 by 2 metres of surface. Albedo without lighting, with matching normal, roughness, ambient occlusion and
height maps. Bark: bare silver-grey dead wood, cracked and split along the grain, a few peeling strips of dark bark.
```

**`mat_foliage.png`**

```text
Seamless tileable PBR material seen straight on, evenly lit with flat ambient light, no shadows, no perspective, rich natural colour,
crisp detail, covering about 2 by 2 metres of surface. Albedo without lighting, with matching normal, roughness, ambient occlusion and
height maps. Foliage: a dense mass of small green leaves in clumps with lighter sunlit tips, for a tree crown seen from above, with an
alpha mask at the leaf edges.
```

**`mat_rock-grey.png`**

```text
Seamless tileable PBR material seen straight on, evenly lit with flat ambient light, no shadows, no perspective, rich natural colour,
crisp detail, covering about 2 by 2 metres of surface. Albedo without lighting, with matching normal, roughness, ambient occlusion and
height maps. Rock: weathered grey granite, rough and fractured, green moss and yellow lichen patches.
```

**`mat_rock-ochre.png`**

```text
Seamless tileable PBR material seen straight on, evenly lit with flat ambient light, no shadows, no perspective, rich natural colour,
crisp detail, covering about 2 by 2 metres of surface. Albedo without lighting, with matching normal, roughness, ambient occlusion and
height maps. Rock: warm ochre and tan sandstone, layered, orange lichen crusts.
```

**`mat_rock-basalt.png`**

```text
Seamless tileable PBR material seen straight on, evenly lit with flat ambient light, no shadows, no perspective, rich natural colour,
crisp detail, covering about 2 by 2 metres of surface. Albedo without lighting, with matching normal, roughness, ambient occlusion and
height maps. Rock: black basalt with a ropy surface, fine red-glowing cracks (also as an emissive map).
```

**`mat_rock-slate.png`**

```text
Seamless tileable PBR material seen straight on, evenly lit with flat ambient light, no shadows, no perspective, rich natural colour,
crisp detail, covering about 2 by 2 metres of surface. Albedo without lighting, with matching normal, roughness, ambient occlusion and
height maps. Rock: wet blue-grey slate with violet mineral veins and a slight sheen.
```

**`mat_masonry.png`**

```text
Seamless tileable PBR material seen straight on, evenly lit with flat ambient light, no shadows, no perspective, rich natural colour,
crisp detail, covering about 2 by 2 metres of surface. Albedo without lighting, with matching normal, roughness, ambient occlusion and
height maps. Masonry: old fitted grey stone blocks with worn edges, dark mortar joints, moss and stains running down.
```

**`mat_bone.png`**

```text
Seamless tileable PBR material seen straight on, evenly lit with flat ambient light, no shadows, no perspective, rich natural colour,
crisp detail, covering about 2 by 2 metres of surface. Albedo without lighting, with matching normal, roughness, ambient occlusion and
height maps. Bone: bleached weathered bone, fine cracks, yellowed in the hollows.
```

**`mat_ice-snow.png`**

```text
Seamless tileable PBR material seen straight on, evenly lit with flat ambient light, no shadows, no perspective, rich natural colour,
crisp detail, covering about 2 by 2 metres of surface. Albedo without lighting, with matching normal, roughness, ambient occlusion and
height maps. Snow cover: clean packed snow with blue shade, to lie on top surfaces.
```

