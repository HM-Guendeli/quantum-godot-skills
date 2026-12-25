#if TOOLS
namespace Quantum.Addons.Skills.Editor
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Godot;

    /// <summary>
    /// The animations of the characters, for the fields with an <see cref="AnimationNameAttribute"/>. Read from the scenes in the project setting once, until a file changes. Main thread.
    /// </summary>
    internal static class SkillAnimations
    {
        public const string SETTING = "quantum_skills/inspector/character_scenes";

        private static List<Character> _characters;
        private static string          _scenes;

        /// <summary>
        /// The characters with their animations. Empty if the project setting names no scene that has any.
        /// </summary>
        public static IReadOnlyList<Character> Characters
        {
            get
            {
                string[] paths  = ProjectSettings.GetSetting(SETTING, Array.Empty<string>()).AsStringArray();
                string   scenes = string.Join("\n", paths);

                if (_characters == null || _scenes != scenes)
                {
                    _scenes     = scenes;
                    _characters = paths.Where(path => path.Length > 0).Select(Load).Where(character => character != null).ToList();
                }

                return _characters;
            }
        }

        /// <summary>Adds the project setting.</summary>
        public static void AddSetting()
        {
            if (ProjectSettings.HasSetting(SETTING) == false)
            {
                ProjectSettings.SetSetting(SETTING, Array.Empty<string>());
            }

            ProjectSettings.SetInitialValue(SETTING, Array.Empty<string>());
            ProjectSettings.SetAsBasic(SETTING, true);
            ProjectSettings.AddPropertyInfo(new Godot.Collections.Dictionary
            {
                { "name", SETTING },
                { "type", (int)Variant.Type.PackedStringArray },
                { "hint", (int)PropertyHint.TypeString },
                { "hint_string", $"{(int)Variant.Type.String}/{(int)PropertyHint.File}:*.tscn,*.scn" },
            });
        }

        /// <summary>Forgets the animations, so the next use reads them again.</summary>
        public static void Clear()
        {
            _characters = null;
        }

        /// <summary>Returns the characters that do not have an animation.</summary>
        public static IEnumerable<Character> GetCharactersWithout(string animation)
        {
            return Characters.Where(character => character.Libraries.Values.All(names => names.Contains(animation) == false));
        }

        private static Character Load(string path)
        {
            // Not from the cache: the scene can hold resources with C# scripts, see QuantumAssetIndexReader.
            using PackedScene scene = ResourceLoader.Exists(path) ? ResourceLoader.Load(path, cacheMode: ResourceLoader.CacheMode.Ignore) as PackedScene : null;

            Node root = scene?.Instantiate();
            if (root == null)
            {
                GD.PushWarning($"Quantum Skills: the character scene \"{path}\" in the project setting {SETTING} does not load.");
                return null;
            }

            Character character = new Character { Name = ResourceUid.EnsurePath(path).GetFile().GetBaseName() };

            foreach (AnimationPlayer player in root.FindChildren("*", nameof(AnimationPlayer), true, false).OfType<AnimationPlayer>())
            {
                foreach (StringName library in player.GetAnimationLibraryList())
                {
                    if (character.Libraries.TryGetValue(library, out SortedSet<string> names) == false)
                    {
                        names = new SortedSet<string>(StringComparer.Ordinal);
                        character.Libraries.Add(library, names);
                    }

                    names.UnionWith(player.GetAnimationLibrary(library).GetAnimationList().Select(name => name.ToString()).Where(name => name != "RESET"));
                }
            }

            root.Free();
            return character.Libraries.Values.Any(names => names.Count > 0) ? character : null;
        }

        /// <summary>A character scene with the names of its animations.</summary>
        internal sealed class Character
        {
            public string Name;

            public readonly SortedDictionary<string, SortedSet<string>> Libraries = new SortedDictionary<string, SortedSet<string>>(StringComparer.Ordinal);
        }
    }
}
#endif
