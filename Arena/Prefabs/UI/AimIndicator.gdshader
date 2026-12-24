shader_type spatial;
// A ring on the ground, a stand-in for the VFX shader of Unity's AimIndicator (milestone M6).
render_mode unshaded, cull_disabled, shadows_disabled, blend_add;

instance uniform vec4 color : source_color = vec4(1.0);
uniform float fill = 0.12;

void fragment() {
	float radius = length(UV - 0.5) * 2.0;   // the plane is 2 m wide
	float edge = smoothstep(0.86, 0.92, radius) * (1.0 - smoothstep(0.92, 0.94, radius));
	float inside = 1.0 - step(0.94, radius);
	ALBEDO = color.rgb;
	ALPHA = max(edge, inside * mix(fill * 0.3, fill, radius));
}
