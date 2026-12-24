shader_type spatial;
render_mode unshaded, cull_back, shadows_disabled, fog_disabled;
// Unity's Arena/VFX/Emissive with ZWrite on: an opaque object.

#include "Emissive.gdshaderinc"

void fragment() {
	vec4 color = emissive(NORMAL, VIEW, COLOR);
	ALBEDO = color.rgb * color.a;
}
