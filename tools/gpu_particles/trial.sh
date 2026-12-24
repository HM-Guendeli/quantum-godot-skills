#!/bin/sh
# Converts the scenes of the trial from the originals in Arena/VfxCompare/Old.
E=Arena/Examples; O=Arena/VfxCompare/Old
rm -f $E/*/*/Materials/*-Gpu.tres $E/*/*/Materials/*-GpuTrail.tres
for d in 01-Basics/01.01-Slash/Slash-VFX-Activated 04-Projectiles/04.01-Fireball/Fireball-VFX-Flight 04-Projectiles/04.01-Fireball/Fireball-VFX-Impact 02-Skills/02.09-BattleTrance/BattleTrance-VFX-Activated; do
  cp $O/$(basename $d).tscn $E/$d.tscn
  python3 tools/gpu_particles/convert.py $E/$d.tscn || exit 1
done
