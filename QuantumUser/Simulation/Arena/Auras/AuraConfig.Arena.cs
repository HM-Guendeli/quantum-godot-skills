using UnityEngine;

namespace Quantum.Addons.Skills
{
    public partial class AuraConfig
    {
        // Quantum Godot: these view-only fields exist outside Unity too, with paths and names in place of Unity objects,
        // so the codec stores them. The simulation never reads them.
        /// <summary>
        /// Icon of the aura shown in the list of active player auras.
        /// </summary>
        [InspectorTooltip]
#if QUANTUM_UNITY
        public Texture Icon;
#else
        [ResourcePath("Texture2D")]
        public string Icon;   // "res://" or "uid://" path of the texture
#endif

        /// <summary>
        /// True if the aura is harmful. Buffs and Debuffs have different visual.
        /// </summary>
        [InspectorTooltip]
        public bool IsDebuff;

        /// <summary>
        /// Name of the aura shown in the UI.
        /// </summary>
        [InspectorTooltip]
        public string DisplayName;

        /// <summary>
        /// Description of the aura shown in its tooltip in the UI.
        /// </summary>
        [InspectorTooltip]
#if QUANTUM_UNITY
        [TextArea(2, 6)]
#endif
        public string Tooltip;
    }
}
