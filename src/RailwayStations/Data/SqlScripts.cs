namespace Railway.Stations.Data;

internal static class SqlScripts
{
    public static string Load(string name)
    {
        using var stream = typeof(SqlScripts).Assembly.GetManifestResourceStream(name + ".sql")
            ?? throw new InvalidOperationException($"Missing SQL resource: {name}");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}