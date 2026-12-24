using System;
using System.Collections.Generic;
using UnityEngine.Scripting;
using Quantum.Addons.Skills;

namespace Quantum
{
    /// <summary>
    /// Makes the targets move to the aim position of the skill. The targets need a <see cref="MoveToTarget"/> component.
    /// </summary>
    [Serializable][Preserve]
    public unsafe class SetMoveTargetPositionEffect : SkillEffect
    {
        internal override void Process(Frame frame, SourceRef source, List<TargetRef> targets)
        {
            if (source.IsSkill == false)
                return;
            if (Skill.TryGetSkillData(frame, source.Skill, out SkillAim* aim) == false)
                return;

            foreach (TargetRef target in targets)
            {
                if (frame.Unsafe.TryGetPointer(target, out MoveToTarget* moveToTarget))
                {
                    moveToTarget->TargetPosition = aim->Position;
                    moveToTarget->HasTarget      = true;
                }
            }
        }
    }
}
