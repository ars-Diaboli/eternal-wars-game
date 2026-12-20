#ifndef MODEL_FILTER
#define MODEL_FILTER filter_linear_mipmap_anisotropic
#endif
uniform vec4 albedo : source_color = vec4(1.0);
uniform sampler2D albedo_texture : source_color, MODEL_FILTER, repeat_enable, hint_default_white;
#include "model_mip.gdshaderinc"
uniform bool use_vertex_colour = false;
uniform float alpha_scissor = 0.0; // 0: opaque
uniform vec3 uv_scale = vec3(1.0, 1.0, 1.0);
uniform vec3 uv_offset = vec3(0.0);
uniform bool cull_backfaces = false;
uniform bool cull_frontfaces = false;
