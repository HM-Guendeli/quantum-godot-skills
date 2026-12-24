// Unity's Arena/VFX/Emissive, for its transparent and its solid materials.

uniform vec4 base_color = vec4(1.0);
uniform vec4 rim_color = vec4(1.0);
uniform float rim_power : hint_range(0.5, 8.0) = 3.0;
uniform float rim_strength : hint_range(0.0, 4.0) = 1.0;
uniform float alpha : hint_range(0.0, 1.0) = 1.0;

vec4 emissive(vec3 normal, vec3 view, vec4 vertex_color) {
	float rim = pow(clamp(1.0 - clamp(dot(normal, view), 0.0, 1.0), 0.0, 1.0), rim_power) * rim_strength;
	vec4 color = base_color * vertex_color;
	color.rgb += rim_color.rgb * rim;
	color.a *= alpha;
	return color;
}
