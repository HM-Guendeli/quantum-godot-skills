#!/usr/bin/env python3
"""Rewrites the VfxParticles of effect scenes as GPUParticles3D (VfxGpuParticles). Temporary: goes when all are converted.

Run from the project folder: python3 tools/gpu_particles/convert.py <scene.tscn>...
Materials with Particle.gdshader get a copy next to them (*-Gpu.tres, trails *-GpuTrail...), so unconverted scenes keep theirs.
"""
import math, re, sys, pathlib

RES = 'res://'
VFX = 'res://Arena/Shaders/VFX/'
SCRIPTS = 'res://Arena/Scripts/View/VFX/'
SHAPE_SCALING = '2'


def numbers(text):
    return [float(x) for x in re.findall(r'-?\d+(?:\.\d+)?(?:e-?\d+)?', re.sub(r'^\w+', '', text))]


def num(x):
    return f'{round(x, 6):g}' if abs(x) < 1e5 else repr(x)


class Scene:
    def __init__(self, path):
        self.path = path
        self.blocks = re.split(r'\n(?=\[)', path.read_text().rstrip('\n'))
        self.ext = {}   # id -> (type, path)
        for block in self.blocks:
            m = re.match(r'\[ext_resource type="([^"]+)" path="([^"]+)" id="([^"]+)"\]', block)
            if m:
                self.ext[m[3]] = (m[1], m[2])
        self.new_ext, self.new_sub, self.sub_ids = [], [], {}

    def scale_of(self, head):
        """The scale of all parents of a node."""
        parent = re.search(r'parent="([^"]+)"', head)[1]
        if parent == '.':
            return 1
        folder, _, name = parent.rpartition('/')
        block = next(b for b in self.blocks if b.startswith(f'[node name="{name}"') and f'parent="{folder or "."}"' in b.split('\n')[0])
        m = re.search(r'^transform = (.*)$', block, re.M)
        return self.scale_of(block.split('\n')[0]) * (math.hypot(*numbers(m[1])[0:9:3]) if m else 1)

    def add_ext(self, kind, path):
        for key, value in self.ext.items():
            if value == (kind, path):
                return f'ExtResource("{key}")'
        key = f'gpu{len(self.new_ext)}_{pathlib.PurePosixPath(path).stem}'
        self.ext[key] = (kind, path)
        self.new_ext.append(f'[ext_resource type="{kind}" path="{path}" id="{key}"]')
        return f'ExtResource("{key}")'

    def add_sub(self, kind, lines):
        body = '\n'.join(lines)
        if (kind, body) not in self.sub_ids:
            self.sub_ids[kind, body] = f'Gpu_{kind}_{len(self.sub_ids) + 1}'
            self.new_sub.append(f'[sub_resource type="{kind}" id="{self.sub_ids[kind, body]}"]\n{body}\n')
        return f'SubResource("{self.sub_ids[kind, body]}")'

    def gradient(self, reference):
        return self.add_sub('GradientTexture1D', [f'gradient = {reference}', 'width = 128'])

    def curve(self, reference):
        return self.add_sub('CurveTexture', ['width = 128', 'texture_mode = 1', f'curve = {reference}'])

    def material(self, reference, trail=None):
        """trail: of a ribbon, the ids of its gradients by shader parameter."""
        key = re.search(r'"([^"]+)"', reference)[1]
        path = self.ext[key][1]
        source = pathlib.Path(path.removeprefix(RES))
        text = source.read_text()
        if 'VFX/Particle.gdshader"' not in text:
            return reference   # a mesh's own shader works for both
        is_trail = trail is not None
        shader = 'GpuParticleTrail.gdshader' if is_trail else 'GpuParticle.gdshader'
        text = text.replace('VFX/Particle.gdshader"', f'VFX/{shader}"')
        target = source.with_name(source.stem + ('-GpuTrail' if is_trail else '-Gpu') + '.tres')
        if is_trail:
            subs, lines = '', []
            for number, (parameter, key) in enumerate(trail.items(), 1):
                gradient = next(b for b in self.blocks if b.startswith(f'[sub_resource type="Gradient" id="{key}"]')).split('\n', 1)[1].strip()
                subs += f'[sub_resource type="Gradient" id="Gradient_{number}"]\n{gradient}\n\n[sub_resource type="GradientTexture1D" id="Texture_{number}"]\ngradient = SubResource("Gradient_{number}")\n\n'
                lines.append(f'shader_parameter/{parameter} = SubResource("Texture_{number}")')
            text = text.replace('[resource]', subs + '[resource]', 1).rstrip('\n') + '\n' + '\n'.join(lines) + '\n'
        if target.exists() and target.read_text() != text:
            raise SystemExit(f'{target} exists with other values')
        target.write_text(text)
        return self.add_ext('Material', RES + target.as_posix())


