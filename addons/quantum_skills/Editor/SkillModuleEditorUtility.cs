#if TOOLS
namespace Quantum.Addons.Skills.Editor
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.Reflection;

    /// <summary>
    /// Editor helper methods for skill modules. Unity's file, only the namespace, the field rules and the constant for the symbol differ.
    /// </summary>
    public unsafe static partial class SkillModuleEditorUtility
    {
        /// <summary>Symbol of the warnings about empty required fields.</summary>
        public const string WARNING_SYMBOL = "⚠";

        private static readonly List<SkillModuleInfo>         _warningsCache       = new List<SkillModuleInfo>();
        private static readonly Dictionary<Type, FieldInfo[]> _declaredFieldsCache = new Dictionary<Type, FieldInfo[]>();
        private static readonly Dictionary<Type, bool>        _overridesInfoCache  = new Dictionary<Type, bool>();
        private static readonly ColorRGBA                     _warningColor        = new ColorRGBA(255, 215, 0);

        /// <summary>
        /// Collects the info symbols of a skill module and of the modules nested in the fields its type declares.
        /// Nested modules are skipped if the type overrides <see cref="SkillModule.GetEditorInfo"/>.
        /// Warnings about empty <see cref="RequiredAttribute"/> fields are placed first.
        /// </summary>
        /// <param name="module">Module instance to inspect.</param>
        /// <param name="info">List the symbols are added to.</param>
        public static void GetModuleInfo(SkillModule module, List<SkillModuleInfo> info)
        {
            if (module == null)
                return;

            int startIndex = info.Count;
            _warningsCache.Clear();

            GetModuleInfoRecursive(module, info, _warningsCache);

            if (_warningsCache.Count > 0)
            {
                info.InsertRange(startIndex, _warningsCache);
            }
        }

        private static void GetModuleInfoRecursive(SkillModule module, List<SkillModuleInfo> info, List<SkillModuleInfo> warnings)
        {
            if (module == null)
                return;

            module.GetEditorInfo(info);

            Type type = module.GetType();
            bool overrides = OverridesGetEditorInfo(type);

            FieldInfo[] fields = GetDeclaredFields(type);
            for (int i = 0, count = fields.Length; i < count; ++i)
            {
                FieldInfo field = fields[i];
                object    value = field.GetValue(module);

                if (field.IsDefined(typeof(RequiredAttribute)))
                {
                    Type fieldType = field.FieldType;
                    bool isCollection = fieldType.IsArray || (fieldType.IsGenericType && fieldType.GetGenericTypeDefinition() == typeof(List<>));

                    if (isCollection)
                    {
                        IList list = value as IList;
                        if (list == null || list.Count == 0)
                        {
                            warnings.Add(new SkillModuleInfo(WARNING_SYMBOL, $"Empty {field.Name} (Required)", _warningColor));
                        }
                        else
                        {
                            for (int j = 0, listCount = list.Count; j < listCount; ++j)
                            {
                                if (list[j] == null)
                                {
                                    warnings.Add(new SkillModuleInfo(WARNING_SYMBOL, $"Null Entries In {field.Name}", _warningColor));
                                    break;
                                }
                            }
                        }
                    }
                    else
                    {
                        object defaultValue = fieldType.IsValueType ? Activator.CreateInstance(fieldType) : null;
                        if (Equals(value, defaultValue))
                        {
                            warnings.Add(new SkillModuleInfo(WARNING_SYMBOL, $"Missing {field.Name} (Required)", _warningColor));
                        }
                    }
                }

                if (overrides)
                    continue;
                if (value == null)
                    continue;

                if (value is SkillModule subModule)
                {
                    GetModuleInfoRecursive(subModule, info, warnings);
                }
                else if (value is IList list)
                {
                    for (int j = 0, listCount = list.Count; j < listCount; ++j)
                    {
                        if (list[j] is SkillModule listSubModule)
                        {
                            GetModuleInfoRecursive(listSubModule, info, warnings);
                        }
                    }
                }
            }
        }

        private static bool OverridesGetEditorInfo(Type type)
        {
            if (_overridesInfoCache.TryGetValue(type, out bool cached))
                return cached;

            MethodInfo method = type.GetMethod(nameof(SkillModule.GetEditorInfo), BindingFlags.Public | BindingFlags.Instance, null, new[] { typeof(List<SkillModuleInfo>) }, null);

            bool overrides = method != null && method.DeclaringType == type;
            _overridesInfoCache[type] = overrides;
            return overrides;
        }

        private static FieldInfo[] GetDeclaredFields(Type type)
        {
            if (_declaredFieldsCache.TryGetValue(type, out FieldInfo[] cached))
                return cached;

            List<FieldInfo> fields = new List<FieldInfo>();
            foreach (FieldInfo field in type.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                if (SerializedFields.IsSerialized(field) == false)
                    continue;

                if (field.IsDefined(typeof(RequiredAttribute)))
                {
                    fields.Add(field);
                    continue;
                }

                Type fieldType = field.FieldType;
                if (typeof(SkillModule).IsAssignableFrom(fieldType))
                {
                    fields.Add(field);
                }
                else if (fieldType.IsArray && typeof(SkillModule).IsAssignableFrom(fieldType.GetElementType()))
                {
                    fields.Add(field);
                }
                else if (fieldType.IsGenericType && fieldType.GetGenericTypeDefinition() == typeof(List<>) && typeof(SkillModule).IsAssignableFrom(fieldType.GetGenericArguments()[0]))
                {
                    fields.Add(field);
                }
            }

            FieldInfo[] result = fields.ToArray();
            _declaredFieldsCache[type] = result;
            return result;
        }
    }
}
#endif
