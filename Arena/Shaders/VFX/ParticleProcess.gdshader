shader_type particles;
render_mode disable_velocity, disable_force;
// The process material of the sample's GPUParticles3D: Unity's particle system, with Unity's numbers.
//
// Settings of the node that go with it:
// - A looping system: Lifetime is the longest particle lifetime, Amount = slots * Lifetime. slots is the rate, or enough
//   for the particles per meter at the highest speed.
// - A one-shot system: Explosiveness 1, Lifetime at least start_delay + the emission + the longest particle lifetime.
//   All its particles exist from the start and wait, hidden, for their time. Amount is the number of particles.
// - Repeating bursts (loop_period): the same, but One Shot is off and Lifetime very long, because the particles start
//   again by themselves. The bursts of one period are in burst_times.
// - Amount Ratio below 1 stops the emission, and is the alpha of the living particles (VfxGpuParticles).
//
// What the drawing shader (GpuParticle.gdshader) gets: CUSTOM = angle, width, height or length, render;
// GpuParticleTrail.gdshader: age and lifetime, and COLOR without the color over lifetime.

group_uniforms emission;
uniform bool one_shot = true;                  // as the node's One Shot, and true for repeating bursts
uniform float start_delay = 0.0;
uniform float rate = 0.0;                      // particles per second
uniform float rate_over_distance = 0.0;        // particles per meter (looping only)
uniform float slots = 0.0;                     // looping: Amount / Lifetime, the most particles per second
uniform int burst_count : hint_range(0, 4) = 0; // 0: one burst of all particles, or the rate if there is one
uniform float burst_times[4];
uniform int burst_sizes[4];
uniform float loop_period = 0.0;               // above 0: seconds after which all bursts repeat
uniform float loop_trail = 0.0;                // a trail with repeating bursts: longer than it lasts

group_uniforms start;
uniform vec2 lifetime = vec2(1.0);             // a vec2 is a range that each particle picks a value from
uniform vec2 speed = vec2(0.0);
uniform vec2 size = vec2(1.0);
uniform float stretch_y = 1.0;                 // height of a billboard, as a multiple of its width
uniform vec2 rotation = vec2(0.0);             // radians
uniform vec3 mesh_tilt = vec3(0.0);
uniform vec4 tint = vec4(1.0);                 // an sRGB color

group_uniforms shape;
uniform int shape : hint_enum("Sphere", "Hemisphere", "Cone", "Box", "Circle") = 0;
uniform float shape_radius = 1.0;
uniform float shape_thickness : hint_range(0.0, 1.0) = 1.0; // 0: from the surface, 1: from the whole volume
uniform float shape_angle = 25.0;              // half the opening angle of the cone, in degrees
uniform vec3 shape_position = vec3(0.0);
uniform vec3 shape_rotation = vec3(0.0);       // degrees
uniform vec3 shape_scale = vec3(1.0);

group_uniforms motion;
uniform float gravity = 0.0;                   // a multiple of 9.81 m/s², negative to rise
uniform vec3 velocity_min = vec3(0.0);
uniform vec3 velocity_max = vec3(0.0);
uniform float orbital = 0.0;                   // radians per second around the node's y axis
uniform float radial = 0.0;
uniform float drag = 0.0;
uniform vec3 spin_min = vec3(0.0);             // radians per second; only z turns a billboard
uniform vec3 spin_max = vec3(0.0);
uniform float noise_strength = 0.0;
uniform float noise_frequency = 1.0;
uniform float noise_scroll = 0.0;

group_uniforms over_lifetime;
uniform sampler2D size_curve : repeat_disable, filter_linear, hint_default_white;
uniform sampler2D color_gradient : repeat_disable, filter_linear, hint_default_white;

group_uniforms rendering;
uniform int render : hint_enum("Billboard", "Stretched", "Horizontal", "Mesh", "Trail") = 0;
uniform float length_scale = 1.0;
uniform float velocity_scale = 0.0;
uniform bool align_to_node = false;            // a mesh turns with the node
uniform bool local_space = false;              // as the node's Local Coords
uniform int scaling : hint_enum("Hierarchy", "Local", "Shape") = 1;
uniform vec3 local_scale = vec3(1.0);          // the node's scale, for Local

