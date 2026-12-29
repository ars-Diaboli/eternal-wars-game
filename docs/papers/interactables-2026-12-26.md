# Interactable silhouettes, 26 December 2026

**Historical trial.** The selections and chest exception below applied to this comparison.
See the later [pickup results](pickup-rework/README.md), [roadside loot](loot-rework.md)
and [current exceptions](../../tools/geometry-exceptions.json).

## Selected models

Keep the treasure chest, mage’s chest, Pandora’s Box and Mystical Garden revisions.
Only the treasure chest has a [geometry exception](../../tools/geometry-exceptions.json).
Use the original lumber, ore and gold piles. The tables and timings below describe
the seven trial models, including those three discarded variants.

## Trial brief

Keep the existing map fit, visit cells, yaw, painted finishes and material counts.
Use the 15 m adventure camera at 2560 × 1440 High. Projected sizes below are
equivalent sides at travel zoom from the intake review. The travel aims allow
1.5–2× the scenery target. The last column limits the trial including inherited
geometry. Retain the 2 px² check. Compare the shipped shapes, a capped control
where needed, and the candidates against grass, debris and the selected rider.

| Model | Source W × D × H, tiles | Travel px | Travel aim | Ordinary cap | Trial ceiling |
|---|---|---:|---:|---:|---:|
| Lumber, paired lashings | 0.69 × 0.81 × 0.62 at 80% after fitting | 42 | 1080–1440 | 3000 | 6400 |
| Gold, tilted stamped coin | 0.67 × 0.72 × 0.33 at 130% | 55 | 2400–3200 | 6000 | 10600 |
| Treasure chest, jewelled clasp | 0.80 × 0.75 × 0.56 | 50 | 2400–3200 | 3000 | 10800 |
| Ore, miner’s pick | 0.78 × 0.75 × 0.51 | 45 | 1080–1440 | 3000 | 1600 |
| Mage’s chest, star setting | 0.75 × 0.80 × 0.67 | 52 | 2400–3200 | 6000 | 5100 |
| Pandora’s Box, sealed eye | 0.70 × 0.72 × 0.65 at 120% | 52 | 2400–3200 | 6000 | 3400 |
| Mystical Garden, flower trellis | 1.94 × 1.87 × 1.93 on two by two | 147 | 9600–12800 | 12000 | 11500 |

Keep mercury simple. Use the original silver flask and cork, without handles on
either the loose resource or the workshop stock.

## Review

The intake audit covers 508 interactable meshes. The 120 artifacts and 189 guards
already exceed their ordinary cap and trigger the small-triangle review. Leave their
painted outlines and motion-specific cuts alone unless a particular silhouette fails.
All 50 mines, 124 sites and eight towns started within budget. The focused camera
review covered pickups and the garden beside a mercury workshop. It did not cover
every individual creature, reward or building in play.

| Model | Full before → trial | Middle / far | Under 2 px² at 1440p | Under 2 px² at 720p |
|---|---:|---:|---:|---:|
| Lumber | 5880 → 6320 | 5098 / 4158 | 76.53% | 95.50% |
| Gold | 10128 → 10444 | 6818 / 3312 | 85.39% | 90.58% |
| Treasure chest | 10430 → 10622 | 7740 / 5932 | 90.92% | 97.70% |
| Ore | 1104 → 1268 | 1266 / 1250 | 36.46% | 64.77% |
| Mage’s chest | 4365 → 4529 | 3377 / 3357 | 85.14% | 97.59% |
| Pandora’s Box | 2548 → 2880 | 2810 / 2572 | 69.54% | 94.36% |
| Mystical Garden | 9944 → 10890 | 10854 / 10628 | 40.30% | 71.18% |

The first three candidates needed individual review.
All three already exceeded their limits before the additions. To check cheaper
alternatives, substitute whole capped meshes into the same visible batches with
the same material slots and transforms. The controls retain the new identifying
features. These are visual controls only.

- The 2,792-triangle timber control kept both straps but lost the fine end rings
  and some bark ridges. The original bundle preserves the cut ends without straps.
- The 5,900-triangle gold control flattened adjacent rims into solid cylinders.
  The original stacks retain the stepped edges without the extra coin.
- The 2,860-triangle chest control lost brass scrolls and the distinction between
  individual coins. Keep the trim and the raised teal clasp above the treasure.
  The chest still triggers review at 1440p, down from 91.52%. Prioritize hidden
  surfaces before spending any more geometry here.

The ore trial added a pick across the rocks. The mage's sapphire is legible up close and becomes
a blue accent at travel distance. The red eye remains distinctive even at overview.
The flower trellis leaves the southeast entry clear. It is most visible at 7 m.
The [mercury handle trial](mercury-flask-2026-12-22.md) is archived. The original
2,844-triangle flask and packed levels match their pre-trial files byte for byte.

## Verification

Reused the pickup and site generators, existing material slots and original
reduced indices for the retained parts. Remap their imported positions, normals
and UVs to the new vertex order, append the new detail to both cuts, remeasure
projected area and repack colour and shadow indices together. Across the seven
revised models, GLBs grew from 3,727,840 to 3,938,196 bytes and level resources
from 420,508 to 444,397 bytes. This excludes the separate mercury reversal.

All 42 paired silhouette checks and 126 live views passed. All 1,008 live
detail selections matched. At most one covered pixel changed in each of 28
switch captures, always within the one-pixel boundary. All three applications
verified the 17 pickup packs and the garden.

The matched views use Godot 4.8 .NET Debug, Forward+ Vulkan, seed 42, full reveal,
hidden labels, native Auto, VSync off and a fixed 24 Hz simulation. Use level grass,
the rider at (12, 8), lumber, ore and gold at (9, 6), (11, 6) and (15, 6), and
treasure, mage and Pandora at (9, 10), (12, 10) and (15, 10). Repeat the six
models in order across nine columns and six rows at two-tile spacing for the
stress view. For the garden move the rider to (12, 9) with the garden at (14, 7).
The local comparison is at `.shots/interact/comparison.html`. Check `base`, `old/repeat-0`,
`control`, `final`, `clean` and `paired` under the same directory for the raw captures and logs.

| 15 m, one 48-frame sample per version | Wall ms before → after | GPU median ms | Visible draws | Video MB |
|---|---:|---:|---:|---:|
| 720p Low, integrated Radeon | 32.68 → 32.92 | 31.86 → 32.25 | 92 | 237.6 → 237.9 |
| 1440p High, RX 7900 XT | 4.58 → 4.72 | 3.99 → 4.32 | 95 | 539.9 → 540.2 |
| High, 54 pickups | 4.42 → 5.24 | 4.09 → 4.40 | 73 | 537.7 → 538.0 |
| High, garden and workshop | 4.54 → 4.99 | 4.02 → 4.36 | 90 | 539.7 → 539.9 |

The separate launches ran slower after the changes. To isolate just the three
exceptions, alternate their added triangles off and on in one process. Keep the
buffers resident and reverse the order between pairs. After 24 settling frames,
measure 120 frames for each condition. Across six pairs the median wall-time
change was +0.112 ms (range +0.025 to +0.277) with one of each and −0.001 ms
(range −0.145 to +0.230) with nine of each. Median paired GPU changes were
+0.022 and +0.014 ms. The repeated scene did not reproduce a consistent penalty
from these three features. This check does not isolate the four in-budget changes
or predict timings on large maps.
