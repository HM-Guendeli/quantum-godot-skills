shader_type spatial;
render_mode unshaded, blend_premul_alpha, cull_disabled, depth_draw_never, shadows_disabled, fog_disabled;
// Unity's Arena/VFX/Emissive with ZWrite off.

#include "Common.gdshaderinc"
#include "Emissive.gdshaderinc"

void fragment() {
	// Godot turns the normal of a back face to the camera, Unity does not.
	vec4 color = emissive(FRONT_FACING ? NORMAL : -NORMAL, VIEW, COLOR);
	ALBEDO = color.rgb * color.a;
	ALPHA = coverage(color.a);
}
