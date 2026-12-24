#if TOOLS
namespace Quantum.Addons.Skills.Editor
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.Reflection;
    using Godot;

    /// <summary>
    /// The C# field behind an inspector property of a Quantum asset or component list, for example <c>Actions/0/Effect/Amount</c>.
    /// </summary>
    internal readonly struct SkillFieldPath
    {
        private const BindingFlags MEMBER_FLAGS = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly;
        private const int          MAX_DEPTH    = 8;

        /// <summary>Object that holds the field.</summary>
        public readonly object Owner;

        /// <summary>The field. For an array element it is the field of the array.</summary>
        public readonly FieldInfo Field;

        /// <summary>Value of the field, or the array element.</summary>
        public readonly object Value;

        /// <summary>Index of the array element, -1 if the property is not one.</summary>
        public readonly int Index;

        /// <summary>The property selects the type of a serialized reference.</summary>
        public readonly bool IsType;

        private SkillFieldPath(object owner, FieldInfo field, object value, int index, bool isType)
        {
            Owner  = owner;
            Field  = field;
            Value  = value;
            Index  = index;
            IsType = isType;
        }

        /// <summary>Type the field, or the elements of its array, are declared with.</summary>
        public Type DeclaredType => GetElementType(Field.FieldType) ?? Field.FieldType;

        /// <summary>
        /// Finds the field of a property. Returns false for properties that are not a field, such as an array count.
        /// </summary>
        public static bool TryResolve(GodotObject edited, string path, out SkillFieldPath result)
        {
            result = default;

            string[] tokens = path.Split('/');
            object   owner;
            int      i = 0;

            if (edited is QuantumAsset asset)
            {
                owner = asset.Object;
            }
            else if (edited is QuantumComponentList list && tokens.Length > 2 && tokens[0] == nameof(QuantumComponentList.Components) && TryGetElement(list.Components, tokens[1], out _, out owner))
            {
                i = 2;
            }
            else
            {
                return false;
            }

            while (owner != null)
            {
                FieldInfo field = FindField(owner.GetType(), tokens[i++]);
                if (field == null)
                    return false;

                object value = field.GetValue(owner);
                int    index = -1;

                if (i < tokens.Length && GetElementType(field.FieldType) != null)
                {
                    if (TryGetElement(value as IList, tokens[i++], out index, out value) == false || i == tokens.Length)
                        return false;
                }

                bool isType = i == tokens.Length - 1 && tokens[i] == AssetPropertyCodec.TypeToken;
                if (isType || i == tokens.Length)
                {
                    result = new SkillFieldPath(owner, field, value, index, isType);
                    return true;
                }

                owner = value;
            }

            return false;
        }

        /// <summary>
        /// Evaluates the conditions of <see cref="EnableIfAttribute"/>, including those of the field it refers to.
        /// </summary>
        public bool IsEnabled()
        {
            FieldInfo         field    = Field;
            EnableIfAttribute enableIf = field.GetCustomAttribute<EnableIfAttribute>();

            for (int i = 0; i < MAX_DEPTH && enableIf != null; ++i)
            {
                if (TryGetBool(Owner, enableIf.MemberName, out bool value) && value != enableIf.TargetValue)
                    return false;

                field    = FindField(Owner.GetType(), enableIf.MemberName);
                enableIf = field?.GetCustomAttribute<EnableIfAttribute>();
            }

            return true;
        }

        /// <summary>
        /// Evaluates the conditions of <see cref="VisibleIfAttribute"/> and the toggles of <see cref="ToggleableFieldsAttribute"/>.
        /// </summary>
        public bool IsVisible()
        {
            SkillFieldsToggle toggle = SkillFieldsToggle.Get(Field);
            if (toggle != null && toggle.IsEnabled(Owner) == false)
                return false;

            FieldInfo          field     = Field;
            VisibleIfAttribute visibleIf = field.GetCustomAttribute<VisibleIfAttribute>();

            for (int i = 0; i < MAX_DEPTH && visibleIf != null; ++i)
            {
                if (TryGetBool(Owner, visibleIf.MemberName, out bool value) && value != visibleIf.TargetValue)
                    return false;

                field     = FindField(Owner.GetType(), visibleIf.MemberName);
                visibleIf = field?.GetCustomAttribute<VisibleIfAttribute>();
            }

            return true;
        }

        /// <summary>
        /// Finds a field of a type or its base types.
        /// </summary>
        public static FieldInfo FindField(Type type, string name)
        {
            for (; type != null; type = type.BaseType)
            {
                FieldInfo field = type.GetField(name, MEMBER_FLAGS);
                if (field != null)
                    return field;
            }

            return null;
        }

        /// <summary>
        /// Returns the element type of an array or a list, or null.
        /// </summary>
        public static Type GetElementType(Type type)
        {
            if (type.IsArray)
                return type.GetElementType();

            return type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>) ? type.GetGenericArguments()[0] : null;
        }

        private static bool TryGetElement(IList list, string token, out int index, out object element)
        {
            element = null;

            if (int.TryParse(token, out index) == false || list == null || index < 0 || index >= list.Count)
                return false;

            element = list[index];
            return true;
        }

        private static bool TryGetBool(object owner, string name, out bool value)
        {
            value = false;

            for (Type type = owner.GetType(); type != null; type = type.BaseType)
            {
                object result = type.GetField(name, MEMBER_FLAGS)?.GetValue(owner)
                    ?? type.GetProperty(name, MEMBER_FLAGS)?.GetValue(owner)
                    ?? type.GetMethod(name, MEMBER_FLAGS, null, Type.EmptyTypes, null)?.Invoke(owner, null);

                if (result is bool boolean)
                {
                    value = boolean;
                    return true;
                }
            }

            return false;
        }
    }
}
#endif
