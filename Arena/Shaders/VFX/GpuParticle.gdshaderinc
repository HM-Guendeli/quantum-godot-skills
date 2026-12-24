// The colors of Particle.gdshader, shared by the shaders of the GPU particles.

#include "Common.gdshaderinc"

uniform sampler2D base_map : source_color, repeat_disable, filter_linear_mipmap;
uniform vec4 base_color = vec4(1.0);
uniform bool soft_particles = false;
uniform float soft_fade_distance = 0.5;
uniform sampler2D depth_texture : hint_depth_texture, repeat_disable, filter_nearest;

vec4 particle_color(vec2 uv, vec4 vertex_color, vec2 screen_uv, mat4 inv_projection, float view_z) {
	vec4 color = texture(base_map, uv) * base_color * vertex_color;
	if (soft_particles) {
		color.a *= soft_fade(depth_texture, screen_uv, inv_projection, view_z, soft_fade_distance);
	}
	return color;
}
