// The crossing occupies the same plane as the banks, below the tactical overlays.
shader_type spatial;
uniform bool bridge;
uniform bool inferno;
uniform bool prism;
uniform bool haven;
uniform bool sylvan;
uniform bool academy;
uniform bool necropolis;
uniform bool dungeon;
uniform bool stronghold;
uniform bool bestiary;
uniform vec4 water_tint : source_color;
uniform vec4 timber : source_color;
uniform sampler2D noise_field : filter_linear, repeat_enable;
varying vec2 point;

void vertex() {
    point = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xz;
}

void fragment() {
    vec2 edge = min(UV, 1.0 - UV);
    float grain = texture(noise_field, point * vec2(0.13, 0.035)).r;
    if (bridge) {
        float plank = fract(UV.x * 9.0);
        float bevel = smoothstep(0.0, 0.16, min(plank, 1.0 - plank));
        vec3 wood = mix(vec3(0.39, 0.17, 0.060), timber.rgb, 0.48) * (0.50 + 0.62*grain) * (0.38 + 0.62*bevel);
        float rail = 1.0 - smoothstep(0.045, 0.060, edge.y);
        float strap = 1.0 - smoothstep(0.012, 0.026, abs(edge.y - 0.115));
        float stud = 1.0 - smoothstep(0.009, 0.024,
            length(vec2((plank - 0.5) / 9.0, (edge.y - 0.115) * 2.0)));
        float wheels = 1.0 - smoothstep(0.0, 0.085, abs(edge.y - 0.285));
        wood *= 1.18 - 0.37 * wheels + 0.23 * grain;
        vec3 brace = vec3(0.065, 0.043, 0.032);
        if (academy || dungeon || necropolis || inferno) {
            // Riveted lifting plates. Patinated bronze, silver or bone edges
            // continue the facing of the gate across the moat.
            float plate = fract(UV.x * 4.0);
            float joint = smoothstep(0.0,0.090,min(plate,1.0 - plate));
            vec3 deck = academy ? vec3(0.38,0.38,0.32) : vec3(0.095,0.088,0.096);
            if (inferno) deck *= vec3(1.40,0.81,0.61);
            if (dungeon) deck *= vec3(1.18,0.95,1.53);
            brace = academy ? vec3(0.057,0.154,0.139) : mix(timber.rgb, vec3(0.35), 0.42);
            wood = deck * (0.32 + 0.72 * joint) * (0.76 + 0.61 * grain - 0.45 * wheels);
        } else if (sylvan || bestiary || stronghold) {
            wood *= sylvan ? vec3(0.79,1.0,0.77) : vec3(1.16,0.98,0.79);
            if (bestiary) wood *= 0.54 + 0.38 * grain;
            brace = mix(wood,vec3(0.048,0.041,0.018),0.72);
        }
        ALBEDO = mix(wood, brace, max(rail, strap)) + vec3(0.52,0.40,0.22)*stud;
        ROUGHNESS = 0.84;
    } else {
        vec2 drift = vec2(0.0, TIME * 0.25);
        float ripples = texture(noise_field, (point*vec2(12.0, 28.0) + drift)/256.0).r;
        float bank = min(edge.x, edge.y * 5.0) + (grain - 0.5)*0.024;
        vec3 water = mix(vec3(0.008,0.060,0.075), vec3(0.045,0.26,0.245), ripples);
        water = mix(water, water_tint.rgb * (0.45 + ripples*0.88), 0.67);
        vec3 glow = vec3(0.0);
        if (haven) {
            // Reflected slate and a damp wall foot. The current lightens towards the open bank.
            float shadow = smoothstep(0.31, 0.95, UV.x + (ripples - 0.5) * 0.18);
            water *= vec3(0.79, 1.24, 1.32) * (1.16 - 0.69 * shadow);
            float glint = smoothstep(0.81, 0.97, ripples) * (1.0 - shadow);
            water += vec3(0.15,0.22,0.24) * glint;
        }
        if (inferno) {
            float flow = texture(noise_field, (point*vec2(4.0, 2.7) + drift)/256.0).r;
            float core = smoothstep(0.10, 0.36, bank + (flow - 0.5)*0.27);
            float heat = core * smoothstep(0.10, 0.88, 0.82*flow + 0.18*ripples);
            water = mix(vec3(0.066,0.016,0.010), vec3(0.65,0.088,0.008), core);
            glow = vec3(0.92,0.145,0.008)*heat;
            float crust = smoothstep(0.26,0.71,flow + 0.27 * ripples - 0.86 * bank);
            water = mix(water, vec3(0.048,0.019,0.013), crust);
            glow *= 1.0 - 0.93 * crust;
        } else if (prism) {
            float pulse = 0.5 + 0.5*sin(point.x*29.0 + point.y*6.0 + TIME*1.35 + ripples);
            glow = mix(vec3(0.025,0.22,0.25),vec3(0.24,0.045,0.55),pulse);
        } else if (sylvan || academy || necropolis || dungeon || stronghold || bestiary) {
            float current = texture(noise_field, (point*vec2(4.0,2.4) + drift)/256.0).r;
            float shadow = smoothstep(0.32,0.91,UV.x + 0.16 * (current - 0.5));
            float fleck = smoothstep(0.69,0.94,ripples) * (1.0 - shadow);
            if (bestiary || sylvan) {
                float algae = smoothstep(0.51,0.74,current + (0.32 - bank) * 0.86);
                water = mix(water,vec3(0.143,0.182,0.039),algae * (bestiary ? 0.95 : 0.50));
                water += vec3(0.11,0.20,0.15) * fleck;
            } else if (stronghold) {
                water = mix(water,vec3(0.18,0.093,0.031),0.45 + 0.43 * current);
            } else if (academy) {
                water += vec3(0.19,0.34,0.38) * (fleck + 0.18 * current);
            } else if (necropolis || dungeon) {
                water *= 0.38;
                glow = (necropolis ? vec3(0.013,0.15,0.14) : vec3(0.083,0.022,0.137))
                     * smoothstep(0.46,0.88,current) * (0.36 + ripples);
            }
            water *= 1.12 - 0.61 * shadow;
        }
        EMISSION = glow * smoothstep(0.07,0.12,bank);
        float foam = 1.0 - smoothstep(0.0, 0.062, abs(bank - 0.16 + 0.062 * (ripples - 0.5)));
        water += (inferno ? vec3(0.13,0.035,0.0) : vec3(0.24,0.31,0.28)) * foam * grain;
        float mortar = smoothstep(0.0,0.09,abs(fract(point.y*2.7 + 0.3*UV.x) - 0.5));
        vec3 lip = mix(vec3(0.25,0.23,0.20), timber.rgb, 0.26) * (0.55 + grain) * (0.55 + 0.45*mortar);
        lip *= 1.0 - smoothstep(0.045,0.105,bank);
        ALBEDO = mix(lip, water, smoothstep(0.087, 0.136, bank));
        ROUGHNESS = 0.41;
    }
}
