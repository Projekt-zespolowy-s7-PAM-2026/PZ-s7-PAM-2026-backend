namespace Airports.Data;

internal static class SqlScripts
{
    public static string Load(string name)
    {
        var assembly = typeof(SqlScripts).Assembly;

        using var stream =
            assembly.GetManifestResourceStream($"{name}.sql")
            ?? throw new InvalidOperationException(
                $"SQL resource not found: {name}");

        using var reader = new StreamReader(stream);

        return reader.ReadToEnd();
    }
}