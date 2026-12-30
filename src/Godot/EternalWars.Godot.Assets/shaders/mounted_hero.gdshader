// The rider, mount and double-sided pennant share one skinned surface.
shader_type spatial;
render_mode cull_disabled;

instance uniform vec3 side_colour;
instance uniform bool selected = false;
uniform sampler2D grain : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D relief : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;

void fragment() {
    // hero_export.py stores the finish in UV and the matching grain and normal strip in UV2.
    int finish = int(round(UV.x));
    bool metal = finish == 1 || finish == 5 || finish == 13;
    bool light = finish == 2;
    bool team = finish == 3;
    bool fur = finish == 4;
    bool skin = finish == 10;
    bool lock = fur && floor(UV2.x * 32.) == 26.;
    float thread = texture(grain, UV2).r;
    // Vertex paint is linear. Divide out the workshop pennant's #1a3992 blue
    // to preserve its fold shadows and sewn edges. The charge is neutral cloth.
    ALBEDO = team ? side_colour * (COLOR.b / .28744) : COLOR.rgb * thread;
    NORMAL = FRONT_FACING ? NORMAL : -NORMAL;
    NORMAL_MAP = texture(relief, UV2).rgb;
    METALLIC = metal ? (finish == 5 ? .39 : .71) : 0.;
    ROUGHNESS = metal ? clamp(.44 + .24 * (.77 - thread), .33, .62)
                      : (skin || finish == 7 ? .57 : (fur ? .62 : .84));
    SPECULAR = lock ? .08 : metal ? .29 : skin ? .19 : fur ? .16 : .08;

    // Match the guard shader's soft fill at travel scale, including the dark side of a cloak.
    float travel = smoothstep(.007, .019, min(length(dFdx(VERTEX)), length(dFdy(VERTEX))));
    float rim = pow(1. - clamp(dot(NORMAL, VIEW), 0., 1.), 3.);
    float fill = mix(.065, .48, travel) + (selected ? .22 : 0.);
    EMISSION = ALBEDO * (light ? 1.05 : team ? .82 : fill);
    EMISSION += rim * (metal ? .196 : fur ? .116 : .051) * (.054 + ALBEDO);
    if (skin) {
        BACKLIGHT = ALBEDO * vec3(.16, .073, .047);
    }
}
