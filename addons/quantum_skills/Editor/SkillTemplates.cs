#if TOOLS
namespace Quantum.Addons.Skills.Editor
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.RegularExpressions;
    using Godot;

    /// <summary>
    /// Creates the folder of a new skill: an empty skill with an empty effect scene, or a copy of a skill folder of the game with IDs of its own.
    /// The project setting lists the folders to start from. The addon has none, because damage and other effects belong to the game.
    /// </summary>
    internal static class SkillTemplates
    {
        public const string SETTING = "quantum_skills/editor/skill_templates";

        private const string SKILL_SUFFIX = "-Skill";

        private static readonly string[] TEXT_FILES = { ".tres", ".tscn", ".import", ".uid", ".gdshader", ".gdshaderinc" };

        // A class cannot exist twice, and the IDs inside a binary resource cannot be replaced: the copy uses the original files.
        private static readonly string[] SHARED_FILES = { ".cs", ".gd", ".res", ".scn" };

        private static readonly Regex UID          = new Regex(@"^(?:\[gd_\w+ [^\n]*?\buid=""|\s*(?=uid://)|(?:[^\n]*\n)*?uid="")(uid://[a-z0-9]+)", RegexOptions.Compiled);
        private static readonly Regex GUID         = new Regex(@"^(?:Guid|ViewGuid|PrototypeGuid|MapGuid) = (\d+)\r?$", RegexOptions.Compiled | RegexOptions.Multiline);
        private static readonly Regex DISPLAY_NAME = new Regex(@"^DisplayName = ""((?:[^""\\]|\\.)*)""", RegexOptions.Compiled | RegexOptions.Multiline);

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
                { "hint_string", $"{(int)Variant.Type.String}/{(int)PropertyHint.Dir}:" },
            });
        }

        /// <summary>
        /// Returns the skill folders of the project setting.
        /// </summary>
        public static List<Template> GetTemplates()
        {
            List<Template> templates = new List<Template>();

            foreach (string setting in ProjectSettings.GetSetting(SETTING, Array.Empty<string>()).AsStringArray().Where(setting => setting.Length > 0))
            {
                string folder = setting.TrimEnd('/');
                string skill  = FindSkill(folder);

                if (skill == null)
                {
                    GD.PushWarning($"Quantum Skills: the folder \"{folder}\" in the project setting {SETTING} has no skill asset.");
                    continue;
                }

                templates.Add(new Template(folder, skill, GetBaseName(skill)));
            }

            return templates;
        }

        /// <summary>
        /// Returns the name of the files for the name of a skill: "Ice Storm" is "IceStorm".
        /// </summary>
        public static string GetFileName(string displayName)
        {
            return string.Concat(displayName.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(word => char.ToUpperInvariant(word[0]) + word.Substring(1)));
        }

        /// <summary>
        /// Returns why a skill cannot be created, or null if it can.
        /// </summary>
        public static string GetError(string parent, string displayName)
        {
            string fileName = GetFileName(displayName);

            if (fileName.Length == 0)
                return "Enter a name.";

            if (fileName.All(character => char.IsLetterOrDigit(character) || character == '-' || character == '_') == false)
                return "Use letters, digits, spaces, - and _ only.";

            string folder = GetFolder(parent, displayName);
            string path   = ProjectSettings.GlobalizePath(folder);

            return Directory.Exists(path) || System.IO.File.Exists(path) ? $"{folder} already exists." : null;
        }

        /// <summary>Returns the folder that a new skill gets.</summary>
        public static string GetFolder(string parent, string displayName)
        {
            return (parent.EndsWith('/') ? parent : parent + "/") + GetFileName(displayName);
        }

        /// <summary>
        /// Writes the files of a new skill. The editor does not know them until its next scan.
        /// </summary>
        /// <param name="parent">Folder that gets the folder of the skill.</param>
        /// <param name="displayName">Name of the skill in the UI. The files are named after it.</param>
        /// <param name="template">Skill folder to copy, or null for an empty skill.</param>
        /// <returns>Path of the skill asset, or null after reporting an error.</returns>
        public static string Create(string parent, string displayName, Template template)
        {
            string error = GetError(parent, displayName);
            if (error != null)
            {
                GD.PushError($"Quantum Skills: cannot create the skill \"{displayName}\": {error}");
                return null;
            }

            string folder = GetFolder(parent, displayName);
            string target = ProjectSettings.GlobalizePath(folder);

            try
            {
                return template != null ? Copy(template, folder, displayName) : CreateEmpty(folder, displayName);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                // The folder is new, so all in it is from here.
                if (Directory.Exists(target))
                {
                    Directory.Delete(target, true);
                }

                GD.PushError($"Quantum Skills: cannot create {folder}: {exception.Message}");
                return null;
            }
        }

        /// <summary>
        /// Returns if Godot has imported all files of a new skill. It then writes the paths that <see cref="Copy"/> removes, also if an import fails.
        /// </summary>
        public static bool IsImported(string folder)
        {
            return Directory.EnumerateFiles(ProjectSettings.GlobalizePath(folder), "*.import", SearchOption.AllDirectories)
                .Select(System.IO.File.ReadAllText)
                .All(text => Regex.IsMatch(text, @"^(?:path(?:\.\w+)?=|valid=false|importer=""(?:keep|skip)"")", RegexOptions.Multiline));
        }

        private static string CreateEmpty(string folder, string displayName)
        {
            string name      = GetFileName(displayName);
            string scenePath = $"{folder}/{name}-VFX.tscn";
            string skillPath = $"{folder}/{name}{SKILL_SUFFIX}.tres";
            string uid       = CreateUid(scenePath);

            Directory.CreateDirectory(ProjectSettings.GlobalizePath(folder));
            System.IO.File.WriteAllText(ProjectSettings.GlobalizePath(scenePath),
                $"[gd_scene format=3 uid=\"{uid}\"]\n\n" +
                "[ext_resource type=\"Script\" path=\"res://addons/quantum_skills/Runtime/SkillViewObjectNode.cs\" id=\"1_view\"]\n\n" +
                $"[node name=\"{name}-VFX\" type=\"Node3D\"]\nscript = ExtResource(\"1_view\")\n");

            using QuantumAsset asset = QuantumAsset.Create(typeof(SkillConfig));

            // The game can have such a field, the addon has not.
            if (asset.Get("DisplayName").VariantType == Variant.Type.String)
            {
                asset.Set("DisplayName", displayName);
            }

            asset.Set("ViewObjects/count", 1);
            asset.Set("ViewObjects/0/Scene", uid);
            asset.Set("ViewObjects/0/AutoDespawn", true);
            asset.Set("ViewObjects/0/DestroyDelay", 1.0f);

            Error error = ResourceSaver.Save(asset, skillPath);
            if (error != Error.Ok)
                throw new IOException($"{skillPath}: {error}");

            return skillPath;
        }

        private static string Copy(Template template, string folder, string displayName)
        {
            string source  = ProjectSettings.GlobalizePath(template.Folder);
            string newName = GetFileName(displayName);

            // Old and new path in the project, of the files to copy.
            Dictionary<string, string> paths = Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories)
                .Select(file => Path.GetRelativePath(source, file).Replace('\\', '/'))
                .Where(file => file.Split('/').Any(part => part.StartsWith('.')) == false && IsCopied(file))
                .ToDictionary(file => $"{template.Folder}/{file}", file => $"{folder}/{file.Replace(template.Name, newName)}", StringComparer.Ordinal);

            Dictionary<string, string> texts        = new Dictionary<string, string>(StringComparer.Ordinal);
            Dictionary<string, string> replacements = new Dictionary<string, string>(StringComparer.Ordinal);

            foreach (string path in paths.Keys.Where(path => TEXT_FILES.Contains(Path.GetExtension(path).ToLowerInvariant())))
            {
                string text = System.IO.File.ReadAllText(ProjectSettings.GlobalizePath(path));
                texts.Add(path, text);

                Match uid = UID.Match(text);
                if (uid.Success)
                {
                    bool isSidecar = path.EndsWith(".uid", StringComparison.Ordinal) || path.EndsWith(".import", StringComparison.Ordinal);
                    replacements[uid.Groups[1].Value] = CreateUid(isSidecar ? paths[path].GetBaseName() : paths[path]);
                }

                foreach (string guid in GUID.Matches(text).Select(match => match.Groups[1].Value).Where(guid => guid != "0"))
                {
                    replacements[guid] = AssetGuid.NewGuid().Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
                }
            }

            foreach ((string oldPath, string newPath) in paths)
            {
                replacements[oldPath] = newPath;
            }

            // Whole IDs and paths only: an ID or a path can be the start of another one.
            Regex  references = new Regex(@"uid://[a-z0-9]+|res://[^""'\n]+|(?<![\w.])\d{10,19}(?![\w.])");
            string oldDisplay = DISPLAY_NAME.Match(texts[template.Skill]) is { Success: true } match ? match.Groups[1].Value : null;

            foreach ((string oldPath, string newPath) in paths)
            {
                string file = ProjectSettings.GlobalizePath(newPath);
                Directory.CreateDirectory(Path.GetDirectoryName(file));

                if (texts.TryGetValue(oldPath, out string text) == false)
                {
                    System.IO.File.Copy(ProjectSettings.GlobalizePath(oldPath), file);
                    continue;
                }

                text = references.Replace(text, reference => replacements.GetValueOrDefault(reference.Value, reference.Value));
                text = text.Replace($"[node name=\"{template.Name}", $"[node name=\"{newName}", StringComparison.Ordinal);

                if (string.IsNullOrEmpty(oldDisplay) == false)
                {
                    text = DISPLAY_NAME.Replace(text, display => display.Groups[1].Value == oldDisplay ? $"DisplayName = \"{displayName}\"" : display.Value);
                }

                if (oldPath.EndsWith(".import", StringComparison.Ordinal))
                {
                    // Names the imported files of the original. Godot writes these lines again when it imports the copy.
                    text = Regex.Replace(text, @"^(?:path(?:\.\w+)?|dest_files)=.*\n", "", RegexOptions.Multiline);
                }

                System.IO.File.WriteAllText(file, text);
            }

            return paths[template.Skill];
        }

        private static bool IsCopied(string file)
        {
            string extension = Path.GetExtension(file).ToLowerInvariant();
            if (extension == ".uid" || extension == ".import")
            {
                extension = Path.GetExtension(file.GetBaseName()).ToLowerInvariant();
            }

            // The text of a read me describes the original.
            return extension != ".md" && SHARED_FILES.Contains(extension) == false;
        }

        /// <summary>
        /// Returns the skill asset of a folder. Other skills in it, which the main one uses, have longer names.
        /// </summary>
        private static string FindSkill(string folder)
        {
            string path = ProjectSettings.GlobalizePath(folder);
            if (Directory.Exists(path) == false)
                return null;

            string file = Directory.EnumerateFiles(path, "*.tres")
                .Where(asset => System.IO.File.ReadAllText(asset).Contains($"\nAssetType = \"{typeof(SkillConfig).FullName}\"", StringComparison.Ordinal))
                .OrderBy(asset => asset.Length).ThenBy(asset => asset, StringComparer.Ordinal)
                .FirstOrDefault();

            return file != null ? $"{folder}/{Path.GetFileName(file)}" : null;
        }

        private static string GetBaseName(string skillPath)
        {
            string name = skillPath.GetFile().GetBaseName();
            return name.Length > SKILL_SUFFIX.Length && name.EndsWith(SKILL_SUFFIX, StringComparison.Ordinal) ? name.Substring(0, name.Length - SKILL_SUFFIX.Length) : name;
        }

        /// <summary>
        /// Returns a new "uid://" that is registered for a path, so the file loads before the editor scans it.
        /// </summary>
        private static string CreateUid(string path)
        {
            long id = ResourceUid.CreateId();
            ResourceUid.AddId(id, path);
            return ResourceUid.IdToText(id);
        }

        /// <summary>A skill folder to copy, its skill asset and the name that its files share.</summary>
        internal sealed record Template(string Folder, string Skill, string Name);
    }
}
#endif
