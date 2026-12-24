shader_type spatial;
render_mode unshaded, blend_premul_alpha, cull_disabled, depth_draw_never, shadows_disabled, fog_disabled;
// Unity's Arena/VFX/Beam: a tube with scrolling noise; u runs along it.

#include "Common.gdshaderinc"

uniform sampler2D base_map : repeat_enable, filter_linear_mipmap;
uniform vec4 base_map_st = vec4(1.0, 1.0, 0.0, 0.0);
uniform vec4 base_color = vec4(1.0);
uniform vec4 core_color = vec4(1.0);
uniform vec4 scroll_speed = vec4(-2.0, 0.0, 0.0, 0.0);
uniform float core_width : hint_range(0.0, 1.0) = 0.35;
uniform float edge_feather : hint_range(0.001, 1.0) = 0.3;
uniform float head_fade : hint_range(0.0, 0.5) = 0.05;
uniform float tail_fade : hint_range(0.0, 0.5) = 0.15;
uniform float pulse_position : hint_range(-0.5, 1.5) = -0.5;
uniform float pulse_width : hint_range(0.001, 0.5) = 0.08;
uniform float pulse_strength = 2.0;
uniform float noise_strength : hint_range(0.0, 1.0) = 0.6;
uniform float erosion : hint_range(0.0, 1.0) = 0.45;

float fall(float from, float to, float x) {
	return 1.0 - smoothstep(to, from, x);
}

void fragment() {
	vec2 uv = unity_uv(UV);
	float noise = texture(base_map, texture_uv(uv * base_map_st.xy + base_map_st.zw + scroll_speed.xy * TIME)).r;
	float grain = mix(1.0 - noise_strength, 1.0, noise);

	float across = 1.0 - abs(dot(normalize(NORMAL), VIEW));
	float core_mask = fall(core_width + edge_feather, core_width, across);
	float erode = smoothstep(erosion - 0.12, erosion + 0.12, noise - across * 0.35);
	float body_mask = max(fall(1.0, 1.0 - edge_feather, across) * erode, core_mask);

	float along = uv.x;
	float head_mask = head_fade > 0.0 ? smoothstep(0.0, head_fade, along) : 1.0;
	float tail_mask = tail_fade > 0.0 ? fall(1.0, 1.0 - tail_fade, along) : 1.0;
	float pulse = fall(pulse_width, 0.0, abs(along - pulse_position)) * pulse_strength;

	vec4 color = mix(base_color, core_color, core_mask);
	color += core_color * pulse;
	color *= COLOR;
	color.a *= body_mask * head_mask * tail_mask;
	color.rgb *= grain;
	ALBEDO = color.rgb * color.a;
	ALPHA = coverage(color.a);
}
