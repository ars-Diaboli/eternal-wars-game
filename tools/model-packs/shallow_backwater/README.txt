SHALLOW BACKWATER  /  Eight static obstacles for Godot 4
Copy shallow_backwater into your project and instance the GLBs.
Place the local origin at your water surface. Y is up, one unit is one metre.
Roots, stems, stones and timber extend below Y=0. The water in the previews
is for display only. Each mesh includes colour, normal and roughness maps.
No collision bodies, navigation meshes, water, terrain or custom LODs.
Mark cells as blocked in the movement grid. In grid_footprints.json use
blocked_xz_m for a suggested local polygon spanning the solid cluster.
bounds_xz_m also includes overhanging foliage, lily pads and scattered stones.
Transform to world space before mapping to tiles. Block the arch as one obstacle.
The CSV separates the visible height and maximum depth below the waterline.
The individually framed previews use camera elevations of 48 and 14 degrees.
