shader_type spatial;
render_mode unshaded, blend_premul_alpha, cull_back, depth_draw_never, shadows_disabled, fog_disabled;
// Unity's Arena/VFX/Overlay: a rim and fill drawn over a character, as the next pass of its material or its overlay.

uniform vec4 rim_color = vec4(0.8, 0.9, 1.0, 1.0);
uniform vec4 fill_color = vec4(0.2, 0.22, 0.25, 0.5);
uniform float rim_power : hint_range(0.5, 8.0) = 2.5;
uniform sampler2D noise_map : hint_default_white, repeat_enable, filter_linear_mipmap;
uniform float noise_scale = 1.5;
uniform float noise_speed = 0.15;
uniform float noise_strength : hint_range(0.0, 1.0) = 0.5;
uniform float strength : hint_range(0.0, 2.0) = 1.0;

varying vec3 world_position;

void vertex() {
	world_position = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
	vec2 noise_uv = world_position.xz * noise_scale + world_position.y * 0.7 + TIME * noise_speed;
	float grain = mix(1.0 - noise_strength, 1.0, texture(noise_map, noise_uv).r);
	float rim = pow(clamp(1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0), 0.0, 1.0), rim_power) * grain;
	ALBEDO = (fill_color.rgb * fill_color.a + rim_color.rgb * rim_color.a * rim) * strength;
	ALPHA = clamp(clamp((fill_color.a + rim_color.a * rim) * 0.5, 0.0, 1.0) * strength, 0.0, 1.0);
}
