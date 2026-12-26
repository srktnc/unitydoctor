using System.Reflection;
using System.Text.Json;

internal static class Output
{
    internal static void Write(object data, string file)
    {
        string json = JsonSerializer.Serialize(data, JsonSerializerOptions.Web);
        if (file == "-") { Console.WriteLine(json); return; }
        if (file.EndsWith(".html", StringComparison.OrdinalIgnoreCase))
        {
            using var source = new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("report.html")!);
            json = source.ReadToEnd().Replace("/*REPORT*/null", json);
        }
        using var writer = new StreamWriter(new FileStream(file, FileMode.CreateNew, FileAccess.Write));
        writer.WriteLine(json);
    }
}
