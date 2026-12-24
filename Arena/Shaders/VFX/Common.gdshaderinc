// Shared by the VFX shaders. They are ports of the Unity sample's, whose blending is premultiplied: "additive"
// materials (One One) write no coverage, the others (One OneMinusSrcAlpha) write their alpha.
// The HDR colors are linear values, as in Unity, so they have no source_color hint.

uniform bool additive = false;

// The meshes keep Unity's UVs, whose origin is at the bottom, except for the flip of Godot's OBJ importer.
vec2 unity_uv(vec2 uv) {
	return vec2(uv.x, 1.0 - uv.y);
}

vec2 texture_uv(vec2 uv) {
	return vec2(uv.x, 1.0 - uv.y);
}

float coverage(float alpha) {
	return additive ? 0.0 : clamp(alpha, 0.0, 1.0);
}

// 0 at the opaque surface behind the pixel, 1 from the given distance on.
float soft_fade(sampler2D depth_texture, vec2 screen_uv, mat4 inv_projection, float view_z, float fade_distance) {
	vec4 scene = inv_projection * vec4(screen_uv * 2.0 - 1.0, texture(depth_texture, screen_uv).r, 1.0);
	return clamp((view_z - scene.z / scene.w) / max(fade_distance, 1e-4), 0.0, 1.0);
}
