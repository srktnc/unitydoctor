if (args.Length is < 2 or > 3 || args[0] != "scan")
{
    Console.Error.WriteLine("unitydoctor scan PROJECT [OUTPUT.html|OUTPUT.json|-]"); return 2;
}
try
{
    var result = Doctor.Scan(args[1]);
    Output.Write(result, args.Length == 3 ? args[2] : "-");
    return result.Findings.Any(f => f.Severity == "Error") ? 1 : 0;
}
catch (Exception e) when (e is IOException or InvalidDataException or UnauthorizedAccessException or ArgumentException)
{
    Console.Error.WriteLine(e.Message); return 2;
}
