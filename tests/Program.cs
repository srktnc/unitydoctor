var project = Path.Combine(AppContext.BaseDirectory, "../../../../examples/Project");
var report = Doctor.Scan(project);
foreach (var kind in new[] { "Duplicate GUID", "Missing script", "Assembly", "Missing metadata" })
    if (!report.Findings.Any(f => f.Kind == kind)) throw new Exception(kind);
var temp = Directory.CreateTempSubdirectory();
try
{
    string file = Path.Combine(temp.FullName, "Assets", "texture.png");
    Directory.CreateDirectory(Path.GetDirectoryName(file)!);
    File.WriteAllText(file, "");
    File.WriteAllText(file + ".meta", "guid: 12345678123456781234567812345678\nTextureImporter:\n  maxTextureSize: 8192");
    if (Doctor.Scan(temp.FullName).Findings.Single().Kind != "Texture size") throw new Exception("Importer");
}
finally { temp.Delete(true); }
Console.WriteLine("UnityDoctor checks passed");
