// The plot GLBs carry linear vertex paint, face-projected UVs and baked light under
// windows. Keep the stone courses in those local UVs as the building rises or turns.
shader_type spatial;

uniform sampler2D paint : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D relief : hint_normal, filter_linear_mipmap, repeat_enable;
uniform sampler2D orm : filter_linear_mipmap, repeat_enable;
uniform bool timber;
uniform bool alloy;
uniform bool damp;
uniform float courses;

varying float elevation;
varying float up;

void vertex() {
    elevation = VERTEX.y;
    up = NORMAL.y;
}

float block_tone(vec2 p) {
    vec3 n = fract(p.xyx * vec3(.1031, .1030, .0973));
    n += dot(n, n.yzx + 33.33);
    return fract((n.x + n.y) * n.z);
}

void fragment() {
    vec3 tint = texture(paint, UV).rgb;
    vec3 grain = texture(orm, UV).rgb;
    vec3 bump = texture(relief, UV).rgb;
    // A broad wash cuts across several courses. Water sits in the lower joints
    // and leaves dark vertical trails at the base of walls and timber piers.
    float runoff = texture(orm, UV * vec2(.52, .16) + vec2(.32, .47)).g;
    float foot = 1.0 - smoothstep(.02, 1.12, elevation + .51 * (runoff - .7));
    float shelter = 1.0 - smoothstep(-.88, -.06, up);
    float cavity = 0.0;
    float variation = 1.0;
    vec2 bevel = vec2(0.0);
    if (!alloy) {
        vec2 cell = UV * (timber ? vec2(.74, 13.0) : vec2(3.55, 7.5));
        // Filter in unbroken coordinates before shifting alternate rows.
        vec2 pixel = fwidth(cell);
        float face = timber ? .66 : courses * (1.0 - smoothstep(.10, .45, abs(up)));
        float resolved = face * (1.0 - smoothstep(.20, .58, max(pixel.x, pixel.y)));
        cell += (grain.g - .7) * (timber ? .021 : .064);
        float row = floor(cell.y);
        float shift = block_tone(vec2(row, 4.0));
        cell.x += .5 * mod(row, 2.0) + .42 * shift;
        vec2 local = fract(cell) - .5;
        vec2 width = vec2(.026, .048) + .52 * min(pixel, vec2(.4));
        vec2 lip = 1.0 - smoothstep(vec2(0.0), width, .5 - abs(local));
        lip *= vec2(.026, .048) / width;
        cavity = max(lip.x, lip.y) * resolved;
        bevel = lip * sign(local) * resolved;
        variation += .21 * (block_tone(floor(cell)) - .5) * resolved;
    }
    float stain = foot * (damp ? .33 : .20);
    float dry = 1.0 - (damp ? .16 : .08) * (1.0 - grain.g);
    vec3 surface = COLOR.rgb * tint * variation * dry;
    ALBEDO = surface * (1.0 - stain) * (1.0 - .41 * cavity);
    AO = grain.r * (1.0 - .39 * shelter) * (1.0 - .48 * cavity) * (1.0 - .22 * foot);
    AO_LIGHT_AFFECT = .37;
    METALLIC = alloy ? .69 * grain.b : .01;
    ROUGHNESS = alloy ? .26 + .24 * grain.g
        : clamp(.36 + .56 * grain.g + .13 * cavity - stain * .69, .31, .96);
    NORMAL_MAP = vec3(clamp(bump.rg + bevel * .22, vec2(.06), vec2(.94)), bump.b);
    NORMAL_MAP_DEPTH = alloy ? .31 : (timber ? .46 : .68);
}
