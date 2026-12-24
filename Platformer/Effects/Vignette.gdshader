// The Unity sample's vignette (URP Volume "StylizedVolumeProfile": black, intensity 0.25, smoothness 0.4, centred):
// darkens the edges of the screen as URP's Vignette does, multiplied over the 3D image.
shader_type canvas_item;
render_mode blend_mul;

uniform float intensity = 0.25;
uniform float smoothness = 0.4;

void fragment() {
	vec2 distance_to_center = abs(SCREEN_UV - vec2(0.5)) * intensity * 3.0;
	float factor = pow(clamp(1.0 - dot(distance_to_center, distance_to_center), 0.0, 1.0), smoothness * 5.0);
	COLOR = vec4(vec3(factor), 1.0);
}
