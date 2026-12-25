#if TOOLS
namespace Quantum.Addons.Skills.Editor
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Reflection;
    using Godot;

    /// <summary>
    /// Finds mistakes in all Quantum assets with skill modules or view objects: skills, auras, projectiles and zones. It reads the attributes of the fields, like the inspector. Main thread.
    /// </summary>
    internal static class SkillValidator
    {
        /// <summary>
        /// Checks the assets of the index. Assets that are open in the editor are checked with their unsaved changes.
        /// </summary>
        /// <param name="index">Asset index of the project.</param>
        /// <param name="assetCount">Number of assets that were checked.</param>
        public static List<Problem> Validate(QuantumAssetIndex index, out int assetCount)
        {
            List<Problem> problems = new List<Problem>();
            HashSet<long> guids    = new HashSet<long>(index.AssetGuids.Concat(index.ViewGuids).Concat(index.MapGuids));

            assetCount = 0;

            foreach (string path in index.AssetFiles.Where(path => path.EndsWith(".tres", StringComparison.Ordinal)).Distinct().OrderBy(path => path, StringComparer.Ordinal))
            {
                if (ResourceLoader.Exists(path) == false)
                    continue;

                // Not into the cache, see QuantumAssetIndexReader.
                bool     isCached = ResourceLoader.HasCached(path);
                Resource resource = isCached ? ResourceLoader.GetCachedRef(path) : ResourceLoader.Load(path, cacheMode: ResourceLoader.CacheMode.Ignore);

                if (resource is QuantumAsset asset && asset.Object != null && IsSkillAsset(asset.Object.GetType()))
                {
                    ++assetCount;
                    Validate(asset, path, guids, problems);
                }

                if (isCached == false)
                {
                    resource?.Dispose();
                }
            }

            return problems;
        }

        /// <summary>
        /// Checks one asset.
        /// </summary>
        public static void Validate(QuantumAsset asset, string assetPath, HashSet<long> guids, List<Problem> problems)
        {
            List<SkillModuleInfo> info = new List<SkillModuleInfo>();

            foreach (Godot.Collections.Dictionary property in asset.GetPropertyList())
            {
                string name = property["name"].AsString();

                if ((property["usage"].AsInt64() & (long)PropertyUsageFlags.Storage) == 0 || SkillFieldPath.TryResolve(asset, name, out SkillFieldPath path) == false)
                    continue;

                if (path.IsType)
                {
                    ValidateModule(name, path);
                    continue;
                }

                // A field that the inspector hides or disables has no effect.
                if (path.IsVisible() == false || path.IsEnabled() == false)
                    continue;

                if (path.Value is string text)
                {
                    ValidateText(name, path.Field, text);
                }
                else if (TryGetGuid(path, out long guid) && guid != 0 && guids.Contains(guid) == false)
                {
                    Add(name, $"The asset {new AssetGuid(guid)} does not exist");
                }
            }

            void ValidateModule(string name, SkillFieldPath path)
            {
                if (path.Value == null)
                {
                    if (path.Index >= 0)
                    {
                        Add(name, "The entry is empty");
                    }

                    return;
                }

                // Reports its nested modules too.
                if (path.Owner is SkillModule || path.Value is not SkillModule module)
                    return;

                info.Clear();
                SkillModuleEditorUtility.GetModuleInfo(module, info);

                foreach (SkillModuleInfo warning in info.Where(entry => entry.Symbol == SkillModuleEditorUtility.WARNING_SYMBOL))
                {
                    Add(name, $"{warning.Tooltip}: {SkillModuleUtility.GetModuleDescription(module)}");
                }
            }

            void ValidateText(string name, FieldInfo field, string text)
            {
                bool   isScene = SkillsInspectorPlugin.IsViewObjectScene(field);
                string type    = isScene ? nameof(PackedScene) : field.GetCustomAttribute<ResourcePathAttribute>()?.Type;

                if (type != null)
                {
                    if (text.Length == 0)
                    {
                        Add(name, isScene ? "No scene" : $"No {field.Name.ToLowerInvariant()}", isScene);
                    }
                    else if (SkillResourcePathProperty.Load(text, type) == null)
                    {
                        Add(name, $"Not a {type}, or the file does not exist: {text}");
                    }
                }
                else if (field.IsDefined(typeof(AnimationNameAttribute)) && text.Length > 0)
                {
                    string characters = string.Join(", ", SkillAnimations.GetCharactersWithout(text).Select(character => character.Name));

                    if (characters.Length > 0)
                    {
                        Add(name, $"\"{text}\" is not an animation of {characters}");
                    }
                }
            }

            void Add(string property, string message, bool isError = true)
            {
                string suffix = "/" + AssetPropertyCodec.TypeToken;
                problems.Add(new Problem(assetPath, property.EndsWith(suffix, StringComparison.Ordinal) ? property.Substring(0, property.Length - suffix.Length) : property, message, isError));
            }
        }

        private static bool IsSkillAsset(Type type)
        {
            return SerializedFields.Of(type).Any(field =>
            {
                Type fieldType = SkillFieldPath.GetElementType(field.FieldType) ?? field.FieldType;
                return typeof(SkillModule).IsAssignableFrom(fieldType) || fieldType == typeof(SkillViewObject) || fieldType == typeof(AuraViewObject);
            });
        }

        private static bool TryGetGuid(SkillFieldPath path, out long guid)
        {
            guid = 0;

            switch (path.Value)
            {
                case AssetGuid value:
                    guid = value.Value;
                    return true;
                case AssetRef value:
                    guid = value.Id.Value;
                    return true;
            }

            Type type = path.Value?.GetType();
            if (type == null || type.IsGenericType == false || type.GetGenericTypeDefinition() != typeof(AssetRef<>))
                return false;

            guid = ((AssetGuid)type.GetField(nameof(AssetRef.Id)).GetValue(path.Value)).Value;
            return true;
        }

        /// <summary>A mistake in an asset. A warning is something that can be on purpose.</summary>
        internal readonly record struct Problem(string AssetPath, string Property, string Message, bool IsError);
    }
}
#endif