const float WAITING = -1.0;
const float DEAD = -2.0;

float hash(uint n) {
	n = (n << 13u) ^ n;
	n = n * (n * n * 15731u + 789221u) + 1376312589u;
	n ^= n >> 16u;
	return float(n & 0x7fffffffu) / 2147483647.0;
}

float unit(inout uint seed) {
	seed = seed * 1664525u + 1013904223u;
	return hash(seed);
}

vec3 unit3(inout uint seed) {
	float x = unit(seed);
	float y = unit(seed);
	return vec3(x, y, unit(seed));
}

float lattice(ivec3 p) {
	uint h = uint(p.x * 374761393 + p.y * 668265263 + p.z * 1274126177);
	h = (h ^ (h >> 13u)) * 1274126177u;
	return float((h ^ (h >> 16u)) & 0xFFFFu) / 32767.5 - 1.0;
}

float value_noise(vec3 p) {
	ivec3 i = ivec3(floor(p));
	vec3 t = p - floor(p);
	t = t * t * (3.0 - 2.0 * t);
	vec4 x0 = vec4(lattice(i), lattice(i + ivec3(0, 1, 0)), lattice(i + ivec3(0, 0, 1)), lattice(i + ivec3(0, 1, 1)));
	vec4 x1 = vec4(lattice(i + ivec3(1, 0, 0)), lattice(i + ivec3(1, 1, 0)), lattice(i + ivec3(1, 0, 1)), lattice(i + ivec3(1, 1, 1)));
	vec4 x = mix(x0, x1, t.x);
	vec2 y = mix(x.xz, x.yw, t.y);
	return mix(y.x, y.y, t.z);
}

vec3 noise(vec3 at, float scroll) {
	return vec3(value_noise(vec3(at.y + 31.4, at.z, scroll)), value_noise(vec3(at.z + 57.1, at.x, scroll)), value_noise(vec3(at.x + 83.7, at.y, scroll)));
}

// Unity's order: z, x, y.
mat3 euler(vec3 angles) {
	vec3 s = sin(angles);
	vec3 c = cos(angles);
	return mat3(vec3(c.y, 0.0, -s.y), vec3(0.0, 1.0, 0.0), vec3(s.y, 0.0, c.y))
		* mat3(vec3(1.0, 0.0, 0.0), vec3(0.0, c.x, s.x), vec3(0.0, -s.x, c.x))
		* mat3(vec3(c.z, s.z, 0.0), vec3(-s.z, c.z, 0.0), vec3(0.0, 0.0, 1.0));
}

vec3 scale_of(mat4 transform) {
	return vec3(length(transform[0].xyz), length(transform[1].xyz), length(transform[2].xyz));
}

mat3 rotation_of(mat4 transform) {
	vec3 s = max(scale_of(transform), vec3(1e-6));
	return mat3(transform[0].xyz / s.x, transform[1].xyz / s.y, transform[2].xyz / s.z);
}

vec3 particle_scale(mat4 emitter) {
	return scaling == 0 ? scale_of(emitter) : scaling == 1 ? local_scale : vec3(1.0);
}

void shape_point(inout uint seed, out vec3 position, out vec3 direction) {
	float inner = 1.0 - shape_thickness;
	if (shape == 3) {
		position = unit3(seed) - 0.5;
		direction = vec3(0.0, 0.0, 1.0);
	} else if (shape == 2 || shape == 4) {
		float angle = unit(seed) * TAU;
		float fraction = sqrt(mix(inner * inner, 1.0, unit(seed)));
		vec3 side = vec3(cos(angle), sin(angle), 0.0);
		position = side * (fraction * shape_radius);
		float tilt = shape == 4 ? PI * 0.5 : radians(shape_angle) * fraction;
		direction = side * sin(tilt) + vec3(0.0, 0.0, cos(tilt));
	} else {
		float z = unit(seed) * 2.0 - 1.0;
		z = shape == 1 ? abs(z) : z;
		float angle = unit(seed) * TAU;
		float ring = sqrt(1.0 - z * z);
		direction = vec3(ring * cos(angle), ring * sin(angle), z);
		position = direction * (pow(mix(inner * inner * inner, 1.0, unit(seed)), 1.0 / 3.0) * shape_radius);
	}
	mat3 turn = euler(radians(shape_rotation));
	position = shape_position + turn * (position * shape_scale);
	direction = turn * direction;
}

