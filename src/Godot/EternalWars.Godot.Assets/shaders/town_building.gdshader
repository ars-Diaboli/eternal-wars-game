// The plot GLBs carry linear vertex paint, face-projected UVs and baked light under
// windows. Keep the stone courses in those local UVs as the building rises or turns.
shader_type spatial;

uniform sampler2D paint : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D relief : hint_normal, filter_linear_mipmap, repeat_enable;
uniform sampler2D orm : filter_linear_mipmap, repeat_enable;
uniform bool timber;
uniform bool alloy;
uniform bool damp;
uniform bool miniature = false;
uniform vec3 weathering = vec3(0.0);
uniform float courses;
uniform vec4 deposit : source_color;

varying vec3 site;
varying vec3 facing;

void vertex() {
    site = VERTEX;
    facing = NORMAL;
}

float block_tone(vec2 p) {
    vec3 n = fract(p.xyx * vec3(.1031, .1030, .0973));
    n += dot(n, n.yzx + 33.33);
    return fract((n.x + n.y) * n.z);
}

void fragment() {
    // At map scale keep a few broad grain bands and stone veins per facade.
    // The map's private mip chains filter the fine scratches between them.
    vec2 sample_uv = miniature ? UV * (timber ? vec2(.63, .42) : vec2(.58)) : UV;
    vec3 tint = texture(paint, sample_uv).rgb;
    vec3 grain = texture(orm, sample_uv).rgb;
    vec3 bump = texture(relief, sample_uv).rgb;
    // Break the quarry repeat with a second layer of runoff, anchored in local
    // space so the staining wraps towers and follows construction and zoom.
    float up = facing.y;
    vec2 wash_uv = site.xz * .19 + site.y * vec2(.021, -.037);
    vec3 wash = texture(orm, wash_uv + vec2(.32, .47)).rgb;
    float runoff = smoothstep(.72, .98, wash.g);
    float foot = 1.0 - smoothstep(.02, 1.28, site.y + .68 * (runoff - .5));
    float shelter = 1.0 - smoothstep(-.88, -.06, up);
    float cavity = 0.0;
    float variation = 1.0 + .19 * (runoff - .55);
    vec2 bevel = vec2(0.0);
    if (!alloy) {
        // The shared timber paint has no mip chain. Blend unresolved fibres
        // towards their linear mean and retain the larger cuts between planks.
        if (timber && !miniature) {
            vec2 texels = fwidth(UV) * vec2(textureSize(paint, 0));
            float fibres = 1.0 - smoothstep(1.0, 7.0, max(texels.x * .4, texels.y));
            tint = mix(vec3(.561, .525, .480), tint, fibres);
        }

        // Laid slates follow the pitch of each roof. Use height for the rows,
        // even on steep turrets whose adjacent facets use different UV axes.
        float roof = timber ? 0.0 : smoothstep(.21, .46, up) * (1.0 - smoothstep(.81, .97, up));
        vec2 ridge = vec2(facing.z, -facing.x) / max(.1, length(facing.xz));
        vec2 slates = vec2(dot(site.xz, ridge) * 1.81, -site.y * 2.74);
        vec2 cell = roof > .0 ? slates : UV * (timber ? vec2(.85, 11.5) : vec2(3.55, 7.5));
        if (miniature) {
            // Stagger the overlapping courses on the model itself. Keep vertical
            // mortar level around corners even on a foreshortened facade.
            cell *= roof > .0 ? vec2(.64, .70) : vec2(.69, .60);
        }
        // Differentiate continuous coordinates before offsetting successive rows.
        vec2 pixel = fwidth(cell);
        float wall = courses * (1.0 - smoothstep(.085, .21, abs(up)));
        float face = timber ? .74 : max(wall, roof);
        float resolved = face * (1.0 - smoothstep(.17, .50, max(pixel.x, pixel.y)));
        cell += (grain.g - .87) * (timber ? .028 : .11);
        float row = floor(cell.y);
        float shift = block_tone(vec2(row, 4.0));
        cell.x *= 1.0 + (shift - .5) * (timber ? .33 : .18);
        cell.x += .5 * mod(row, 2.0) + .44 * shift;
        vec2 local = fract(cell) - .5;
        vec2 joint = timber ? vec2(.013, .045) : vec2(.035, .064);
        vec2 width = joint + .52 * min(pixel, vec2(.4));
        vec2 lip = 1.0 - smoothstep(vec2(0.0), width, .5 - abs(local));
        lip *= joint / width;
        cavity = max(lip.x, lip.y) * resolved;
        bevel = lip * sign(local) * vec2(1.0, -1.0) * resolved;
        float cut = block_tone(floor(cell));
        // Shadow the head of the slate beneath the overhang of the row above.
        variation += (.32 * (cut - .5) + roof * (.27 * local.y - .06)) * resolved;
        tint *= 1.0 + vec3(.12, .03, -.08) * (cut - .5) * resolved;
        if (miniature) {
            // The lip overhangs the course beneath. The lower edge catches
            // light, while the top sits in the previous row's shadow.
            float lap = smoothstep(.24, .47, local.y) - smoothstep(.11, .45, -local.y);
            variation += (.18 * (cut - .5) + .19 * lap * roof) * resolved;
            bevel.y += .30 * roof * resolved * lap;
        }
    }

    // Dust, snow or moss settles on ledges and accumulates around damp plinths.
    float ledge = smoothstep(.35, .97, up + .38 * (runoff - .5));
    float cover = deposit.a * max(ledge, .48 * foot + .23 * cavity) * (.4 + .6 * runoff);
    // Keep baked shadow recesses dark, including underneath snow-covered eaves.
    cover *= smoothstep(.001, .055, max(COLOR.r, max(COLOR.g, COLOR.b)));
    float wet = clamp(.68 * foot + .32 * cavity + (damp ? .46 : .12) * (1.0 - runoff), .0, 1.0);
    vec3 surface = COLOR.rgb * tint * variation;
    surface = mix(surface, deposit.rgb * (.42 + .58 * tint), cover * (alloy ? .26 : 1.0));
    ALBEDO = surface * (1.0 - wet * (damp ? .38 : .25)) * (1.0 - .45 * cavity);
    AO = grain.r * (1.0 - .42 * shelter) * (1.0 - .51 * cavity) * (1.0 - .24 * foot);
    AO_LIGHT_AFFECT = .39;

    // Keep burnished metal on exposed trim and a rough, diffuse oxide in pits.
    float oxide = smoothstep(.04, .20, 1.0 - grain.r + .55 * (1.0 - wash.r) + .075 * wet);
    METALLIC = alloy ? (.78 - .53 * oxide) * grain.b : .01;
    ROUGHNESS = alloy ? .30 + .16 * grain.g + .23 * oxide
        : clamp((timber ? .23 : .34) + .57 * grain.g + .13 * cavity + .21 * cover - .24 * wet, .31, .96);
    NORMAL_MAP = vec3(clamp(bump.rg + bevel * .27, vec2(.06), vec2(.94)), bump.b);
    NORMAL_MAP_DEPTH = alloy ? .31 : (timber ? .43 : .73);
    if (miniature) {
        // Keep the sunlit faces distinct from stained recesses at travel zoom.
        float exposed = smoothstep(-.2, .8, up) * (1.0 - shelter);
        float polish = (1.0 - oxide) * (1.0 - cavity);
        ALBEDO *= 1.08 + .17 * exposed + .26 * (runoff - .5);
        ALBEDO *= vec3(1.0) + vec3(.042, .015, -.035) * (2.0 * exposed - 1.0);
        // A pale worn edge on upward faces separates stepped rooflines from
        // one another. Keep the recesses and the shadow under each eave dark.
        float wear = (.34 + .66 * exposed) * (1.0 - shelter) * (1.0 - wet * .68) * (1.0 - cavity);
        ALBEDO += weathering * sqrt(max(ALBEDO, vec3(0.0))) * wear;
        ROUGHNESS = alloy ? mix(.62, .26, polish)
            : clamp(ROUGHNESS - .11 * exposed - .09 * (runoff - .5), .36, .94);
        NORMAL_MAP_DEPTH = alloy ? .42 : (timber ? .70 : .97);
    }
}
