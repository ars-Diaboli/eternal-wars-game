# Solid artifacts on the adventure map

[Scrolls and orbs](scrolls-orbs.webp) · [Weapons and tools](weapons.webp) · [Rings](rings.webp)

![All 35 named artifacts from the game camera](overview.webp)

The comparisons show the earlier relief meshes beside the solid models at 7 m, a 45°
camera turn and travel views at 15 m. The 7 m views make the openings and thickness
visible. High uses 2560 × 1440 at native scale. Low uses 1280 × 720 with an internal
scale of 0.75. Each crop preserves the output pixels. All items share the same daylight
and grass setting. Hover, glints and ground lighting remain active.

## What survives a turn

- **Spell scrolls.** The two rolls have an inner wall, a visible lip, bindings and raised
  seals. The open sheets bow between separate rods. The three ribbons distinguish level
  four from the single violet seal on level three.
- **Weapons.** The cutting edges narrow along the blade and the grips have round
  sections. The two bows keep different curves. The Sharpshooter carries a separate
  arrow and string. The Lizard Warrior’s Flail has alternating links and a spiked head.
  The Woodcutter’s Axe and Sceptre of Cinders use the same construction but occupy
  the miscellaneous slot.
- **Rings.** A turn exposes the inner band and the underside of the setting. The Ring of
  Vitality uses intertwined stems. The Ring of the Magi retains its suspended central orb.
- **Orbs.** The four elemental globes share a turned base and four claws. Their paintings
  identify the element. The Mystic Orb of Mana sits on a separate tripod.

The thinnest bowstring and individual chain links merge at 720p. Look for the bow’s
outline and arrow or the flail’s hanging head. The rarity light marks the pickup.
The inventory painting supplies surface detail, so some highlights remain fixed as
the camera turns.

## Geometry

The original inventory-based relief meshes used a dense grid on both faces. The
[solid workshop](../../technical/asset-pipeline.md#named-artifacts) uses closed
sections for each part and keeps the original painted material. The table counts one
of each model. The level columns are the three mesh complexities available to the
renderer independently of the graphics preset.

| Family | Models | Original full | Full | Middle | Far |
|---|---:|---:|---:|---:|---:|
| Spell scrolls | 4 | 43,084 | 5,364 | 4,528 | 3,696 |
| Weapon slot | 14 | 143,892 | 11,574 | 10,494 | 9,030 |
| Rings | 10 | 109,284 | 11,340 | 9,700 | 6,718 |
| Orbs | 5 | 53,212 | 7,072 | 6,220 | 5,370 |
| Miscellaneous axe and sceptre | 2 | 21,564 | 1,376 | 1,284 | 1,134 |
| **Total** | **35** | **371,036** | **36,726** | **32,226** | **25,948** |

Full-detail geometry fell by **90.1%**. The combined GLBs and reduced index files
fell from 11,276,169 to 1,347,521 bytes on disk. No new texture files are needed.
These are storage and geometry measurements. Frame time and graphics memory depend
on the rest of the scene.

## Checks

- All 35 fit their normal intake limits. Nineteen have a 1,500-triangle cap and
  sixteen have a 3,000-triangle cap. The [quarter-cell trial](../../technical/geometry.md#cell-budget-trial)
  excludes artifacts. At 15 m and 1440p the share of triangles below 2 px² ranges
  from 55.0% to 89.8%. All 35 previously triggered the 90% review flag.
- Both cuts on every model save at least 5% or 64 triangles. In 210 comparisons at
  −45°, 0° and +45°, no silhouette moved beyond the two-pixel margin at 160 px or
  the one-pixel margin at 50 px. The bow and sword entries in
  [geometry-pairs.json](../../../tools/geometry-pairs.json) preserve thin edges.
- The game, editor and harness verified the artifact index. In the game the High,
  Medium and Low presets each used one surface, both geometry reductions and the
  matching 512 px inventory paint per model. The same renderer handles named
  artifacts and level-specific spell scrolls.

## Equipment, relics and rarity markers

The other 82 named models use the same inventory paint and closed sections. These include
seven shields, eight helms and crowns, ten suits of armour, ten neck pieces, six cloaks,
three pairs of boots and 38 miscellaneous items. The three unresolved rarity markers use
metal and gem finishes. A winged medal, an orb within intersecting hoops and a hollow
coronet distinguish them even before an item is selected.

| Models | Previous full | Full | Middle | Far |
|---|---:|---:|---:|---:|
| 82 named and three generic | 903,772 | 126,886 | 107,982 | 88,276 |

These are sums for one of each model. All 85 fit their intake caps and pass the
2 px² check. Compare the openwork of the Amulet of the Deep, the coiled bowstring,
shield rims and the crown points at both switches. At 720p thin links merge at
travel distance. The halo and outer contour carry the pickup cue.
