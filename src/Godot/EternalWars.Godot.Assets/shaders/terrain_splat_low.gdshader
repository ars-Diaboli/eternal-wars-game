shader_type spatial;

// Compile out the unused sampling path on each preset.
const bool cheap_ground = true;
#include "terrain_splat.gdshaderinc"
