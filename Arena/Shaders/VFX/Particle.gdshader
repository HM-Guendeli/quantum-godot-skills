shader_type spatial;
render_mode unshaded, blend_premul_alpha, cull_disabled, depth_draw_never, shadows_disabled, fog_disabled;
// Unity's Arena/VFX/Particle.

#include "Common.gdshaderinc"

uniform sampler2D base_map : source_color, repeat_disable, filter_linear_mipmap;
uniform vec4 base_color = vec4(1.0);
uniform bool soft_particles = false;
uniform float soft_fade_distance = 0.5;
uniform sampler2D depth_texture : hint_depth_texture, repeat_disable, filter_nearest;

void fragment() {
	vec4 color = texture(base_map, UV) * base_color * COLOR;
	if (soft_particles) {
		color.a *= soft_fade(depth_texture, SCREEN_UV, INV_PROJECTION_MATRIX, VERTEX.z, soft_fade_distance);
	}
	ALBEDO = color.rgb * color.a;
	ALPHA = coverage(color.a);
}
