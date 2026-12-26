using System.Text.Json;

namespace AssemblyLens;

public record Definition(string Name, string Path, string? Guid, string[] References, bool EditorOnly);
public record Edge(string Source, string Target);
public record Report(string[] Assemblies, Edge[] Edges, string[] Problems, string[] External);

public static class Analyzer
{
    public static Report Scan(string root)
    {
        var options = new EnumerationOptions
        {
            RecurseSubdirectories = true,
            IgnoreInaccessible = false,
            AttributesToSkip = FileAttributes.ReparsePoint
        };
        var definitions = new List<Definition>();
        foreach (var file in Directory.EnumerateFiles(root, "*.asmdef", options).Order(StringComparer.Ordinal))
        {
            var relative = Path.GetRelativePath(root, file).Replace('\\', '/');
            try
            {
                var model = JsonSerializer.Deserialize<Model>(File.ReadAllText(file))
                    ?? throw new InvalidDataException("Expected a JSON object");
                if (string.IsNullOrWhiteSpace(model.name) || model.references is null ||
                    model.references.Any(string.IsNullOrWhiteSpace))
                    throw new InvalidDataException("Expected a name and valid references");
                string? guid = null;
                if (File.Exists(file + ".meta"))
                    guid = File.ReadLines(file + ".meta").FirstOrDefault(line =>
                        line.StartsWith("guid:", StringComparison.Ordinal))?[5..].Trim();
                definitions.Add(new(model.name, relative, guid, model.references,
                    model.includePlatforms is ["Editor"]));
            }
            catch (Exception e) when (e is JsonException or InvalidDataException)
            {
                throw new InvalidDataException($"{relative}: {e.Message}", e);
            }
        }
        return Analyze(definitions);
    }

    private sealed class Model
    {
        public string name { get; set; } = "";
        public string[] references { get; set; } = [];
        public string[] includePlatforms { get; set; } = [];
    }

    public static Report Analyze(IEnumerable<Definition> definitions)
    {
        var byName = new SortedDictionary<string, Definition>(StringComparer.Ordinal);
        var byGuid = new Dictionary<string, Definition>(StringComparer.OrdinalIgnoreCase);
        var problems = new SortedSet<string>(StringComparer.Ordinal);
        var external = new SortedSet<string>(StringComparer.Ordinal);
        var edges = new List<Edge>();
        foreach (var item in definitions)
        {
            if (!byName.TryAdd(item.Name, item))
                problems.Add($"Duplicate name {item.Name}: {byName[item.Name].Path}, {item.Path}");
            if (item.Guid is { } id)
            {
                if (!Guid.TryParseExact(id, "N", out _)) problems.Add($"Invalid GUID in {item.Path}.meta");
                else if (!byGuid.TryAdd(id, item))
                    problems.Add($"Duplicate GUID {id}: {byGuid[id].Path}, {item.Path}");
            }
        }

        var graph = new Dictionary<string, List<string>>();
        foreach (var (name, def) in byName)
        {
            graph[name] = [];
            foreach (var reference in def.References.Distinct().Order(StringComparer.Ordinal))
            {
                var guid = reference.StartsWith("GUID:", StringComparison.Ordinal);
                if (guid && !Guid.TryParseExact(reference[5..], "N", out _))
                {
                    problems.Add($"Malformed reference in {name}: {reference}");
                    continue;
                }
                var target = guid ? byGuid.GetValueOrDefault(reference[5..]) : byName.GetValueOrDefault(reference);
                if (target is null)
                {
                    external.Add($"{name} -> {reference}");
                    continue;
                }
                if (graph[name].Contains(target.Name)) continue;
                graph[name].Add(target.Name);
                edges.Add(new(name, target.Name));
                if (!def.EditorOnly && target.EditorOnly)
                    problems.Add($"Check platforms: {name} -> editor-only {target.Name}");
            }
        }

        // Iterative DFS keeps very deep chains off the process stack.
        var visited = new HashSet<string>();
        var active = new Dictionary<string, int>();
        var trail = new List<string>();
        var stack = new Stack<(string Name, int Next)>();
        foreach (var root in byName.Keys)
        {
            if (visited.Contains(root)) continue;
            stack.Push((root, 0));
            while (stack.TryPop(out var entry))
            {
                var (name, next) = entry;
                if (next == 0)
                {
                    visited.Add(name);
                    active[name] = trail.Count;
                    trail.Add(name);
                }
                if (next == graph[name].Count)
                {
                    active.Remove(name);
                    trail.RemoveAt(trail.Count - 1);
                    continue;
                }
                var child = graph[name][next];
                stack.Push((name, next + 1));
                if (active.TryGetValue(child, out var start))
                    problems.Add("Cycle: " + string.Join(" -> ", trail.Skip(start).Append(child)));
                else if (!visited.Contains(child)) stack.Push((child, 0));
            }
        }
        return new([.. byName.Keys], [.. edges], [.. problems], [.. external]);
    }
}
