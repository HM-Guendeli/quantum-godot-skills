// Unity's gaussian depth of field on everything, and its color adjustments. In a canvas layer between the world and the UI.
shader_type canvas_item;
render_mode unshaded;

uniform sampler2D screen : hint_screen_texture, filter_linear, repeat_disable;
uniform float weight : hint_range(0.0, 1.0) = 1.0;
uniform float exposure = 0.0;     // stops
uniform float saturation = 0.0;   // -1 is gray
uniform float radius = 9.0;       // pixels of a screen with 1080 lines

vec3 to_linear(vec3 color) {
	return mix(pow((color + 0.055) / 1.055, vec3(2.4)), color / 12.92, lessThan(color, vec3(0.04045)));
}

vec3 to_srgb(vec3 color) {
	return mix(1.055 * pow(color, vec3(1.0 / 2.4)) - 0.055, color * 12.92, lessThan(color, vec3(0.0031308)));
}

void fragment() {
	vec2 texel = SCREEN_PIXEL_SIZE * radius * weight / (SCREEN_PIXEL_SIZE.y * 1080.0) / 3.0;
	vec3 sum = vec3(0.0);
	float total = 0.0;
	for (int y = -3; y <= 3; y++) {
		for (int x = -3; x <= 3; x++) {
			vec2 offset = vec2(float(x), float(y));
			float w = exp(-dot(offset, offset) / 4.5);
			sum += to_linear(textureLod(screen, SCREEN_UV + offset * texel, 0.0).rgb) * w;
			total += w;
		}
	}
	vec3 color = sum / total * exp2(exposure * weight);
	float gray = dot(color, vec3(0.2126729, 0.7151522, 0.0721750));
	color = max(mix(vec3(gray), color, 1.0 + saturation * weight), 0.0);
	COLOR = vec4(to_srgb(color), 1.0);
}
