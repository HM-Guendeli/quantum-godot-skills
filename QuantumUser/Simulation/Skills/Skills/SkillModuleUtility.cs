namespace Quantum.Addons.Skills
{
    using System;
    using System.Reflection;
    using System.Text;
    using Quantum;

    /// <summary>
    /// Helper methods that provide display names of skill modules, assets and components for the inspector and debug output.
    /// </summary>
    public unsafe static partial class SkillModuleUtility
    {
#if !QUANTUM_UNITY
        // Quantum Godot: the Godot editor plugin sets this, so descriptions show asset names. Null in games: the guid is shown.
        public static Func<AssetGuid, string> AssetNameProvider;
#endif

        /// <summary>
        /// Returns the display name of a module type.
        /// Uses the name from <see cref="SkillModuleNameAttribute"/>, otherwise the type name split into words without the <c>Action</c>, <c>Condition</c>, <c>Effect</c> or <c>Target</c> suffix.
        /// </summary>
        /// <param name="type">Type of the module.</param>
        /// <returns>Display name of the module type.</returns>
        public static string GetModuleTypeDisplayName(Type type)
        {
            SkillModuleNameAttribute attribute = type.GetCustomAttribute<SkillModuleNameAttribute>();
            if (attribute != null && string.IsNullOrWhiteSpace(attribute.Name) == false)
                return attribute.Name;

            return BeautifyTypeName(type);
        }

        /// <summary>
        /// Returns the description of a module. Uses <see cref="SkillModule.GetDescription"/>, otherwise the display name of the module type. Returns "None" for null.
        /// </summary>
        /// <param name="module">Module to describe.</param>
        /// <returns>Description of the module.</returns>
        public static string GetModuleDescription(SkillModule module)
        {
            if (module == null)
                return "None";

            string moduleDescription = module.GetDescription();
            if (string.IsNullOrEmpty(moduleDescription) == false)
                return moduleDescription;

            return GetModuleTypeDisplayName(module.GetType());
        }

        /// <summary>
        /// Gets the description of a module. Uses <see cref="SkillModule.GetDescription"/>, otherwise the display name of the module type.
        /// </summary>
        /// <param name="module">Module to describe.</param>
        /// <param name="description">Description of the module, or "None" if the module is null.</param>
        /// <returns>False if the module is null.</returns>
        public static bool TryGetModuleDescription(SkillModule module, out string description)
        {
            if (module == null)
            {
                description = "None";
                return false;
            }

            string moduleDescription = module.GetDescription();
            if (string.IsNullOrEmpty(moduleDescription) == false)
            {
                description = moduleDescription;
                return true;
            }

            description = GetModuleTypeDisplayName(module.GetType());
            return true;
        }

        /// <summary>
        /// Returns the name of an asset. The name is available in the Unity editor only, otherwise the guid of the asset is returned.
        /// </summary>
        /// <param name="asset">Guid of the asset.</param>
        /// <param name="defaultName">Value returned if the guid is invalid.</param>
        /// <returns>Name of the asset, its guid if the name is not available, or <paramref name="defaultName"/> if the guid is invalid.</returns>
        public static string GetAssetName(AssetGuid asset, string defaultName = default)
        {
            if (asset.IsValid == false)
                return defaultName;

#if QUANTUM_UNITY_SIMULATION && UNITY_EDITOR
            if (QuantumUnityDB.TryGetGlobalAssetEditorInstance(new AssetRef(asset), out AssetObject assetObject))
                return assetObject.name;
#endif
#if !QUANTUM_UNITY
            if (TryGetAssetName(asset, out string providedName))
                return providedName;
#endif
            return asset.ToString();
        }

        /// <summary>
        /// Gets the name of an asset. The name is available in the Unity editor only.
        /// </summary>
        /// <param name="asset">Guid of the asset.</param>
        /// <param name="assetName">Name of the asset.</param>
        /// <returns>True if the name was found.</returns>
        public static bool TryGetAssetName(AssetGuid asset, out string assetName)
        {
            assetName = default;

            if (asset.IsValid == false)
                return false;

#if QUANTUM_UNITY_SIMULATION && UNITY_EDITOR
            if (QuantumUnityDB.TryGetGlobalAssetEditorInstance(new AssetRef(asset), out AssetObject assetObject))
            {
                assetName = assetObject.name;
                return true;
            }
#endif
#if !QUANTUM_UNITY
            assetName = AssetNameProvider?.Invoke(asset);
            return string.IsNullOrEmpty(assetName) == false;
#else
            return false;
#endif
        }

        /// <summary>
        /// Gets the type name of a component.
        /// </summary>
        /// <param name="component">Reference to the component type.</param>
        /// <param name="componentName">Name of the component type.</param>
        /// <returns>True if the component type is valid.</returns>
        public static bool TryGetComponentName(ComponentTypeRef component, out string componentName)
        {
            componentName = default;

            if (component.IsValid == false)
                return false;

            int componentIndex = ComponentTypeId.GetComponentIndex(component);
            if (componentIndex < 0 || componentIndex >= ComponentTypeId.Type.Length)
                return false;

            componentName = ComponentTypeId.Type[componentIndex].Name;
            return string.IsNullOrEmpty(componentName) == false;
        }

        private static string BeautifyTypeName(Type type)
        {
            string name = type.Name;

            string suffix = null;

            if (typeof(SkillAction).IsAssignableFrom(type))
            {
                suffix = "Action";
            }
            else if (typeof(SkillCondition).IsAssignableFrom(type))
            {
                suffix = "Condition";
            }
            else if (typeof(SkillEffect).IsAssignableFrom(type))
            {
                suffix = "Effect";
            }
            else if (typeof(SkillTarget).IsAssignableFrom(type))
            {
                suffix = "Target";
            }

            if (suffix != null && name.Length > suffix.Length && name.EndsWith(suffix))
            {
                name = name.Substring(0, name.Length - suffix.Length);
            }

            StringBuilder stringBuilder = new StringBuilder(name.Length + 4);
            for (int i = 0; i < name.Length; ++i)
            {
                char character = name[i];
                if (i > 0 && char.IsUpper(character) && char.IsUpper(name[i - 1]) == false)
                {
                    stringBuilder.Append(' ');
                }

                stringBuilder.Append(character);
            }

            return stringBuilder.ToString();
        }
    }
}