def convert(scene, block):
    head, *lines = block.rstrip('\n').split('\n')
    p = dict(re.match(r'(\S+) = (.*)', l).groups() for l in lines if l)
    get = lambda name, default: p.get(name, default)
    f = lambda name, default: float(get(name, default))
    looping = get('Looping', 'false') == 'true'
    life = numbers(get('Lifetime', 'Vector2(1, 1)'))
    speed = numbers(get('Speed', 'Vector2(0, 0)'))
    size = numbers(get('Size', 'Vector2(1, 1)'))
    delay, duration, rate, per_meter = f('StartDelay', 0), f('Duration', 1), f('RateOverTime', 0), f('RateOverDistance', 0)
    times, counts = numbers(get('BurstTimes', '()')), [int(x) for x in numbers(get('BurstCounts', '()'))]
    render = int(get('Render', '0'))
    if render == 4:
        if speed != [0, 0] or any(k in p for k in ('VelocityMin', 'VelocityMax', 'OrbitalY', 'Radial', 'Gravity', 'NoiseStrength')):
            raise SystemExit(f'{scene.path}: {head}: a system with only a trail')
        print(f'  left out, draws nothing: {head}')
        return None   # the trail of a particle that stands still has no length
    shader = {}   # process parameters
    note = []

    repeating = looping and bool(times)
    if repeating:
        if rate or per_meter or len(times) > 1:
            raise SystemExit(f'{scene.path}: {head}: a looping burst with more than that')
        # As many groups of particles as bursts can live at once.
        trail_time = f('TrailLifetime', 0) * sum(life) / 2 + 0.05 if 'TrailMaterial' in p else 0
        groups = math.ceil((life[1] + 2 * trail_time) / duration - 1e-6)
        if groups > 4:
            raise SystemExit(f'{scene.path}: {head}: more than 4 bursts live at once')
        amount, lifetime = counts[0] * groups, 3600
        shader['burst_count'] = str(groups)
        shader['burst_times'] = 'PackedFloat32Array(' + ', '.join(num(times[0] + g * duration if g < groups else 0) for g in range(4)) + ')'
        shader['burst_sizes'] = 'PackedInt32Array(' + ', '.join(str(counts[0] if g < groups else 0) for g in range(4)) + ')'
        shader['loop_period'] = num(groups * duration)
        if trail_time:
            shader['loop_trail'] = num(trail_time)
    elif looping:
        slots = rate
        if per_meter:
            slots = math.ceil(rate + per_meter * MAX_SPEED)
        lifetime, amount = life[1], max(1, math.ceil(slots * life[1]))
        shader.update(one_shot='false', rate=num(rate), slots=num(amount / lifetime))
    else:
        if per_meter:
            raise SystemExit(f'{scene.path}: {head}: emission per meter without looping is not converted yet')
        amount = sum(counts) + int(rate * duration + 1e-4)
        lifetime = delay + (duration if rate else max(times)) + life[1] + 0.05
        if len(times) > 1 or (times and (rate or times[0] > 0)):
            if len(times) > 4:
                raise SystemExit(f'{scene.path}: {head}: more than 4 bursts')
            shader['burst_count'] = str(len(times))
            shader['burst_times'] = 'PackedFloat32Array(' + ', '.join(num(t) for t in times + [0] * (4 - len(times))) + ')'
            shader['burst_sizes'] = 'PackedInt32Array(' + ', '.join(str(c) for c in counts + [0] * (4 - len(counts))) + ')'
        if rate:
            shader['rate'] = num(rate)
    if delay:
        shader['start_delay'] = num(delay)
    if per_meter:
        shader['rate_over_distance'] = num(per_meter)

    names = dict(Lifetime='lifetime', Speed='speed', Size='size', StretchY='stretch_y', Rotation2D='rotation', MeshTilt='mesh_tilt',
        Shape='shape', ShapeRadius='shape_radius', ShapeThickness='shape_thickness', ShapeAngle='shape_angle', ShapePosition='shape_position',
        ShapeRotation='shape_rotation', ShapeScale='shape_scale', Gravity='gravity', VelocityMin='velocity_min', VelocityMax='velocity_max',
        OrbitalY='orbital', Radial='radial', Drag='drag', SpinMin='spin_min', SpinMax='spin_max', NoiseStrength='noise_strength',
        NoiseFrequency='noise_frequency', NoiseScroll='noise_scroll', LengthScale='length_scale', VelocityScale='velocity_scale',
        AlignToNode='align_to_node', Scaling='scaling')
    for old, new in names.items():
        if old in p:
            shader[new] = p[old]
    if 'Color' in p:
        shader['tint'] = 'Vector4(' + ', '.join(num(x) for x in numbers(p['Color'])) + ')'
    if 'SizeOverLifetime' in p:
        shader['size_curve'] = scene.curve(p['SizeOverLifetime'])
    if 'ColorOverLifetime' in p:
        shader['color_gradient'] = scene.gradient(p['ColorOverLifetime'])
    if render in (1, 2, 3):
        shader['render'] = str(render)
    local = get('WorldSpace', 'true') == 'false'
    if local:
        shader['local_space'] = 'true'
        if get('Scaling', '1') == '0':
            # The billboard ignores the node's scale: put it into the size.
            scale = scene.scale_of(head) * (math.hypot(*numbers(p['transform'])[0:9:3]) if 'transform' in p else 1)
            shader['size'] = f'Vector2({num(size[0] * scale)}, {num(size[1] * scale)})'
    transform = numbers(p['transform']) if 'transform' in p else None
    if transform and get('Scaling', '1') == '1':
        scale = [math.sqrt(sum(transform[r * 3 + c] ** 2 for r in range(3))) for c in range(3)]
        if any(abs(s - 1) > 1e-4 for s in scale):
            shader['local_scale'] = 'Vector3(' + ', '.join(num(s) for s in scale) + ')'

    # How far a particle gets, for the culling: too small a box would hide or stop the system.
    v = max(numbers(get('VelocityMin', '(0)')) + numbers(get('VelocityMax', '(0)')), key=abs)
    t = life[1]
    reach = f('ShapeRadius', 1) * max(numbers(get('ShapeScale', '(1)')), key=abs) + max(map(abs, speed)) * t + abs(v) * 1.7 * t + abs(f('Radial', 0)) * t \
        + 4.9 * abs(f('Gravity', 0)) * t * t + size[1] * 2 * max(1, f('StretchY', 1), f('LengthScale', 1)) + f('NoiseStrength', 0) * 2
    reach += MAX_SPEED * t if per_meter else 2
    reach = math.ceil(reach)
    aabb = f'AABB({-reach}, {-reach}, {-reach}, {2 * reach}, {2 * reach}, {2 * reach})'

    def node(header, transform, parameters, material, mesh, extra):
        out = [header]
        if transform:
            out.append(f'transform = {transform}')
        if material:
            out.append(f'material_override = {material}')
        out += ['cast_shadow = 0', 'sorting_use_aabb_center = false', f'amount = {amount}', f'lifetime = {num(lifetime)}']
        if not looping:
            out.append('one_shot = true')
        if not looping or repeating:
            out.append('explosiveness = 1.0')
        out += extra
        out.append(f'visibility_aabb = {aabb}')
        if local:
            out.append('local_coords = true')
        out.append(f'draw_order = {1 if looping else 0}')
        lines = [f'shader = {scene.add_ext("Shader", VFX + "ParticleProcess.gdshader")}'] + [f'shader_parameter/{k} = {parameters[k]}' for k in sorted(parameters)]
        out += [f'process_material = {scene.add_sub("ShaderMaterial", lines)}', f'draw_pass_1 = {mesh}', f'script = {scene.add_ext("Script", SCRIPTS + "VfxGpuParticles.cs")}']
        return '\n'.join(out) + '\n'

    header = head.replace('type="Node3D"', 'type="GPUParticles3D"')
    trail = None
    if 'TrailMaterial' in p:
        # The ribbon is a system of its own, a child with the same numbers.
        average = sum(life) / 2
        name = re.search(r'name="([^"]+)"', head)[1]
        parent = re.search(r'parent="([^"]+)"', head)[1]
        width = p['TrailWidth']
        ribbon = scene.add_sub('RibbonTrailMesh', ['shape = 0', 'size = 1.0', 'sections = 16', f'section_length = {num(f("TrailLifetime", 0) * average / 16)}', 'section_segments = 2', f'curve = {width}'])
        gradients = {new: re.search(r'"([^"]+)"', p[old])[1] for new, old in (('color_gradient', 'ColorOverLifetime'), ('trail_gradient', 'TrailColor')) if old in p}
        trail_lifetime = f('TrailLifetime', 0) * average
        if not looping:
            lifetime += trail_lifetime
        extra = ['fixed_fps = 60', 'interpolate = false', 'trail_enabled = true', f'trail_lifetime = {num(trail_lifetime)}']
        trail = node(f'[node name="Trail" type="GPUParticles3D" parent="{name if parent == "." else parent + "/" + name}"]', None,
            {k: v for k, v in {**shader, 'render': '4'}.items() if k != 'color_gradient'}, scene.material(p['TrailMaterial'], gradients), ribbon, extra)
    main = None
    if render != 4:
        mesh = p['Mesh'] if render == 3 else scene.add_sub('QuadMesh', [])
        main = node(header, p.get('transform'), shader, scene.material(p['Material']), mesh, ['fixed_fps = 0'])
    return main + ('\n' + trail if trail else '')