// The time after the start at which a particle of a one-shot system appears.
float birth_time(int index) {
	for (int i = 0; i < burst_count; ++i) {
		if (index < burst_sizes[i]) {
			return start_delay + burst_times[i];
		}
		index -= burst_sizes[i];
	}
	return start_delay + (rate > 0.0 ? float(index + 1) / rate : 0.0);
}

vec3 to_linear(vec3 c) {
	return mix(pow((c + 0.055) / 1.055, vec3(2.4)), c / 12.92, lessThan(c, vec3(0.04045)));
}

// USERDATA1: velocity over lifetime, lifetime. USERDATA2: spin, size. USERDATA3: rotation, age or a state.
// USERDATA4: time since the start of the system, number of repetitions.

void start() {
	USERDATA3 = vec4(0.0, 0.0, 0.0, WAITING);
	USERDATA4 = vec4(0.0);
	TRANSFORM = mat4(1.0);
	COLOR = vec4(0.0);
	CUSTOM = vec4(0.0, 0.0, 0.0, float(render));
	if (!one_shot) {
		USERDATA4.x = float(NUMBER) / slots;
		// Of the slots, as many are used as particles are due at this speed, evenly.
		float used = clamp((rate + rate_over_distance * length(EMITTER_VELOCITY)) / slots, 0.0, 1.0);
		if (USERDATA4.x < start_delay || floor(float(NUMBER + 1u) * used + 0.001) <= floor(float(NUMBER) * used + 0.001)) {
			ACTIVE = false;
		}
	}
}

