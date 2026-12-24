shader_type spatial;
render_mode unshaded, blend_premul_alpha, cull_disabled, depth_draw_never, shadows_disabled, fog_disabled;
// Unity's Arena/VFX/Surface: a round pool of flowing lava or light.

#include "Common.gdshaderinc"

uniform vec4 hot_color = vec4(1.0, 0.5, 0.1, 1.0);
uniform vec4 crust_color = vec4(0.15, 0.05, 0.03, 1.0);
uniform vec4 ripple_color = vec4(1.0, 0.9, 0.6, 1.0);
uniform sampler2D noise_map : hint_default_black, repeat_enable, filter_linear_mipmap;
uniform float noise_scale = 2.0;
uniform float flow_speed = 0.05;
uniform float crust : hint_range(0.0, 1.0) = 0.5;
uniform float crust_softness : hint_range(0.01, 0.5) = 0.15;
uniform float radius : hint_range(0.0, 1.0) = 0.9;
uniform float feather : hint_range(0.001, 0.5) = 0.1;
uniform float ripple_frequency = 18.0;
uniform float ripple_speed = 3.0;
uniform float ripple_strength : hint_range(0.0, 2.0) = 0.4;
uniform float alpha : hint_range(0.0, 1.0) = 1.0;
uniform float wobble : hint_range(0.0, 1.0) = 0.0;
uniform bool soft_fade_on = true;
uniform float soft_fade_distance = 0.06;
uniform sampler2D depth_texture : hint_depth_texture, repeat_disable, filter_nearest;

void fragment() {
	vec2 uv = unity_uv(UV);
	vec2 centered = uv - 0.5;
	float angle = atan(centered.y, centered.x);
	float edge = 1.0 + wobble * (0.5 * sin(angle * 3.0 + 1.3) + 0.3 * sin(angle * 5.0 + 0.4) + 0.2 * sin(angle * 7.0 + 2.1));
	float distance_to_center = length(centered) * 2.0 * edge;

	vec2 flow_a = uv * noise_scale + vec2(TIME * flow_speed, TIME * flow_speed * 0.6);
	vec2 flow_b = uv * noise_scale * 1.7 - vec2(TIME * flow_speed * 0.8, -TIME * flow_speed * 0.5);
	float noise = texture(noise_map, texture_uv(flow_a)).r * 0.6 + texture(noise_map, texture_uv(flow_b)).r * 0.4;
	float heat = smoothstep(crust - crust_softness, crust + crust_softness, noise);

	float ripple = sin(distance_to_center * ripple_frequency - TIME * ripple_speed + noise * 2.0) * 0.5 + 0.5;
	ripple = pow(ripple, 6.0) * ripple_strength * clamp(1.0 - distance_to_center, 0.0, 1.0);
	float disc = 1.0 - smoothstep(radius - feather, radius + feather, distance_to_center);

	vec4 color = mix(crust_color, hot_color, heat);
	color.rgb += ripple_color.rgb * ripple;
	color.a *= disc * alpha;
	if (soft_fade_on) {
		color.a *= soft_fade(depth_texture, SCREEN_UV, INV_PROJECTION_MATRIX, VERTEX.z, soft_fade_distance);
	}
	ALBEDO = color.rgb * color.a;
	ALPHA = coverage(color.a);
}
