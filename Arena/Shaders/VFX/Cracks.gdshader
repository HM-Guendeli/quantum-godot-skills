shader_type spatial;
render_mode unshaded, blend_premul_alpha, cull_disabled, depth_draw_never, shadows_disabled, fog_disabled;
// Unity's Arena/VFX/Cracks: glowing cracks in burnt ground.

#include "Common.gdshaderinc"

uniform sampler2D base_map : source_color, repeat_disable, filter_linear_mipmap;
uniform vec4 glow_color = vec4(1.0, 0.45, 0.1, 1.0);
uniform vec4 soot_color = vec4(0.1, 0.08, 0.07, 0.8);
uniform float glow : hint_range(0.0, 1.0) = 0.5;
uniform float pulse_position : hint_range(-0.5, 1.5) = -0.5;
uniform float pulse_width : hint_range(0.01, 1.0) = 0.18;
uniform float pulse_strength : hint_range(0.0, 3.0) = 1.0;
uniform float edge_fade : hint_range(0.0, 1.0) = 0.25;
uniform float alpha : hint_range(0.0, 1.0) = 1.0;

void fragment() {
	float mask = texture(base_map, UV).a;
	float radius = length(UV - 0.5) * 2.0;
	float pulse = 1.0 - smoothstep(0.0, pulse_width, abs(radius - pulse_position));
	float heat = clamp(glow + pulse * pulse_strength, 0.0, 1.0);
	vec4 color = mix(soot_color, glow_color, heat);
	color.a *= mask * (1.0 - smoothstep(1.0 - edge_fade, 1.0, radius)) * alpha;
	ALBEDO = color.rgb * color.a;
	ALPHA = coverage(color.a);
}
