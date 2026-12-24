// Unity: Shaders/Skybox.shader. The colors are linear, as Unity keeps [HDR] colors: no source_color hint.
shader_type sky;

uniform vec4 zenith_color = vec4(0.24, 0.47, 0.72, 1.0);
uniform vec4 horizon_color = vec4(0.86, 0.87, 0.82, 1.0);
uniform vec4 ground_color = vec4(0.32, 0.30, 0.28, 1.0);
uniform float horizon_height : hint_range(-0.5, 0.5) = 0.0;
uniform float horizon_softness : hint_range(0.01, 1.0) = 0.28;
uniform float ground_softness : hint_range(0.001, 0.5) = 0.03;
uniform vec4 sun_color = vec4(1.0, 0.96, 0.84, 1.0);
uniform float sun_size : hint_range(0.001, 0.3) = 0.035;
uniform float sun_halo : hint_range(0.001, 1.0) = 0.35;
uniform float halo_strength : hint_range(0.0, 2.0) = 0.45;
uniform vec4 cloud_color = vec4(1.0);
uniform float cloud_strength : hint_range(0.0, 1.0) = 0.18;
uniform float cloud_scale : hint_range(0.5, 12.0) = 3.5;
uniform float cloud_height : hint_range(0.0, 1.0) = 0.35;

float hash(vec2 position) {
	return fract(sin(dot(position, vec2(127.1, 311.7))) * 43758.5453);
}

float value_noise(vec2 position) {
	vec2 cell = floor(position);
	vec2 fraction = fract(position);
	vec2 blend = fraction * fraction * (3.0 - 2.0 * fraction);
	float bottom_left = hash(cell);
	float bottom_right = hash(cell + vec2(1.0, 0.0));
	float top_left = hash(cell + vec2(0.0, 1.0));
	float top_right = hash(cell + vec2(1.0, 1.0));
	return mix(mix(bottom_left, bottom_right, blend.x), mix(top_left, top_right, blend.x), blend.y);
}

float fbm(vec2 position) {
	float total = 0.0;
	float amplitude = 0.5;
	for (int i = 0; i < 4; ++i) {
		total += value_noise(position) * amplitude;
		position *= 2.0;
		amplitude *= 0.5;
	}
	return total;
}

void sky() {
	vec3 direction = EYEDIR;
	float height = direction.y - horizon_height;
	vec3 color = mix(horizon_color.rgb, zenith_color.rgb, pow(clamp(height / horizon_softness, 0.0, 1.0), 0.65));

	float cloud_mask = clamp((height - cloud_height * 0.25) / max(cloud_height, 1e-3), 0.0, 1.0);
	float clouds = fbm(direction.xz / max(direction.y * 0.85 + 0.35, 0.2) * cloud_scale);
	clouds = smoothstep(0.52, 0.85, clouds) * cloud_mask * cloud_strength;
	color = mix(color, cloud_color.rgb, clouds);

	if (LIGHT0_ENABLED) {
		float sun_angle = clamp(dot(direction, LIGHT0_DIRECTION), 0.0, 1.0);
		float disc = smoothstep(1.0 - sun_size, 1.0 - sun_size * 0.35, sun_angle);
		float halo = pow(sun_angle, 1.0 / max(sun_halo, 1e-3)) * halo_strength;
		color += sun_color.rgb * (disc + halo);
	}

	COLOR = mix(ground_color.rgb, color, smoothstep(-ground_softness, 0.0, height));
}
