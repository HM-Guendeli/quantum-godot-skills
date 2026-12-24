using System;
using System.Collections.Generic;
using UnityEngine.Scripting;
using Photon.Deterministic;
using Quantum.Addons.Skills;

namespace Quantum
{
    /// <summary>
    /// Selects the aim position of the skill, rotated to the facing of the owner.
    /// </summary>
    [Serializable][Preserve]
    public unsafe class AimLocationTarget : SkillTarget
    {
        /// <summary>
        /// Offset from the aim position, rotated by the facing of the owner. With an offset, the location faces the aim position.
        /// </summary>
        [InspectorTooltip]
        public FPVector3 Offset;

        public override void GetEditorInfo(List<SkillModuleInfo> info)
        {
            info.Add(new SkillModuleInfo("\u2316", "Targeting Aim Location"));
        }

        public override bool FindTargets(Frame frame, SourceRef origin, List<TargetRef> targets)
        {
            EntityRef owner = origin.Entity;

            if (origin.IsSkill == false)
                return false;
            if (Skill.TryGetSkillData(frame, origin.Skill, out SkillAim* aim) == false)
                return false;
            if (frame.Unsafe.TryGetPointer(owner, out Transform3D* transform) == false)
                return false;

            FPQuaternion yaw = transform->Rotation;

            if (frame.Unsafe.TryGetPointer(owner, out ArenaMovement* movement))
            {
                yaw = movement->YawRotation;
            }

            Transform3D location = default;
            location.Position = aim->Position + yaw * Offset;
            location.Rotation = Offset != default ? FPQuaternion.LookRotation(aim->Position - location.Position) : yaw;

            targets.Add(location);

            return true;
        }
    }
}