void process() {
	float age = USERDATA3.w;
	float step_time = DELTA;
	USERDATA4.x += DELTA;
	bool visible = true;
	if (age == DEAD && loop_period > 0.0
			&& USERDATA4.x + loop_trail >= birth_time(int(INDEX)) + (USERDATA4.y + 1.0) * loop_period) {
		USERDATA4.y += 1.0;
		age = WAITING;
	}
	if (age == WAITING) {
		uint seed = NUMBER * 7919u + RANDOM_SEED + uint(USERDATA4.y) * 104729u;
		vec3 position;
		vec3 direction;
		shape_point(seed, position, direction);
		mat3 turn = local_space ? mat3(1.0) : rotation_of(EMISSION_TRANSFORM);
		VELOCITY = turn * (direction * mix(speed.x, speed.y, unit(seed)) * (local_space ? vec3(1.0) : particle_scale(EMISSION_TRANSFORM)));
		vec3 linear = mix(velocity_min, velocity_max, unit3(seed));
		USERDATA1 = vec4(linear, max(1e-4, mix(lifetime.x, lifetime.y, unit(seed))));
		USERDATA2 = vec4(mix(spin_min, spin_max, unit3(seed)), mix(size.x, size.y, unit(seed)));
		USERDATA3.xyz = mesh_tilt + vec3(0.0, 0.0, mix(rotation.x, rotation.y, unit(seed)));
		if (!local_space) {
			vec3 scale = scaling == 2 ? scale_of(EMISSION_TRANSFORM) : particle_scale(EMISSION_TRANSFORM);
			position = turn * (position * scale) + EMISSION_TRANSFORM[3].xyz;
		}
		float since = one_shot ? USERDATA4.x - birth_time(int(INDEX)) - USERDATA4.y * loop_period : DELTA;
		bool is_born = since >= 0.0;
		if (is_born && AMOUNT_RATIO < 1.0) {
			ACTIVE = false;
			is_born = false;
		}
		if (is_born) {
			step_time = min(since, DELTA);
			age = 0.0;
			if (!local_space) {
				position -= EMITTER_VELOCITY * step_time;
			}
		}
		TRANSFORM[3].xyz = position;
		visible = is_born;
	}
	if (visible && age != DEAD) {
		age += step_time;
		if (age >= USERDATA1.w) {
			age = DEAD;
			if (render != 4 && loop_period <= 0.0) {
				ACTIVE = false;
			}
		}
	}
	USERDATA3.w = visible ? age : WAITING;
	if (!visible || age == DEAD) {
		// A trail stays where it ended: its tail still follows.
		COLOR = vec4(0.0);
		CUSTOM.xyz = render == 4 && age == DEAD ? vec3(1.0, 1.0, 0.0) : vec3(0.0);
		if (render != 4) {
			TRANSFORM[0] = vec4(0.0);
			TRANSFORM[1] = vec4(0.0);
			TRANSFORM[2] = vec4(0.0);
		}
	} else {
		float phase = age / USERDATA1.w;
		mat3 to_world = local_space ? mat3(1.0) : rotation_of(EMISSION_TRANSFORM);
		mat3 to_local = transpose(to_world);
		vec3 center = local_space ? vec3(0.0) : EMISSION_TRANSFORM[3].xyz;
		float width = USERDATA2.w * textureLod(size_curve, vec2(phase, 0.5), 0.0).r;

		VELOCITY.y -= 9.81 * gravity * step_time;
		if (drag > 0.0) {
			// Grows with the particle's area and the square of its speed.
			float v = length(VELOCITY);
			VELOCITY *= v > 0.0 ? max(0.0, v - drag * PI * width * width * 0.25 * v * v * step_time) / v : 1.0;
		}
		vec3 offset = to_local * (TRANSFORM[3].xyz - center);
		vec3 added = USERDATA1.xyz;
		if (radial != 0.0 && dot(offset, offset) > 1e-8) {
			added += normalize(offset) * radial;
		}
		if (orbital != 0.0 && step_time > 0.0) {
			mat3 orbit = euler(vec3(0.0, orbital * step_time, 0.0));
			added += (orbit * offset - offset) / step_time;
			VELOCITY = to_world * (orbit * (to_local * VELOCITY));
		}
		added = to_world * added;
		if (noise_strength != 0.0) {
			added += noise(TRANSFORM[3].xyz * noise_frequency, USERDATA4.x * noise_scroll) * (noise_strength / noise_frequency);
		}
		TRANSFORM[3].xyz += (VELOCITY + added) * step_time;
		USERDATA3.xyz += USERDATA2.xyz * step_time;

		width *= abs(local_space ? (scaling == 1 ? local_scale.x : 1.0) : particle_scale(EMISSION_TRANSFORM).x);
		vec4 color = (render == 4 ? vec4(1.0) : textureLod(color_gradient, vec2(phase, 0.5), 0.0)) * tint;
		COLOR = vec4(to_linear(color.rgb), color.a * AMOUNT_RATIO);
		CUSTOM = vec4(USERDATA3.z, width, width * stretch_y, float(render));
		mat3 basis = mat3(1.0);
		if (render == 1) {
			vec3 velocity = VELOCITY + added;
			float v = length(velocity);
			CUSTOM.z = width * length_scale + v * velocity_scale;
			basis[0] = v > 1e-4 ? velocity / v : vec3(0.0, 1.0, 0.0);
		} else if (render == 3) {
			basis = euler(USERDATA3.xyz);
			basis = (align_to_node ? to_world * basis : basis) * width;
		} else if (render == 4) {
			// The ribbon's sections follow each other along y.
			CUSTOM.xy = vec2(age, USERDATA1.w);
			vec3 velocity = VELOCITY + added;
			float v = length(velocity);
			basis[1] = v > 1e-4 ? velocity / v : vec3(0.0, 1.0, 0.0);
			basis[0] = normalize(cross(basis[1], abs(basis[1].y) < 0.99 ? vec3(0.0, 1.0, 0.0) : vec3(1.0, 0.0, 0.0)));
			basis[2] = cross(basis[0], basis[1]);
		}
		TRANSFORM[0].xyz = basis[0];
		TRANSFORM[1].xyz = basis[1];
		TRANSFORM[2].xyz = basis[2];
	}
}
