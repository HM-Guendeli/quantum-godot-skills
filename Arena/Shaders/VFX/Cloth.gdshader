shader_type spatial;
render_mode blend_mix, cull_disabled, depth_draw_always, specular_disabled, fog_disabled;
// Unity's Arena/VFX/Cloth: a waving flag, lit from both sides. Its colors are not HDR, so they are sRGB.

uniform vec4 base_color : source_color = vec4(0.85, 0.1, 0.12, 1.0);
uniform vec4 stripe_color : source_color = vec4(1.0, 0.84, 0.2, 1.0);
uniform float stripe_count : hint_range(0.0, 12.0) = 3.0;
uniform vec4 emblem_color : source_color = vec4(1.0, 0.95, 0.6, 1.0);
uniform float emblem_radius : hint_range(0.0, 0.5) = 0.16;
uniform float notch : hint_range(0.0, 1.0) = 0.35;
uniform float wave_amplitude : hint_range(0.0, 1.0) = 0.12;
uniform float wave_frequency : hint_range(0.0, 20.0) = 6.0;
uniform float wave_speed : hint_range(0.0, 20.0) = 5.0;
uniform float droop : hint_range(0.0, 1.0) = 0.1;
uniform float alpha : hint_range(0.0, 1.0) = 1.0;

float wave(vec2 uv, float time) {
	float primary = sin(uv.x * wave_frequency - time * wave_speed);
	float secondary = sin(uv.y * 4.0 + uv.x * 2.5 - time * wave_speed * 0.7) * 0.35;
	return (primary + secondary) * wave_amplitude * uv.x * uv.x;
}

void vertex() {
	vec2 uv = vec2(UV.x, 1.0 - UV.y);
	float here = wave(uv, TIME);
	float ahead = wave(uv + vec2(0.02, 0.0), TIME);
	VERTEX.z += here;
	VERTEX.y -= uv.x * uv.x * droop;
	NORMAL = normalize(vec3(-(ahead - here) / 0.02, 0.0, 1.0));
}

void fragment() {
	vec2 uv = vec2(UV.x, 1.0 - UV.y);
	float centre = abs(uv.y - 0.5) * 2.0;
	if (uv.x > 1.0 - notch * (1.0 - centre)) {
		discard;
	}
	float stripe = step(0.5, fract(uv.y * stripe_count + 0.25));
	vec3 albedo = mix(base_color.rgb, stripe_color.rgb, stripe * step(0.001, stripe_count));
	float emblem = 1.0 - smoothstep(emblem_radius - 0.02, emblem_radius, length(uv - vec2(0.45, 0.5)));
	ALBEDO = mix(albedo, emblem_color.rgb, emblem);
	ALPHA = alpha;
}

void light() {
	DIFFUSE_LIGHT += LIGHT_COLOR / PI * ATTENUATION * (LIGHT_IS_DIRECTIONAL ? 0.35 + 0.65 * abs(dot(NORMAL, LIGHT)) : 0.0);
}
