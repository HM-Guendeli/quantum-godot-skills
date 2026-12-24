shader_type spatial;
render_mode unshaded, blend_premul_alpha, cull_disabled, depth_draw_never, shadows_disabled, fog_disabled, particle_trails;
// GpuParticle.gdshader for the trails: a GPUParticles3D with trails and a RibbonTrailMesh, whose curve is the width.
// The left of the texture is the head.

#include "GpuParticle.gdshaderinc"

uniform sampler2D trail_gradient : source_color, repeat_disable, hint_default_white;
uniform sampler2D color_gradient : source_color, repeat_disable, hint_default_white; // over the particle's lifetime

varying flat vec2 head; // age and lifetime

void vertex() {
	// Godot gives the whole ribbon the custom data of its head.
	head = INSTANCE_CUSTOM.xy;
}

void fragment() {
	vec4 color = COLOR * texture(trail_gradient, vec2(UV.y, 0.5)) * texture(color_gradient, vec2(head.x / max(head.y, 1e-4), 0.5));
	color = particle_color(vec2(UV.y, UV.x), color, SCREEN_UV, INV_PROJECTION_MATRIX, VERTEX.z);
	ALBEDO = color.rgb * color.a;
	ALPHA = coverage(color.a);
}
