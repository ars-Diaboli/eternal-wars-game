shader_type spatial;

// Compile out the unused sampling path on each preset.
const bool cheap_ground = false;
#include "terrain_splat.gdshaderinc"
