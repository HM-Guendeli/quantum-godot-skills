using UnityEngine;
using Photon.Deterministic;

namespace Quantum.Addons.Skills
{
    public partial class SkillConfig
    {
        // Quantum Godot: these view-only fields exist outside Unity too, with paths and names in place of Unity objects,
        // so the codec stores them. The simulation never reads them.
        /// <summary>
        /// Animation the character plays when the skill is triggered. It is held while the skill is activating.
        /// </summary>
        [InspectorTooltip]
#if QUANTUM_UNITY
        public AnimationClip TriggerAnimation;
#else
        [AnimationName]
        public string TriggerAnimation;   // name in the character's animation library
#endif

        /// <summary>
        /// Animation the character plays while the skill is active, for example a channeled spell.
        /// </summary>
        [InspectorTooltip]
#if QUANTUM_UNITY
        public AnimationClip ActiveAnimation;
#else
        [AnimationName]
        public string ActiveAnimation;   // name in the character's animation library
#endif

        /// <summary>
        /// Radius of the circle image shown on the ground while the player aims the skill, in meters.
        /// </summary>
        [InspectorTooltip]
        public float AimRadius = 1.0f;

        /// <summary>
        /// Icon of the skill in the UI: the skill bar, the skill picker and the cast bars.
        /// </summary>
        [InspectorTooltip]
#if QUANTUM_UNITY
        public Texture Icon;
#else
        [ResourcePath("Texture2D")]
        public string Icon;   // "res://" or "uid://" path of the texture
#endif

        /// <summary>
        /// Name of the skill shown in the UI.
        /// </summary>
        [InspectorTooltip]
        public string DisplayName;

        /// <summary>
        /// Description of the skill shown in its tooltip in the UI.
        /// </summary>
        [InspectorTooltip]
#if QUANTUM_UNITY
        [TextArea(2, 6)]
#endif
        public string Tooltip;

        public bool IsStance  => Group == (int)ESkillGroup.Stance;
        public bool IsPassive => AutoActivate && Duration < 0;

        /// <summary>
        /// The sample sets default global cooldown to 0.5s.
        /// This is a project-wide override.
        /// </summary>
        static partial void GetDefaultGlobalCooldown(ref FP globalCooldown)
        {
            globalCooldown = FP._0_50;
        }
    }
}