MAX_SPEED = 14   # meters per second, a little more than the fastest projectile with an emission per meter


def main():
    for argument in sys.argv[1:]:
        scene = Scene(pathlib.Path(argument))
        old = [k for k, v in scene.ext.items() if v[1] == SCRIPTS + 'VfxParticles.cs']
        done = 0
        for i, block in enumerate(scene.blocks):
            if block.startswith('[node') and any(f'script = ExtResource("{k}")' in block for k in old):
                scene.blocks[i] = convert(scene, block)
                done += 1
        scene.blocks = [b for b in scene.blocks if b is not None]
        text = '\n'.join(scene.blocks)
        body = text.split('[node', 1)[1] + ''.join(scene.new_sub)
        blocks = [b for b in scene.blocks if not (m := re.match(r'\[ext_resource [^\n]*id="([^"]+)"\]', b)) or f'ExtResource("{m[1]}")' in text + body]
        blocks = [b.rstrip('\n') for b in blocks]
        ext = [b for b in blocks if b.startswith('[ext_resource')] + scene.new_ext
        rest = [b for b in blocks[1:] if not b.startswith('[ext_resource')]
        first_node = next(i for i, b in enumerate(rest) if b.startswith('[node'))
        # After the scene's own sub-resources, which the new ones refer to.
        rest[first_node:first_node] = [b.rstrip('\n') for b in scene.new_sub]
        blocks = [blocks[0], '\n'.join(ext)] + rest
        result = '\n\n'.join(blocks) + '\n'
        # Gradients that only a trail used are in its material now.
        for kind, key in re.findall(r'\[sub_resource type="(\w+)" id="([^"]+)"\]', result):
            if f'SubResource("{key}")' not in result:
                result = re.sub(rf'\[sub_resource type="{kind}" id="{re.escape(key)}"\]\n.*?\n\n(?=\[)', '', result, flags=re.S)
        scene.path.write_text(result)
        print(f'{scene.path}: {done} systems')


main()
