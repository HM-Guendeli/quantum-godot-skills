namespace Quantum.Addons.Skills
{
    /// <summary>
    /// Symbol shown next to a skill module in the inspector, see <see cref="SkillModule.GetEditorInfo"/>.
    /// </summary>
    public readonly struct SkillModuleInfo
    {
        /// <summary>
        /// Text of the symbol, usually a single character.
        /// </summary>
        public readonly string Symbol;

        /// <summary>
        /// Tooltip shown for the symbol.
        /// </summary>
        public readonly string Tooltip;

        /// <summary>
        /// Color of the symbol.
        /// </summary>
        public readonly ColorRGBA Color;

        /// <summary>
        /// Creates a white symbol.
        /// </summary>
        /// <param name="symbol">Text of the symbol.</param>
        /// <param name="tooltip">Tooltip shown for the symbol.</param>
        public SkillModuleInfo(string symbol, string tooltip) : this(symbol, tooltip, ColorRGBA.White)
        {
        }

        /// <summary>
        /// Creates a symbol with a custom color.
        /// </summary>
        /// <param name="symbol">Text of the symbol.</param>
        /// <param name="tooltip">Tooltip shown for the symbol.</param>
        /// <param name="color">Color of the symbol.</param>
        public SkillModuleInfo(string symbol, string tooltip, ColorRGBA color)
        {
            Symbol  = symbol;
            Tooltip = tooltip;
            Color   = color;
        }
    }
}
