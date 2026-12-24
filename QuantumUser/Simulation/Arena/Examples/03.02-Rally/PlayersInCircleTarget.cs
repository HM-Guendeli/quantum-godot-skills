using System;
using System.Collections.Generic;
using UnityEngine.Scripting;
using Quantum.Addons.Skills;
using Quantum.Physics3D;

namespace Quantum
{
    [Serializable][Preserve]
    public unsafe class PlayersInCircleTarget : EntitiesInCircleTarget
    {
        public override void GetEditorInfo(List<SkillModuleInfo> info)
        {
            info.Add(new SkillModuleInfo("◯", "Targeting Players in Circle"));
        }

        protected override bool IsValidTarget(Frame frame, SourceRef origin, Hit3D hit)
        {
            if (frame.Unsafe.TryGetPointer(hit.Entity, out Attributes* attributes) == false || attributes->IsAlive == false)
                return false;

            return frame.Has<PlayerData>(hit.Entity);
        }
    }
}
