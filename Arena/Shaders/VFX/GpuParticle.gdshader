shader_type spatial;
render_mode unshaded, blend_premul_alpha, cull_disabled, depth_draw_never, shadows_disabled, fog_disabled;
// Unity's Arena/VFX/Particle for a GPUParticles3D with ParticleProcess.gdshader and a QuadMesh: turns the quad.

#include "GpuParticle.gdshaderinc"

void vertex() {
	vec3 center = MODEL_MATRIX[3].xyz;
	mat3 camera = mat3(INV_VIEW_MATRIX);
	vec3 eye = INV_VIEW_MATRIX[3].xyz;
	float angle = INSTANCE_CUSTOM.x;
	float width = INSTANCE_CUSTOM.y;
	// Unity's default limit: half of the viewport.
	float limit = max(0.0, dot(eye - center, camera[2])) / abs(PROJECTION_MATRIX[1][1]) * max(1.0, VIEWPORT_SIZE.x / VIEWPORT_SIZE.y);
	float limited = min(width, limit);
	float height = INSTANCE_CUSTOM.z + (limited - width) * (width > 0.0 ? INSTANCE_CUSTOM.z / width : 0.0);
	float s = sin(angle);
	float c = cos(angle);
	// The world is the mirror image of Unity's, so is a billboard.
	vec3 right = -camera[0];
	vec3 x = (right * c - camera[1] * s) * limited;
	vec3 y = (right * s + camera[1] * c) * height;
	int render = int(INSTANCE_CUSTOM.w + 0.5);
	if (render == 1) {
		vec3 direction = normalize(MODEL_MATRIX[0].xyz);
		vec3 side = cross(direction, eye - center);
		side = dot(side, side) > 1e-8 ? normalize(side) : right;
		// The left of the texture is the head, at the particle's position.
		x = -direction * INSTANCE_CUSTOM.z;
		y = side * limited;
		center -= direction * (INSTANCE_CUSTOM.z * 0.5);
	} else if (render == 2) {
		x = vec3(c, 0.0, s) * limited;
		y = vec3(-s, 0.0, c) * limited;
	}
	MODELVIEW_MATRIX = VIEW_MATRIX * mat4(vec4(x, 0.0), vec4(y, 0.0), vec4(0.0), vec4(center, 1.0));
}

void fragment() {
	vec4 color = particle_color(UV, COLOR, SCREEN_UV, INV_PROJECTION_MATRIX, VERTEX.z);
	ALBEDO = color.rgb * color.a;
	ALPHA = coverage(color.a);
}
