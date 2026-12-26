using System.Text.RegularExpressions;
using AssemblyLens;

public record Finding(string Severity, string Kind, string Path, string Message);
public record Inspection(int Assets, Finding[] Findings);
public static class Doctor
{
    static readonly Regex ScriptGuid = new(@"\bguid:\s*([0-9a-fA-F]{32})\b", RegexOptions.NonBacktracking);
    public static Inspection Scan(string project)
    {
        var root = Path.Combine(project, "Assets");
        if (!Directory.Exists(root)) throw new InvalidDataException("Expected a Unity project folder containing Assets/");
        var paths = Directory.EnumerateFiles(root, "*", new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = false, AttributesToSkip = FileAttributes.ReparsePoint })
            .Order(StringComparer.Ordinal).ToArray();
        var issues = new List<Finding>();
        var ids = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        string Rel(string f) => Path.GetRelativePath(project, f).Replace('\\', '/');
        void Add(string file, string kind, string msg, bool error = false) => issues.Add(new(error ? "Error" : "Review", kind, Rel(file), msg));
        foreach (var meta in paths.Where(p => p.EndsWith(".meta", StringComparison.OrdinalIgnoreCase)))
        {
            var asset = meta[..^5];
            if (!File.Exists(asset) && !Directory.Exists(asset)) Add(meta, "Orphan metadata", "No corresponding folder or file");
            string importer = "";
            foreach (var line in File.ReadLines(meta))
            {
                if (line.StartsWith("guid:", StringComparison.Ordinal))
                {
                    var id = line[5..].Trim();
                    if (!Guid.TryParseExact(id, "N", out _)) Add(meta, "Invalid GUID", id, true);
                    else if (!ids.TryAdd(id, Rel(meta))) Add(meta, "Duplicate GUID", "Same GUID as " + ids[id], true);
                }
                if (line.Length > 0 && !char.IsWhiteSpace(line[0]) && line.EndsWith(':')) importer = line.TrimEnd(':');
                var entry = line.Trim();
                if (importer == "TextureImporter" && entry.StartsWith("maxTextureSize:", StringComparison.Ordinal) &&
                    int.TryParse(entry[15..], out int size) && size > 4096)
                    Add(meta, "Texture size", $"Maximum import size is {size}. Check whether the target needs it.");
                if (importer == "ModelImporter" && entry == "isReadable: 1")
                    Add(meta, "Mesh", "Read/Write enabled. Retain it if CPU access is needed.");
                if (importer == "AudioImporter" && entry == "compressionFormat: 0")
                    Add(meta, "Audio", "PCM setting found. Check duration and target platform.");
            }
        }
        int count = 0;
        foreach (var file in paths.Where(p => !p.EndsWith(".meta", StringComparison.OrdinalIgnoreCase)))
        {
            count++;
            if (!File.Exists(file + ".meta")) Add(file, "Missing metadata", "No adjacent .meta file");
            if (Path.GetExtension(file) is not (".unity" or ".prefab" or ".asset")) continue;
            using var reader = File.OpenText(file);
            if (reader.Peek() != '%') continue;
            int index = 0;
            while (reader.ReadLine() is { } line)
            {
                index++;
                if (!line.TrimStart().StartsWith("m_Script:", StringComparison.Ordinal)) continue;
                if (line.Contains("{fileID: 0}", StringComparison.Ordinal)) Add(file, "Missing script", $"Empty script reference at line {index}", true);
                else if (ScriptGuid.Match(line) is { Success: true } m && !ids.ContainsKey(m.Groups[1].Value))
                    Add(file, "External script", $"GUID {m.Groups[1].Value} at line {index} is outside the Assets index. Check packages.");
            }
        }
        var graph = Analyzer.Scan(root);
        foreach (var message in graph.Problems) Add(root, "Assembly", message, !message.StartsWith("Check platforms:", StringComparison.Ordinal));
        return new(count, issues.Distinct().ToArray());
    }
}
