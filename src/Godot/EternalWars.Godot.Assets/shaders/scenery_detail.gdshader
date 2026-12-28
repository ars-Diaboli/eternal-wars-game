// Static scenery with seasonal finishes and native mip sampling.
shader_type spatial;
render_mode cull_disabled, depth_draw_opaque;

// Model-local surface bindings from ObjectMaterials.Accent. The vertex paint
// separates glass from ivory and leaf faces from earth within a single slot.
#define OBJECT_ACCENTS
uniform int object_accent : hint_enum("None", "Black eye", "Blue eye", "Green eye", "Red eye", "Leaves", "Stone", "Cloth", "Armour") = 0;

// Return the fraction of snow retained on the detail. A ground-level inlay
// otherwise receives both the model's snow cap and the foundation drift.
float apply_object_accent(vec3 paint, inout vec3 base, inout vec3 light, inout float matte) {
	if (object_accent <= 4) {
		bool glass;
		vec3 tint;
		if (object_accent == 1) {
			glass = paint.b > paint.r * 1.17 && paint.b > paint.g * 1.2 && paint.g < 0.095;
			tint = vec3(0.01, 0.006, 0.02);
		} else if (object_accent == 2) {
			glass = paint.b > paint.r * 2.5 && paint.b > paint.g * 1.65;
			tint = vec3(0.025, 0.185, 0.88);
		} else if (object_accent == 3) {
			glass = paint.g > paint.r * 2.0 && paint.g > paint.b * 2.0;
			tint = vec3(0.02, 0.58, 0.135);
		} else {
			glass = paint.r > paint.g * 3.0 && paint.r > paint.b * 3.0;
			tint = vec3(0.93, 0.065, 0.022);
		}
		if (glass) {
			base = base * 0.45 + tint * 0.78;
			light += tint * 0.155;
			matte = 0.29;
			return 0.04;
		} else if (paint.r > 0.34 && paint.g > 0.24 && paint.b > 0.18) {
			base = mix(base, paint, 0.46);
			return 0.30;
		}
	} else if (object_accent == 5) {
		if (paint.g > paint.r * 1.04 && paint.g > paint.b) {
			base *= vec3(1.09, 1.52, 1.63);
			light += vec3(0.012, 0.036, 0.014) * smoothstep(0.03, 0.18, paint.g);
		}
	} else if (object_accent == 6) {
		base *= vec3(1.44, 1.35, 1.15);
	} else if (object_accent == 7) {
		if (paint.g > paint.r * 0.65) {
			base = base * vec3(1.18, 1.35, 1.8) + vec3(0.095, 0.162, 0.209);
		}
		return 0.12;
	} else if (object_accent == 8) {
		base *= 1.8;
		light += vec3(0.114, 0.129, 0.15);
		matte *= 0.68;
		return 0.06;
	}
	return 1.0;
}

// Match the imported standard materials. Anisotropy changes which needles survive
// the alpha cut.
#define MODEL_FILTER filter_linear_mipmap
#define MODEL_EMISSION
#include "foliage_surface.gdshaderinc"

void vertex() {
	float h = clamp((VERTEX.y - sway_base) / max(sway_height, 0.001), 0.0, 1.0);
	if (snow_covered || winter_batch || region_finish != 0) {
		snow_position = VERTEX / max(sway_height, 0.001);
		exposure = h;
	}
	VERTEX = fit_furrow(VERTEX, MODEL_MATRIX);
	UV = UV * uv_scale.xy + uv_offset.xy;
}
