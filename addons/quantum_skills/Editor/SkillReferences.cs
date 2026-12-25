#if TOOLS
namespace Quantum.Addons.Skills.Editor
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.RegularExpressions;
    using Godot;
    using Quantum.Editor;

    /// <summary>
    /// Which files of the project use which, read from the text of the saved files: scenes and resources by path, "uid://" or asset GUID, scripts and shaders by path or "uid://".
    /// Godot's own dependency list misses the GUIDs and the paths that Quantum assets keep in strings. Files with baked data and the Quantum addon are left out.
    /// </summary>
    internal sealed class SkillReferences
    {
        private static readonly string[] SOURCES = { ".tres", ".tscn", ".cs", ".gd", ".gdshader", ".gdshaderinc", ".godot" };

        private static readonly string[] EXCLUDED = { "res://" + QuantumAssetIndexBuilder.BakedFolder, "res://addons/quantum/", QuantumAssetIndexReader.ProjectIndexPath };

        private static readonly Regex REFERENCE  = new Regex(@"ExtResource\(""(?<id>[^""]+)""\)|(?<uid>uid://[a-z0-9]+)|(?<path>res://[^""'\n]+)|(?<![\w.])(?<guid>\d{10,19})(?![\w.])", RegexOptions.Compiled);
        private static readonly Regex HEADER_UID = new Regex(@"^\[gd_\w+ [^\n]*?\buid=""(uid://[a-z0-9]+)""", RegexOptions.Compiled);
        private static readonly Regex GUID       = new Regex(@"^(?:Guid|ViewGuid|PrototypeGuid|MapGuid) = (\d+)\r?$", RegexOptions.Compiled | RegexOptions.Multiline);
        private static readonly Regex ATTRIBUTE  = new Regex(@"\b(\w+)=""([^""]*)""", RegexOptions.Compiled);
        private static readonly Regex PROPERTY   = new Regex(@"^([A-Za-z_][\w/:.-]*) = ", RegexOptions.Compiled);

        private readonly Dictionary<string, File>        _files  = new Dictionary<string, File>(StringComparer.Ordinal);
        private readonly Dictionary<string, string>      _uids   = new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly Dictionary<string, string>      _guids  = new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly Dictionary<string, List<Usage>> _usages = new Dictionary<string, List<Usage>>(StringComparer.Ordinal);

        /// <summary>
        /// Reads the files of the project.
        /// </summary>
        public static SkillReferences Read()
        {
            SkillReferences references = new SkillReferences();
            string          root       = ProjectSettings.GlobalizePath("res://");

            references.AddFolder(new DirectoryInfo(root), "res://");

            foreach (File file in references._files.Values.Where(file => file.Text != null))
            {
                references.AddReferences(file);
            }

            return references;
        }

        /// <summary>
        /// Returns the files that use a file, ordered by path.
        /// </summary>
        public IReadOnlyList<Usage> GetUsages(string path)
        {
            return _usages.TryGetValue(path, out List<Usage> usages) ? usages : Array.Empty<Usage>();
        }

        /// <summary>
        /// Returns the usages that matter for a file which is itself a usage of another one: those on the way to a skill, and the entities that have a skill.
        /// The menus and levels behind them say nothing about the file.
        /// </summary>
        public IEnumerable<Usage> GetIndirectUsages(string path)
        {
            return GetUsages(path).Where(usage => IsSkill(usage.Path) || (IsSkill(path) && IsQuantumFile(usage.Path)) || GetSkills(usage.Path).Count > 0);
        }

        /// <summary>
        /// Returns the skills that use a file, directly or through other files. The file itself is not one of them.
        /// </summary>
        public List<string> GetSkills(string path)
        {
            HashSet<string> visited = new HashSet<string>(StringComparer.Ordinal) { path };
            Queue<string>   queue   = new Queue<string>(GetUsages(path).Select(usage => usage.Path));

            while (queue.TryDequeue(out string next))
            {
                if (visited.Add(next) == false)
                    continue;

                // A skill that is listed in a menu or level is not a part of it.
                foreach (Usage usage in GetUsages(next).Where(usage => IsSkill(next) == false || IsQuantumFile(usage.Path)))
                {
                    queue.Enqueue(usage.Path);
                }
            }

            visited.Remove(path);
            return visited.Where(IsSkill).OrderBy(skill => skill, StringComparer.Ordinal).ToList();
        }

        /// <summary>Returns if a file is a skill asset.</summary>
        public bool IsSkill(string path)
        {
            return _files.TryGetValue(path, out File file) && file.IsSkill;
        }

        private bool IsQuantumFile(string path)
        {
            return _files.TryGetValue(path, out File file) && file.IsQuantum;
        }

        private void AddFolder(DirectoryInfo folder, string path)
        {
            if (System.IO.File.Exists(Path.Combine(folder.FullName, ".gdignore")))
                return;

            foreach (FileInfo info in folder.EnumerateFiles().Where(info => info.Name.StartsWith('.') == false))
            {
                AddFile(info, path + info.Name);
            }

            foreach (DirectoryInfo child in folder.EnumerateDirectories().Where(child => child.Name.StartsWith('.') == false))
            {
                if (EXCLUDED.Contains(path + child.Name + "/") == false)
                {
                    AddFolder(child, path + child.Name + "/");
                }
            }
        }

        private void AddFile(FileInfo info, string path)
        {
            string extension = info.Extension.ToLowerInvariant();

            // The UID of a script or shader, and of an imported file, is in a file next to it.
            if (extension == ".uid" || extension == ".import")
            {
                Match uid = Regex.Match(System.IO.File.ReadAllText(info.FullName), @"uid://[a-z0-9]+");
                if (uid.Success)
                {
                    _uids[uid.Value] = path.GetBaseName();
                }

                return;
            }

            File file = new File { Path = path };
            _files[path] = file;

            if (SOURCES.Contains(extension) == false || EXCLUDED.Contains(path))
                return;

            file.Text = System.IO.File.ReadAllText(info.FullName);

            if (file.IsScene == false && extension != ".tres")
                return;

            Match header = HEADER_UID.Match(file.Text);
            if (header.Success)
            {
                _uids[header.Groups[1].Value] = path;
            }

            foreach (Match guid in GUID.Matches(file.Text))
            {
                if (guid.Groups[1].Value != "0")
                {
                    _guids[guid.Groups[1].Value] = path;
                    file.IsQuantum = true;
                }
            }

            file.IsSkill = file.Text.Contains($"\nAssetType = \"{typeof(SkillConfig).FullName}\"", StringComparison.Ordinal);
        }

        private void AddReferences(File file)
        {
            bool                       isResource = file.IsScene || file.Path.EndsWith(".tres", StringComparison.Ordinal);
            Dictionary<string, string> external   = new Dictionary<string, string>(StringComparer.Ordinal);
            HashSet<string>            named      = new HashSet<string>(StringComparer.Ordinal);
            string                     section    = "";
            string                     property   = "";

            foreach (string line in file.Text.Split('\n'))
            {
                if (isResource && line.StartsWith("[ext_resource ", StringComparison.Ordinal))
                {
                    Dictionary<string, string> attributes = GetAttributes(line);
                    string target = attributes.TryGetValue("uid", out string uid) && _uids.TryGetValue(uid, out string uidPath) ? uidPath : attributes.GetValueOrDefault("path");

                    if (target != null && attributes.TryGetValue("id", out string id))
                    {
                        external[id] = target;
                    }

                    continue;
                }

                if (isResource && line.StartsWith('['))
                {
                    Dictionary<string, string> attributes = GetAttributes(line);
                    section  = line.StartsWith("[node ", StringComparison.Ordinal) ? attributes.GetValueOrDefault("name", "") : "";
                    property = "";
                }
                else if (isResource && PROPERTY.Match(line) is { Success: true } match)
                {
                    property = match.Groups[1].Value;
                }

                foreach (Match reference in REFERENCE.Matches(line))
                {
                    string target = null;

                    if (reference.Groups["id"].Success)
                    {
                        external.TryGetValue(reference.Groups["id"].Value, out target);
                    }
                    else if (reference.Groups["uid"].Success)
                    {
                        _uids.TryGetValue(reference.Groups["uid"].Value, out target);
                    }
                    else if (reference.Groups["path"].Success)
                    {
                        target = reference.Groups["path"].Value;
                    }
                    else
                    {
                        _guids.TryGetValue(reference.Groups["guid"].Value, out target);
                    }

                    if (target != null && target != file.Path && _files.ContainsKey(target))
                    {
                        named.Add(target);
                        AddUsage(target, file.Path, section.Length > 0 && property.Length > 0 ? $"{section}: {property}" : section + property);
                    }
                }
            }

            // Listed in the file, but in a place this does not read.
            foreach (string target in external.Values.Where(target => target != file.Path && named.Contains(target) == false && _files.ContainsKey(target)))
            {
                AddUsage(target, file.Path, "");
            }
        }

        private void AddUsage(string target, string path, string property)
        {
            if (_usages.TryGetValue(target, out List<Usage> usages) == false)
            {
                _usages[target] = usages = new List<Usage>();
            }

            int index = usages.FindIndex(usage => usage.Path == path);
            if (index < 0)
            {
                index = usages.TakeWhile(usage => string.CompareOrdinal(usage.Path, path) < 0).Count();
                usages.Insert(index, new Usage(path, new List<string>()));
            }

            if (property.Length > 0 && usages[index].Properties.Contains(property) == false)
            {
                usages[index].Properties.Add(property);
            }
        }

        private static Dictionary<string, string> GetAttributes(string line)
        {
            return ATTRIBUTE.Matches(line).GroupBy(match => match.Groups[1].Value).ToDictionary(group => group.Key, group => group.First().Groups[2].Value, StringComparer.Ordinal);
        }

        /// <summary>A file that uses another one, with the properties that hold it, as "Node: property" in a scene.</summary>
        internal readonly record struct Usage(string Path, List<string> Properties);

        private sealed class File
        {
            public string Path;
            public string Text;
            public bool   IsSkill;
            public bool   IsQuantum;

            public bool IsScene => Path.EndsWith(".tscn", StringComparison.Ordinal);
        }
    }
}
#endif
