shader_type spatial;
render_mode unshaded, blend_premul_alpha, cull_disabled, depth_draw_never, shadows_disabled, fog_disabled;
// Unity's Arena/VFX/Ring: a ring, disc or sector drawn from the UVs of a flat mesh.

#include "Common.gdshaderinc"

uniform vec4 base_color = vec4(1.0);
uniform vec4 edge_color = vec4(1.0);
uniform float radius : hint_range(0.0, 1.0) = 0.9;
uniform float thickness : hint_range(0.0, 1.0) = 0.12;
uniform float feather : hint_range(0.001, 0.5) = 0.05;
uniform float fill : hint_range(0.0, 1.0) = 0.0;
uniform float sector_angle : hint_range(0.0, 360.0) = 360.0;
uniform float sector_rotation : hint_range(-360.0, 360.0) = 0.0;
uniform float sector_feather : hint_range(0.01, 90.0) = 6.0;
uniform bool soft_fade_on = false;
uniform float soft_fade_distance = 0.6;
uniform sampler2D depth_texture : hint_depth_texture, repeat_disable, filter_nearest;

// smoothstep() is undefined when its edges are in descending order, which Unity's shaders rely on.
float fall(float from, float to, float x) {
	return 1.0 - smoothstep(to, from, x);
}

void fragment() {
	vec2 centered = unity_uv(UV) - 0.5;
	float distance_to_center = length(centered) * 2.0;

	float half_thickness = thickness * 0.5;
	float ring_mask = fall(half_thickness + feather, half_thickness, abs(distance_to_center - radius));
	float disc_mask = fall(radius + feather, radius, distance_to_center);
	float shape_mask = mix(ring_mask, disc_mask, fill);

	float angle = degrees(atan(centered.y, centered.x));
	float x = angle - sector_rotation + 540.0;
	float delta = abs(x - 360.0 * trunc(x / 360.0) - 180.0);
	float half_sector = sector_angle * 0.5;
	float sector_mask = sector_angle >= 360.0 ? 1.0 : fall(half_sector, half_sector - sector_feather, delta);

	float edge_blend = clamp(abs(distance_to_center - radius) / max(half_thickness + feather, 1e-4), 0.0, 1.0);
	vec4 color = mix(base_color, edge_color, edge_blend) * COLOR;
	color.a *= shape_mask * sector_mask;
	if (soft_fade_on) {
		color.a *= soft_fade(depth_texture, SCREEN_UV, INV_PROJECTION_MATRIX, VERTEX.z, soft_fade_distance);
	}
	ALBEDO = color.rgb * color.a;
	ALPHA = coverage(color.a);
}
