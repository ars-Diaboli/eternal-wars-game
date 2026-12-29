# Adventure models over budget

**Historical inventory.** These rows describe the 26 December snapshot (`c4172b39`).
[Run the audit](../technical/geometry.md#check-generation) before selecting models for review.

[Library summary](geometry-cell-trial.md#models-by-budget-use) · [Below half](geometry-below-half.md) · [Combined CSV](geometry-budget-inventory.csv)

**288 of 1,277 models** exceed the [quarter-cell planning budget](../technical/geometry.md#cell-budget-trial) at full detail.
The 26 December 2026 audit covers the model library at `c4172b39` and excludes guards, artifacts and bake inputs.
Counts precede exceptions. Each shared model appears once at its lowest applicable allowance.

The largest triangle excess comes first in each family. **Over by** is the number of triangles above the allowance.

Paths start in [models](../../src/Godot/EternalWars.Godot.Assets/models/). A `#` identifies a named mesh in the ground cover pack.
Cells count the occupied footprint. Layers count quarter-cell steps in the fitted height of the placement.

[Nature obstacles (235)](#nature-obstacles) · [Other scenery (9)](#other-scenery) · [Living trees (25)](#living-trees) · [Dead trees (6)](#dead-trees) · [Shrubs (8)](#shrubs) · [Pickups (5)](#pickups)

## Nature obstacles

| Model | Cells | Layers | LOD0 triangles | Budget | Used | Over by |
|---|---:|---:|---:|---:|---:|---:|
| `nature/obstacle_stormfall.glb` | 2 | 5 | 26,757 | 10,000 | 267.570% | 16,757 |
| `nature/obstacle_old_root.glb` | 1 | 5 | 21,654 | 5,000 | 433.080% | 16,654 |
| `nature/obstacle_pine_gate.glb` | 2 | 7 | 30,316 | 14,000 | 216.543% | 16,316 |
| `nature/obstacle_tumble_snare.glb` | 1 | 3 | 17,993 | 3,000 | 599.767% | 14,993 |
| `nature/obstacle_silver_saltbush.glb` | 1 | 3 | 17,937 | 3,000 | 597.900% | 14,937 |
| `nature/obstacle_spruce_bowl.glb` | 2 | 10 | 32,905 | 18,000 | 182.806% | 14,905 |
| `nature/obstacle_amber_rift.glb` | 1 | 8 | 22,453 | 8,000 | 280.663% | 14,453 |
| `nature/obstacle_ember_copse.glb` | 2 | 6 | 26,453 | 12,000 | 220.442% | 14,453 |
| `nature/obstacle_wind_juniper.glb` | 1 | 4 | 18,113 | 4,000 | 452.825% | 14,113 |
| `nature/obstacle_desert_sage.glb` | 1 | 3 | 16,987 | 3,000 | 566.233% | 13,987 |
| `nature/obstacle_buckthorn.glb` | 1 | 3 | 16,904 | 3,000 | 563.467% | 13,904 |
| `nature/obstacle_bloodbriar_vault.glb` | 1 | 4 | 17,708 | 4,000 | 442.700% | 13,708 |
| `nature/obstacle_hookthorn.glb` | 1 | 4 | 17,373 | 4,000 | 434.325% | 13,373 |
| `nature/obstacle_salt_tamarisk.glb` | 2 | 5 | 23,114 | 10,000 | 231.140% | 13,114 |
| `nature/obstacle_creosote.glb` | 1 | 3 | 16,043 | 3,000 | 534.767% | 13,043 |
| `nature/obstacle_holly_chalk.glb` | 1 | 3 | 15,911 | 3,000 | 530.367% | 12,911 |
| `nature/obstacle_rust_sumac.glb` | 1 | 4 | 16,337 | 4,000 | 408.425% | 12,337 |
| `nature/obstacle_pine_scour.glb` | 1 | 7 | 19,299 | 7,000 | 275.700% | 12,299 |
| `nature/obstacle_birch_fan.glb` | 1 | 5 | 17,275 | 5,000 | 345.500% | 12,275 |
| `nature/obstacle_sea_holly.glb` | 1 | 2 | 14,240 | 2,000 | 712.000% | 12,240 |
| `nature/obstacle_bier_cart.glb` | 1 | 5 | 16,931 | 5,000 | 338.620% | 11,931 |
| `nature/obstacle_tarn_rim.glb` | 2 | 6 | 23,336 | 12,000 | 194.467% | 11,336 |
| `nature/obstacle_kelp_pool.glb` | 1 | 2 | 13,141 | 2,000 | 657.050% | 11,141 |
| `nature/obstacle_larch_hollow.glb` | 2 | 8 | 26,990 | 16,000 | 168.688% | 10,990 |
| `nature/obstacle_brood_nest.glb` | 1 | 4 | 14,804 | 4,000 | 370.100% | 10,804 |
| `nature/obstacle_wattle_fold.glb` | 2 | 4 | 18,389 | 8,000 | 229.863% | 10,389 |
| `nature/obstacle_dune_rose.glb` | 1 | 3 | 13,093 | 3,000 | 436.433% | 10,093 |
| `nature/obstacle_wheel_tangle.glb` | 1 | 4 | 14,050 | 4,000 | 351.250% | 10,050 |
| `nature/obstacle_briar_tablets.glb` | 1 | 5 | 14,412 | 5,000 | 288.240% | 9,412 |
| `nature/obstacle_crocodile.glb` | 1 | 1 | 9,999 | 1,000 | 999.900% | 8,999 |
| `nature/obstacle_barrel_colony.glb` | 1 | 3 | 11,801 | 3,000 | 393.367% | 8,801 |
| `nature/obstacle_snagged_weed.glb` | 1 | 4 | 12,761 | 4,000 | 319.025% | 8,761 |
| `nature/obstacle_silver_hedge.glb` | 1 | 4 | 12,690 | 4,000 | 317.250% | 8,690 |
| `nature/obstacle_shrouded_bier.glb` | 1 | 4 | 12,608 | 4,000 | 315.200% | 8,608 |
| `nature/obstacle_knuckle_hornbeam.glb` | 1 | 6 | 14,567 | 6,000 | 242.783% | 8,567 |
| `nature/obstacle_cranberry_mat.glb` | 1 | 2 | 10,564 | 2,000 | 528.200% | 8,564 |
| `nature/obstacle_chuparosa.glb` | 1 | 3 | 11,481 | 3,000 | 382.700% | 8,481 |
| `nature/obstacle_drake.glb` | 1 | 2 | 10,369 | 2,000 | 518.450% | 8,369 |
| `nature/obstacle_ivory_thorn.glb` | 1 | 3 | 11,313 | 3,000 | 377.100% | 8,313 |
| `nature/obstacle_oat_hummock.glb` | 1 | 3 | 11,217 | 3,000 | 373.900% | 8,217 |
| `nature/obstacle_stilt_thicket.glb` | 2 | 8 | 24,212 | 16,000 | 151.325% | 8,212 |
| `nature/obstacle_ruby_saltbush.glb` | 1 | 3 | 11,195 | 3,000 | 373.167% | 8,195 |
| `nature/obstacle_rye_scarp.glb` | 1 | 3 | 11,129 | 3,000 | 370.967% | 8,129 |
| `nature/obstacle_witch_aspen.glb` | 1 | 8 | 16,092 | 8,000 | 201.150% | 8,092 |
| `nature/obstacle_creosote_ring.glb` | 1 | 3 | 11,082 | 3,000 | 369.400% | 8,082 |
| `nature/obstacle_quartz_breach.glb` | 1 | 5 | 13,068 | 5,000 | 261.360% | 8,068 |
| `nature/obstacle_striped_agave.glb` | 1 | 3 | 11,038 | 3,000 | 367.933% | 8,038 |
| `nature/obstacle_briar_maw.glb` | 1 | 5 | 13,010 | 5,000 | 260.200% | 8,010 |
| `nature/obstacle_crab.glb` | 1 | 2 | 9,999 | 2,000 | 499.950% | 7,999 |
| `nature/obstacle_scorpion.glb` | 1 | 2 | 9,999 | 2,000 | 499.950% | 7,999 |
| `nature/obstacle_boar.glb` | 1 | 2 | 9,998 | 2,000 | 499.900% | 7,998 |
| `nature/obstacle_stag.glb` | 1 | 2 | 9,998 | 2,000 | 499.900% | 7,998 |
| `nature/obstacle_fir_saddle.glb` | 2 | 9 | 24,863 | 17,000 | 146.253% | 7,863 |
| `nature/obstacle_dry_bunchgrass.glb` | 1 | 3 | 10,724 | 3,000 | 357.467% | 7,724 |
| `nature/obstacle_strangler_fig.glb` | 1 | 7 | 14,586 | 7,000 | 208.371% | 7,586 |
| `nature/obstacle_wind_cut.glb` | 2 | 7 | 21,567 | 14,000 | 154.050% | 7,567 |
| `nature/rural_hay_hurdle.glb` | 2 | 4 | 15,290 | 8,000 | 191.125% | 7,290 |
| `nature/obstacle_bramble_well.glb` | 1 | 5 | 12,019 | 5,000 | 240.380% | 7,019 |
| `nature/obstacle_thorn_span.glb` | 2 | 5 | 17,018 | 10,000 | 170.180% | 7,018 |
| `nature/obstacle_mussel_outcrop.glb` | 1 | 3 | 9,989 | 3,000 | 332.967% | 6,989 |
| `nature/obstacle_roped_lava.glb` | 1 | 2 | 8,984 | 2,000 | 449.200% | 6,984 |
| `nature/obstacle_straw_skirt.glb` | 1 | 3 | 9,952 | 3,000 | 331.733% | 6,952 |
| `nature/obstacle_hookthorn_brake.glb` | 2 | 4 | 14,872 | 8,000 | 185.900% | 6,872 |
| `nature/obstacle_dust_sallow.glb` | 1 | 4 | 10,683 | 4,000 | 267.075% | 6,683 |
| `nature/obstacle_silver_sage.glb` | 1 | 3 | 9,543 | 3,000 | 318.100% | 6,543 |
| `nature/obstacle_spore_bank.glb` | 1 | 2 | 8,493 | 2,000 | 424.650% | 6,493 |
| `nature/obstacle_ash_swept.glb` | 1 | 5 | 11,473 | 5,000 | 229.460% | 6,473 |
| `nature/obstacle_puffball_bank.glb` | 1 | 2 | 8,459 | 2,000 | 422.950% | 6,459 |
| `nature/obstacle_coiled_bracken.glb` | 1 | 4 | 10,349 | 4,000 | 258.725% | 6,349 |
| `nature/obstacle_briar_nimbus.glb` | 1 | 7 | 13,344 | 7,000 | 190.629% | 6,344 |
| `nature/obstacle_pallid_bush.glb` | 1 | 3 | 9,283 | 3,000 | 309.433% | 6,283 |
| `nature/obstacle_flag_juniper.glb` | 1 | 8 | 14,233 | 8,000 | 177.913% | 6,233 |
| `nature/rural_net_boat.glb` | 2 | 2 | 10,203 | 4,000 | 255.075% | 6,203 |
| `nature/obstacle_weeping_willow.glb` | 1 | 5 | 11,194 | 5,000 | 223.880% | 6,194 |
| `nature/obstacle_urn_pedestal.glb` | 1 | 6 | 12,136 | 6,000 | 202.267% | 6,136 |
| `nature/obstacle_split_nursery.glb` | 1 | 7 | 13,082 | 7,000 | 186.886% | 6,082 |
| `nature/obstacle_crook_locust.glb` | 1 | 7 | 13,063 | 7,000 | 186.614% | 6,063 |
| `nature/obstacle_ivy_stairs.glb` | 1 | 3 | 9,022 | 3,000 | 300.733% | 6,022 |
| `nature/obstacle_nurse_log.glb` | 1 | 3 | 9,012 | 3,000 | 300.400% | 6,012 |
| `nature/obstacle_ram.glb` | 1 | 2 | 7,993 | 2,000 | 399.650% | 5,993 |
| `nature/obstacle_peat_bluff.glb` | 1 | 3 | 8,760 | 3,000 | 292.000% | 5,760 |
| `nature/obstacle_plague_cardoon.glb` | 1 | 5 | 10,542 | 5,000 | 210.840% | 5,542 |
| `nature/obstacle_ocotillo.glb` | 1 | 5 | 10,533 | 5,000 | 210.660% | 5,533 |
| `nature/obstacle_thorn_matriarch.glb` | 1 | 7 | 12,529 | 7,000 | 178.986% | 5,529 |
| `nature/obstacle_split_groyne.glb` | 2 | 3 | 11,509 | 6,000 | 191.817% | 5,509 |
| `nature/obstacle_lantern_husks.glb` | 1 | 4 | 9,482 | 4,000 | 237.050% | 5,482 |
| `nature/obstacle_aurochs.glb` | 1 | 2 | 7,417 | 2,000 | 370.850% | 5,417 |
| `nature/obstacle_thorn_brake.glb` | 1 | 3 | 8,256 | 3,000 | 275.200% | 5,256 |
| `nature/obstacle_ammonite_slab.glb` | 1 | 3 | 8,244 | 3,000 | 274.800% | 5,244 |
| `nature/obstacle_tide_stump.glb` | 1 | 3 | 8,206 | 3,000 | 273.533% | 5,206 |
| `scenery/scenery_hummock.glb` | 1 | 2 | 7,200 | 2,000 | 360.000% | 5,200 |
| `nature/obstacle_lichen_wall.glb` | 1 | 3 | 8,128 | 3,000 | 270.933% | 5,128 |
| `nature/obstacle_moss_basin.glb` | 1 | 2 | 7,104 | 2,000 | 355.200% | 5,104 |
| `nature/obstacle_reed_shingle.glb` | 1 | 3 | 8,050 | 3,000 | 268.333% | 5,050 |
| `nature/obstacle_fungal_bloom.glb` | 1 | 2 | 7,035 | 2,000 | 351.750% | 5,035 |
| `nature/obstacle_desert_rose.glb` | 1 | 3 | 8,000 | 3,000 | 266.667% | 5,000 |
| `nature/obstacle_grass_pedestal.glb` | 1 | 3 | 8,000 | 3,000 | 266.667% | 5,000 |
| `nature/obstacle_flag_scrub.glb` | 1 | 3 | 7,999 | 3,000 | 266.633% | 4,999 |
| `nature/obstacle_fossil_scree.glb` | 1 | 3 | 7,999 | 3,000 | 266.633% | 4,999 |
| `nature/rural_kiln_ruin.glb` | 1 | 4 | 8,980 | 4,000 | 224.500% | 4,980 |
| `nature/obstacle_fallen_spruce_crown.glb` | 1 | 2 | 6,855 | 2,000 | 342.750% | 4,855 |
| `nature/obstacle_cross_barrow.glb` | 1 | 5 | 9,821 | 5,000 | 196.420% | 4,821 |
| `nature/obstacle_fan_palm.glb` | 1 | 5 | 9,814 | 5,000 | 196.280% | 4,814 |
| `nature/obstacle_dusk_dial.glb` | 1 | 5 | 9,804 | 5,000 | 196.080% | 4,804 |
| `nature/obstacle_glacial_erratic.glb` | 1 | 4 | 8,721 | 4,000 | 218.025% | 4,721 |
| `nature/obstacle_moraine.glb` | 2 | 3 | 10,686 | 6,000 | 178.100% | 4,686 |
| `nature/obstacle_cotton_hummock.glb` | 1 | 3 | 7,683 | 3,000 | 256.100% | 4,683 |
| `nature/obstacle_funnel_den.glb` | 2 | 4 | 12,632 | 8,000 | 157.900% | 4,632 |
| `nature/obstacle_ashen_fork.glb` | 1 | 9 | 13,040 | 8,500 | 153.412% | 4,540 |
| `nature/obstacle_sea_cobbles.glb` | 1 | 2 | 6,528 | 2,000 | 326.400% | 4,528 |
| `nature/obstacle_varnish_reef.glb` | 1 | 2 | 6,511 | 2,000 | 325.550% | 4,511 |
| `nature/obstacle_watch_fire.glb` | 2 | 5 | 14,331 | 10,000 | 143.310% | 4,331 |
| `nature/obstacle_bound_menhir.glb` | 1 | 6 | 10,315 | 6,000 | 171.917% | 4,315 |
| `nature/rural_warp_loom.glb` | 1 | 4 | 8,222 | 4,000 | 205.550% | 4,222 |
| `nature/obstacle_ram_cairn.glb` | 1 | 4 | 8,182 | 4,000 | 204.550% | 4,182 |
| `nature/obstacle_dead_pales.glb` | 2 | 4 | 12,139 | 8,000 | 151.738% | 4,139 |
| `nature/obstacle_chapel_fall.glb` | 2 | 5 | 14,120 | 10,000 | 141.200% | 4,120 |
| `nature/obstacle_blue_agave.glb` | 1 | 3 | 7,096 | 3,000 | 236.533% | 4,096 |
| `nature/obstacle_broken_rails.glb` | 2 | 4 | 12,017 | 8,000 | 150.213% | 4,017 |
| `nature/obstacle_leaning_graves.glb` | 1 | 4 | 8,000 | 4,000 | 200.000% | 4,000 |
| `nature/obstacle_fossil_timber.glb` | 2 | 3 | 9,998 | 6,000 | 166.633% | 3,998 |
| `nature/obstacle_prickly_pear.glb` | 1 | 4 | 7,998 | 4,000 | 199.950% | 3,998 |
| `nature/obstacle_riven_tor.glb` | 1 | 5 | 8,989 | 5,000 | 179.780% | 3,989 |
| `nature/obstacle_obsidian_scree.glb` | 1 | 1 | 4,968 | 1,000 | 496.800% | 3,968 |
| `nature/obstacle_mourning_cage.glb` | 1 | 7 | 10,888 | 7,000 | 155.543% | 3,888 |
| `nature/obstacle_dry_well.glb` | 1 | 4 | 7,854 | 4,000 | 196.350% | 3,854 |
| `nature/obstacle_pitcher_bog.glb` | 1 | 3 | 6,837 | 3,000 | 227.900% | 3,837 |
| `nature/obstacle_clinker_wreck.glb` | 2 | 3 | 9,756 | 6,000 | 162.600% | 3,756 |
| `nature/obstacle_lancet_pair.glb` | 1 | 7 | 10,716 | 7,000 | 153.086% | 3,716 |
| `nature/obstacle_hollow_elder.glb` | 1 | 2 | 5,700 | 2,000 | 285.000% | 3,700 |
| `nature/obstacle_hart_pyre.glb` | 1 | 7 | 10,695 | 7,000 | 152.786% | 3,695 |
| `nature/obstacle_rose_tracery.glb` | 1 | 6 | 9,663 | 6,000 | 161.050% | 3,663 |
| `nature/obstacle_agate_core.glb` | 1 | 3 | 6,639 | 3,000 | 221.300% | 3,639 |
| `nature/obstacle_saguaro_fork.glb` | 1 | 5 | 8,606 | 5,000 | 172.120% | 3,606 |
| `nature/obstacle_swan_agave.glb` | 1 | 4 | 7,567 | 4,000 | 189.175% | 3,567 |
| `nature/obstacle_yucca_bells.glb` | 1 | 5 | 8,534 | 5,000 | 170.680% | 3,534 |
| `nature/obstacle_capstone.glb` | 1 | 5 | 8,509 | 5,000 | 170.180% | 3,509 |
| `nature/obstacle_riven_tomb.glb` | 1 | 3 | 6,453 | 3,000 | 215.100% | 3,453 |
| `nature/obstacle_copper_cypress.glb` | 2 | 10 | 21,334 | 18,000 | 118.522% | 3,334 |
| `nature/obstacle_antler_mire.glb` | 1 | 3 | 6,224 | 3,000 | 207.467% | 3,224 |
| `nature/obstacle_black_comb.glb` | 2 | 7 | 17,175 | 14,000 | 122.679% | 3,175 |
| `nature/obstacle_rift_circle.glb` | 2 | 6 | 15,171 | 12,000 | 126.425% | 3,171 |
| `nature/obstacle_abandoned_nest.glb` | 1 | 2 | 5,147 | 2,000 | 257.350% | 3,147 |
| `nature/obstacle_date_palm.glb` | 1 | 5 | 8,123 | 5,000 | 162.460% | 3,123 |
| `nature/obstacle_tide_arch.glb` | 2 | 7 | 17,084 | 14,000 | 122.029% | 3,084 |
| `nature/obstacle_pine_cleft.glb` | 1 | 4 | 7,064 | 4,000 | 176.600% | 3,064 |
| `nature/obstacle_chain_spire.glb` | 1 | 8 | 11,039 | 8,000 | 137.988% | 3,039 |
| `nature/obstacle_earth_root_plate.glb` | 1 | 3 | 6,031 | 3,000 | 201.033% | 3,031 |
| `nature/obstacle_graveyard_gate.glb` | 1 | 5 | 7,999 | 5,000 | 159.980% | 2,999 |
| `nature/obstacle_mammoth.glb` | 1 | 3 | 5,897 | 3,000 | 196.567% | 2,897 |
| `nature/obstacle_fungus_raft.glb` | 1 | 3 | 5,804 | 3,000 | 193.467% | 2,804 |
| `nature/obstacle_root_plate.glb` | 2 | 4 | 10,800 | 8,000 | 135.000% | 2,800 |
| `nature/obstacle_eclipse_grave.glb` | 1 | 5 | 7,785 | 5,000 | 155.700% | 2,785 |
| `nature/obstacle_flat_top.glb` | 1 | 7 | 9,743 | 7,000 | 139.186% | 2,743 |
| `nature/obstacle_basalt_stack.glb` | 1 | 6 | 8,693 | 6,000 | 144.883% | 2,693 |
| `nature/obstacle_malachite_vein.glb` | 1 | 3 | 5,640 | 3,000 | 188.000% | 2,640 |
| `nature/obstacle_heather_circle.glb` | 1 | 3 | 5,603 | 3,000 | 186.767% | 2,603 |
| `nature/obstacle_autumn_mound.glb` | 1 | 2 | 4,601 | 2,000 | 230.050% | 2,601 |
| `nature/obstacle_shale_steps.glb` | 2 | 4 | 10,557 | 8,000 | 131.963% | 2,557 |
| `nature/obstacle_scarlet_caps.glb` | 1 | 3 | 5,508 | 3,000 | 183.600% | 2,508 |
| `nature/obstacle_ivy_dolmen.glb` | 1 | 4 | 6,486 | 4,000 | 162.150% | 2,486 |
| `scenery/scenery_talus.glb` | 1 | 2 | 4,480 | 2,000 | 224.000% | 2,480 |
| `nature/obstacle_termite_spire.glb` | 1 | 4 | 6,426 | 4,000 | 160.650% | 2,426 |
| `nature/obstacle_silk_crags.glb` | 2 | 5 | 12,408 | 10,000 | 124.080% | 2,408 |
| `nature/obstacle_toll_ruin.glb` | 1 | 7 | 9,265 | 7,000 | 132.357% | 2,265 |
| `nature/obstacle_gale_cedar.glb` | 1 | 7 | 9,237 | 7,000 | 131.957% | 2,237 |
| `nature/obstacle_wind_arch.glb` | 1 | 4 | 6,167 | 4,000 | 154.175% | 2,167 |
| `nature/obstacle_gypsum_rose.glb` | 1 | 3 | 5,130 | 3,000 | 171.000% | 2,130 |
| `nature/obstacle_leaf_fence.glb` | 1 | 3 | 5,085 | 3,000 | 169.500% | 2,085 |
| `nature/obstacle_basalt_steps.glb` | 1 | 5 | 7,072 | 5,000 | 141.440% | 2,072 |
| `nature/obstacle_snow_tor.glb` | 1 | 4 | 6,040 | 4,000 | 151.000% | 2,040 |
| `nature/obstacle_stranded_wheel.glb` | 1 | 4 | 6,031 | 4,000 | 150.775% | 2,031 |
| `nature/rural_apple_press.glb` | 1 | 5 | 7,025 | 5,000 | 140.500% | 2,025 |
| `nature/obstacle_reed_crescent.glb` | 2 | 4 | 10,000 | 8,000 | 125.000% | 2,000 |
| `nature/obstacle_honeycomb_rock.glb` | 2 | 4 | 9,999 | 8,000 | 124.988% | 1,999 |
| `nature/obstacle_rush_spit.glb` | 2 | 4 | 9,999 | 8,000 | 124.988% | 1,999 |
| `nature/obstacle_root_sail.glb` | 2 | 4 | 9,998 | 8,000 | 124.975% | 1,998 |
| `nature/obstacle_flooded_arch.glb` | 1 | 4 | 5,968 | 4,000 | 149.200% | 1,968 |
| `nature/dryland_fan.glb` | 4 | 1 | 5,928 | 4,000 | 148.200% | 1,928 |
| `nature/obstacle_old_millstone.glb` | 1 | 4 | 5,926 | 4,000 | 148.150% | 1,926 |
| `nature/obstacle_fern_ledge.glb` | 1 | 3 | 4,920 | 3,000 | 164.000% | 1,920 |
| `nature/obstacle_wind_fins.glb` | 2 | 5 | 11,855 | 10,000 | 118.550% | 1,855 |
| `nature/obstacle_caravan_cart.glb` | 1 | 3 | 4,829 | 3,000 | 160.967% | 1,829 |
| `nature/obstacle_hollow_stools.glb` | 2 | 4 | 9,803 | 8,000 | 122.538% | 1,803 |
| `nature/obstacle_curtain_willow.glb` | 1 | 9 | 10,250 | 8,500 | 120.588% | 1,750 |
| `nature/obstacle_hollow_sentinel.glb` | 1 | 3 | 4,742 | 3,000 | 158.067% | 1,742 |
| `nature/obstacle_barnacle_reef.glb` | 1 | 3 | 4,646 | 3,000 | 154.867% | 1,646 |
| `nature/obstacle_mangrove_islet.glb` | 1 | 5 | 6,606 | 5,000 | 132.120% | 1,606 |
| `nature/obstacle_joshua_fork.glb` | 1 | 7 | 8,577 | 7,000 | 122.529% | 1,577 |
| `nature/obstacle_pickerel_marsh.glb` | 2 | 4 | 9,560 | 8,000 | 119.500% | 1,560 |
| `nature/obstacle_chalk_scree.glb` | 1 | 2 | 3,548 | 2,000 | 177.400% | 1,548 |
| `nature/obstacle_bleached_ribs.glb` | 1 | 3 | 4,482 | 3,000 | 149.400% | 1,482 |
| `nature/obstacle_lily_shoal.glb` | 1 | 2 | 3,431 | 2,000 | 171.550% | 1,431 |
| `nature/obstacle_hanging_cache.glb` | 2 | 6 | 13,416 | 12,000 | 111.800% | 1,416 |
| `nature/obstacle_bramble_wall.glb` | 1 | 3 | 4,401 | 3,000 | 146.700% | 1,401 |
| `nature/obstacle_ironstone_spine.glb` | 2 | 4 | 9,399 | 8,000 | 117.488% | 1,399 |
| `nature/obstacle_yellow_flag.glb` | 1 | 3 | 4,376 | 3,000 | 145.867% | 1,376 |
| `nature/obstacle_beaver_dam.glb` | 1 | 2 | 3,336 | 2,000 | 166.800% | 1,336 |
| `nature/obstacle_uprooted_fir.glb` | 1 | 3 | 4,296 | 3,000 | 143.200% | 1,296 |
| `nature/obstacle_branch_tangle.glb` | 1 | 2 | 3,280 | 2,000 | 164.000% | 1,280 |
| `nature/obstacle_amethyst_pocket.glb` | 1 | 3 | 4,262 | 3,000 | 142.067% | 1,262 |
| `nature/rural_skep_shelter.glb` | 2 | 4 | 9,232 | 8,000 | 115.400% | 1,232 |
| `nature/obstacle_soul_font.glb` | 2 | 5 | 11,134 | 10,000 | 111.340% | 1,134 |
| `nature/obstacle_white_snags.glb` | 2 | 7 | 15,028 | 14,000 | 107.343% | 1,028 |
| `nature/obstacle_bog_snag.glb` | 1 | 5 | 6,026 | 5,000 | 120.520% | 1,026 |
| `nature/dryland_melons.glb` | 4 | 1 | 4,932 | 4,000 | 123.300% | 932 |
| `nature/obstacle_strangler_roots.glb` | 1 | 2 | 2,932 | 2,000 | 146.600% | 932 |
| `nature/dryland_wash.glb` | 2 | 1 | 2,901 | 2,000 | 145.050% | 901 |
| `nature/obstacle_basalt_fangs.glb` | 1 | 6 | 6,895 | 6,000 | 114.917% | 895 |
| `nature/obstacle_grounded_skiff.glb` | 1 | 2 | 2,816 | 2,000 | 140.800% | 816 |
| `nature/obstacle_folded_gneiss.glb` | 1 | 3 | 3,798 | 3,000 | 126.600% | 798 |
| `nature/obstacle_ivy_column.glb` | 1 | 3 | 3,720 | 3,000 | 124.000% | 720 |
| `nature/obstacle_fungal_hollow.glb` | 2 | 5 | 10,636 | 10,000 | 106.360% | 636 |
| `nature/obstacle_thorn_relic.glb` | 1 | 4 | 4,592 | 4,000 | 114.800% | 592 |
| `nature/obstacle_tufa_vents.glb` | 1 | 4 | 4,536 | 4,000 | 113.400% | 536 |
| `nature/forsaken_marl.glb` | 1 | 1 | 1,488 | 1,000 | 148.800% | 488 |
| `nature/dryland_salt.glb` | 1 | 1 | 1,484 | 1,000 | 148.400% | 484 |
| `nature/woodlot_nest.glb` | 1 | 1 | 1,469 | 1,000 | 146.900% | 469 |
| `nature/fell_lichen.glb` | 1 | 1 | 1,455 | 1,000 | 145.500% | 455 |
| `nature/obstacle_buried_amphorae.glb` | 1 | 3 | 3,444 | 3,000 | 114.800% | 444 |
| `nature/obstacle_sage_fault.glb` | 2 | 5 | 10,437 | 10,000 | 104.370% | 437 |
| `nature/fell_crowberry.glb` | 1 | 1 | 1,431 | 1,000 | 143.100% | 431 |
| `nature/obstacle_log_jam.glb` | 2 | 2 | 4,424 | 4,000 | 110.600% | 424 |
| `nature/obstacle_niche_wall.glb` | 2 | 6 | 12,400 | 12,000 | 103.333% | 400 |
| `nature/obstacle_crimson_creeper.glb` | 1 | 4 | 4,398 | 4,000 | 109.950% | 398 |
| `nature/cinder_sulfur.glb` | 1 | 1 | 1,391 | 1,000 | 139.100% | 391 |
| `nature/obstacle_ivy_crag.glb` | 1 | 4 | 4,362 | 4,000 | 109.050% | 362 |
| `nature/dryland_qanat.glb` | 1 | 1 | 1,323 | 1,000 | 132.300% | 323 |
| `nature/obstacle_broken_jetty.glb` | 1 | 3 | 3,278 | 3,000 | 109.267% | 278 |
| `nature/delve_ochre.glb` | 2 | 1 | 2,258 | 2,000 | 112.900% | 258 |
| `nature/dryland_gourd.glb` | 1 | 1 | 1,194 | 1,000 | 119.400% | 194 |
| `nature/obstacle_cypress_knees.glb` | 1 | 3 | 3,136 | 3,000 | 104.533% | 136 |
| `nature/cinder_clinker.glb` | 1 | 1 | 1,078 | 1,000 | 107.800% | 78 |
| `nature/obstacle_swamp_arum.glb` | 1 | 4 | 4,072 | 4,000 | 101.800% | 72 |
| `nature/obstacle_birch_fault.glb` | 2 | 7 | 14,052 | 14,000 | 100.371% | 52 |

## Other scenery

| Model | Cells | Layers | LOD0 triangles | Budget | Used | Over by |
|---|---:|---:|---:|---:|---:|---:|
| `scenery/scenery_moraine.glb` | 1 | 2 | 7,280 | 2,000 | 364.000% | 5,280 |
| `scenery/scenery_rock_small_rock.glb` | 1 | 3 | 6,676 | 3,000 | 222.533% | 3,676 |
| `scenery/scenery_river_stones.glb` | 1 | 2 | 4,070 | 2,000 | 203.500% | 2,070 |
| `scenery/scenery_landmark_sootthorn_brake.glb` | 4 | 3 | 13,837 | 12,000 | 115.308% | 1,837 |
| `scenery/scenery_river_sedge.glb` | 1 | 2 | 3,784 | 2,000 | 189.200% | 1,784 |
| `scenery/scenery_landmark_bramble_river_stones.glb` | 1 | 2 | 3,316 | 2,000 | 165.800% | 1,316 |
| `scenery/scenery_glacial_erratic.glb` | 1 | 4 | 5,186 | 4,000 | 129.650% | 1,186 |
| `scenery/scenery_rock_medium_rock.glb` | 2 | 4 | 9,150 | 8,000 | 114.375% | 1,150 |
| `scenery/scenery_landmark_red_winterberries.glb` | 4 | 3 | 12,985 | 12,000 | 108.208% | 985 |

## Living trees

| Model | Cells | Layers | LOD0 triangles | Budget | Used | Over by |
|---|---:|---:|---:|---:|---:|---:|
| `nature/tree_joshua_tree.glb` | 1 | 3 | 7,506 | 3,000 | 250.200% | 4,506 |
| `nature/tree_desert_willow.glb` | 1 | 3 | 6,184 | 3,000 | 206.133% | 3,184 |
| `nature/tree_canary_dragon_tree.glb` | 1 | 4 | 7,088 | 4,000 | 177.200% | 3,088 |
| `nature/tree_banyan.glb` | 1 | 5 | 7,840 | 5,000 | 156.800% | 2,840 |
| `nature/tree_wild_olive.glb` | 1 | 4 | 6,604 | 4,000 | 165.100% | 2,604 |
| `nature/tree_blue_palo_verde.glb` | 1 | 4 | 6,328 | 4,000 | 158.200% | 2,328 |
| `nature/tree_red_mangrove.glb` | 1 | 5 | 7,056 | 5,000 | 141.120% | 2,056 |
| `nature/tree_african_oil_palm.glb` | 1 | 6 | 7,854 | 6,000 | 130.900% | 1,854 |
| `nature/tree_royal_poinciana.glb` | 1 | 5 | 6,636 | 5,000 | 132.720% | 1,636 |
| `nature/tree_mountain_birch.glb` | 1 | 5 | 6,290 | 5,000 | 125.800% | 1,290 |
| `nature/tree_bristlecone_pine.glb` | 1 | 4 | 5,270 | 4,000 | 131.750% | 1,270 |
| `nature/tree_tropical_almond.glb` | 1 | 6 | 7,200 | 6,000 | 120.000% | 1,200 |
| `nature/tree_mango.glb` | 1 | 6 | 7,178 | 6,000 | 119.633% | 1,178 |
| `nature/tree_date_palm.glb` | 1 | 7 | 8,032 | 7,000 | 114.743% | 1,032 |
| `nature/tree_honey_mesquite.glb` | 1 | 5 | 6,028 | 5,000 | 120.560% | 1,028 |
| `nature/tree_swiss_stone_pine.glb` | 1 | 6 | 7,028 | 6,000 | 117.133% | 1,028 |
| `nature/tree_coastal_pandanus.glb` | 1 | 4 | 4,988 | 4,000 | 124.700% | 988 |
| `nature/tree_umbrella_thorn.glb` | 1 | 5 | 5,954 | 5,000 | 119.080% | 954 |
| `nature/tree_blue_jacaranda.glb` | 1 | 6 | 6,872 | 6,000 | 114.533% | 872 |
| `nature/tree_engelmann_spruce.glb` | 1 | 6 | 6,848 | 6,000 | 114.133% | 848 |
| `nature/tree_queensland_bottle_tree.glb` | 1 | 5 | 5,776 | 5,000 | 115.520% | 776 |
| `nature/tree_bald_cypress.glb` | 1 | 9 | 9,100 | 8,500 | 107.059% | 600 |
| `nature/tree_small_leaved_linden.glb` | 1 | 7 | 7,246 | 7,000 | 103.514% | 246 |
| `nature/tree_rowan.glb` | 1 | 5 | 5,212 | 5,000 | 104.240% | 212 |
| `nature/tree_eastern_hemlock.glb` | 1 | 8 | 8,132 | 8,000 | 101.650% | 132 |

## Dead trees

| Model | Cells | Layers | LOD0 triangles | Budget | Used | Over by |
|---|---:|---:|---:|---:|---:|---:|
| `nature/deadtree_dry_thorn.glb` | 1 | 5 | 9,080 | 5,000 | 181.600% | 4,080 |
| `nature/deadtree_windswept_pine.glb` | 1 | 5 | 8,000 | 5,000 | 160.000% | 3,000 |
| `nature/deadtree_gnarled_oak.glb` | 1 | 6 | 7,332 | 6,000 | 122.200% | 1,332 |
| `nature/deadtree_marsh_willow.glb` | 1 | 5 | 6,172 | 5,000 | 123.440% | 1,172 |
| `nature/deadtree_storm_pine.glb` | 1 | 8 | 8,800 | 8,000 | 110.000% | 800 |
| `nature/deadtree_winter_elm.glb` | 1 | 7 | 7,484 | 7,000 | 106.914% | 484 |

## Shrubs

| Model | Cells | Layers | LOD0 triangles | Budget | Used | Over by |
|---|---:|---:|---:|---:|---:|---:|
| `nature/shrub_common_box.glb` | 1 | 2 | 5,096 | 2,000 | 254.800% | 3,096 |
| `nature/shrub_dwarf_birch.glb` | 1 | 2 | 4,704 | 2,000 | 235.200% | 2,704 |
| `nature/shrub_dog_rose.glb` | 1 | 2 | 4,004 | 2,000 | 200.200% | 2,004 |
| `nature/shrub_common_barberry.glb` | 1 | 2 | 3,920 | 2,000 | 196.000% | 1,920 |
| `nature/shrub_red_currant.glb` | 1 | 2 | 3,920 | 2,000 | 196.000% | 1,920 |
| `nature/shrub_scotch_broom.glb` | 1 | 3 | 4,704 | 3,000 | 156.800% | 1,704 |
| `nature/shrub_downy_willow.glb` | 1 | 2 | 3,528 | 2,000 | 176.400% | 1,528 |
| `nature/shrub_mountain_pine.glb` | 1 | 3 | 3,920 | 3,000 | 130.667% | 920 |

## Pickups

| Model | Cells | Layers | LOD0 triangles | Budget | Used | Over by |
|---|---:|---:|---:|---:|---:|---:|
| `objects/object_pile_gold.glb` | 1 | 2 | 10,128 | 3,000 | 337.600% | 7,128 |
| `objects/object_chest.glb` | 1 | 3 | 10,622 | 4,500 | 236.044% | 6,122 |
| `objects/object_loot_corpse.glb` | 1 | 1 | 6,530 | 1,500 | 435.333% | 5,030 |
| `objects/object_pile_lumber.glb` | 1 | 2 | 5,880 | 3,000 | 196.000% | 2,880 |
| `objects/object_loot_mages-chest.glb` | 1 | 3 | 4,529 | 4,500 | 100.644% | 29 |
