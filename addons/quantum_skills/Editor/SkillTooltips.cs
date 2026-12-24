#if TOOLS
namespace Quantum.Addons.Skills.Editor
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Reflection;
    using System.Text;
    using System.Text.RegularExpressions;
    using System.Xml;
    using System.Xml.Linq;
    using Godot;

    /// <summary>
    /// Inspector tooltips made from the XML summaries in the documentation file that the build writes next to the simulation assembly, and from the texts of <see cref="InspectorTooltipAttribute"/>.
    /// Names in a tooltip are marked with backticks until it is converted with <see cref="ToBBCode"/> or <see cref="ToPlainText"/>.
    /// </summary>
    internal static class SkillTooltips
    {
        private const string DOCUMENTATION_FILE = "res://.godot/mono/temp/bin/Debug/Quantum.Simulation.xml";

        private static readonly Regex _tableRowRegex   = new Regex(@"^(\w+) - (.+)$");
        private static readonly Regex _markRegex       = new Regex("`([^`]+)`");
        private static readonly Regex _whitespaceRegex = new Regex(@"\s+");

        private static Dictionary<string, XElement> _summaries;

        /// <summary>
        /// Returns the tooltip of a field, or null.
        /// </summary>
        public static string Get(FieldInfo field)
        {
            InspectorTooltipAttribute attribute = field.GetCustomAttribute<InspectorTooltipAttribute>();
            if (attribute == null)
                return null;

            string tooltip = Join("\n\n", attribute.ShowXML ? GetSummary(field) : null, attribute.Tooltip);

            if (attribute.ShowEnumValues && field.FieldType.IsEnum)
            {
                IEnumerable<string> values = field.FieldType.GetFields(BindingFlags.Public | BindingFlags.Static)
                    .Select(value => (value.Name, Summary: GetSummary(value)))
                    .Where(value => value.Summary != null)
                    .Select(value => $"{value.Name} - {value.Summary}");

                tooltip = Join("\n\n", tooltip, string.Join("\n", values));
            }

            return tooltip;
        }

        /// <summary>
        /// Returns the tooltip of a type, or null.
        /// </summary>
        public static string Get(Type type)
        {
            return FindSummary("T:" + GetDocumentationName(type), type);
        }

        /// <summary>
        /// Joins the texts that are not empty. Returns null if there is none.
        /// </summary>
        public static string Join(string separator, params string[] texts)
        {
            string result = string.Join(separator, texts.Where(text => string.IsNullOrEmpty(text) == false));
            return result.Length > 0 ? result : null;
        }

        /// <summary>
        /// Converts a tooltip to text without marks.
        /// </summary>
        public static string ToPlainText(string tooltip)
        {
            return tooltip == null ? string.Empty : _markRegex.Replace(tooltip, "$1");
        }

        /// <summary>
        /// Converts a tooltip to BBCode. Two or more consecutive lines in the form "Name - description" become a table.
        /// </summary>
        public static string ToBBCode(string tooltip, Color highlight)
        {
            string[]      lines  = tooltip.Split('\n');
            StringBuilder result = new StringBuilder();

            for (int i = 0; i < lines.Length;)
            {
                int rows = 0;
                while (i + rows < lines.Length && _tableRowRegex.IsMatch(lines[i + rows]))
                {
                    ++rows;
                }

                if (rows < 2)
                {
                    result.Append(Format(lines[i])).Append(i + 1 < lines.Length ? "\n" : "");
                    ++i;
                    continue;
                }

                result.Append("[table=2]");
                for (int end = i + rows; i < end; ++i)
                {
                    Match row = _tableRowRegex.Match(lines[i]);
                    result.Append("[cell padding=0,0,10,2]").Append(Format("`" + row.Groups[1].Value + "`")).Append("[/cell][cell expand=1]").Append(Format(row.Groups[2].Value)).Append("[/cell]");
                }
                result.Append("[/table]");
            }

            return result.ToString();

            string Format(string text)
            {
                return _markRegex.Replace(text.Replace("[", "[lb]"), $"[color=#{highlight.ToHtml(false)}]$1[/color]");
            }
        }

        private static string GetSummary(FieldInfo field)
        {
            return FindSummary("F:" + GetDocumentationName(field.DeclaringType) + "." + field.Name, field.DeclaringType);
        }

        private static string GetDocumentationName(Type type)
        {
            return (type.IsGenericType ? type.GetGenericTypeDefinition() : type).FullName?.Replace('+', '.');
        }

        private static string FindSummary(string name, Type type)
        {
            _summaries ??= Load();

            if (_summaries.TryGetValue(name, out XElement summary) == false)
                return null;

            StringBuilder text = new StringBuilder();
            Append(summary, type, text);

            string result = _whitespaceRegex.Replace(text.ToString(), " ").Trim();
            return result.Length > 0 ? result : null;
        }

        private static void Append(XElement parent, Type type, StringBuilder text)
        {
            foreach (XNode node in parent.Nodes())
            {
                if (node is XText content)
                {
                    text.Append(content.Value);
                }
                else if (node is XElement element)
                {
                    string reference = (string)element.Attribute("cref");
                    string name      = reference != null ? GetReferenceName(reference, type) : (string)element.Attribute("langword") ?? (string)element.Attribute("name");

                    if (name != null)
                    {
                        text.Append('`').Append(name).Append('`');
                    }
                    else if (element.Name == "c")
                    {
                        text.Append('`').Append(element.Value).Append('`');
                    }
                    else
                    {
                        Append(element, type, text);
                    }
                }
            }
        }

        /// <summary>
        /// Shortens a documentation reference: a field of the documented type is shown with its inspector label, another member as Type.Member.
        /// </summary>
        private static string GetReferenceName(string reference, Type type)
        {
            int      parameters = reference.IndexOf('(');
            string[] parts      = (parameters >= 0 ? reference.Substring(0, parameters) : reference).Substring(2).Split('.');
            string   name       = parts[^1];

            if (reference[0] == 'T' || parts.Length < 2)
                return name;
            if (reference[0] == 'F' && SkillFieldPath.FindField(type, name)?.DeclaringType?.Name == parts[^2])
                return name.Capitalize();

            return parts[^2] + "." + name + (reference[0] == 'M' ? "()" : "");
        }

        private static Dictionary<string, XElement> Load()
        {
            Dictionary<string, XElement> summaries = new Dictionary<string, XElement>(StringComparer.Ordinal);
            string                       path      = ProjectSettings.GlobalizePath(DOCUMENTATION_FILE);

            if (File.Exists(path) == false)
                return summaries;

            try
            {
                foreach (XElement member in XDocument.Load(path).Descendants("member"))
                {
                    string   name    = (string)member.Attribute("name");
                    XElement summary = member.Element("summary");

                    if (name != null && summary != null)
                    {
                        summaries[name] = summary;
                    }
                }
            }
            catch (Exception exception) when (exception is IOException or XmlException or UnauthorizedAccessException)
            {
                GD.PushWarning($"Quantum Skills: no inspector tooltips, {path} cannot be read: {exception.Message}");
            }

            return summaries;
        }
    }
}
#endif
