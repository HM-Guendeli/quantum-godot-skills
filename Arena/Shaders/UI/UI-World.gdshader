// The canvas over an entity: the texture of a viewport with a transparent background.
shader_type spatial;
render_mode unshaded, cull_disabled, shadows_disabled, fog_disabled, depth_draw_never, blend_premul_alpha;

uniform sampler2D canvas : filter_linear, repeat_disable;

vec3 to_linear(vec3 color) {
	return mix(pow((color + 0.055) / 1.055, vec3(2.4)), color / 12.92, lessThan(color, vec3(0.04045)));
}

void fragment() {
	vec4 color = texture(canvas, UV);   // premultiplied, sRGB
	ALBEDO = to_linear(color.rgb / max(color.a, 0.001)) * color.a;
	ALPHA = color.a;
	PREMUL_ALPHA_FACTOR = 1.0;
}
