namespace Railway.Stations.Data;

public static class LikePattern
{
    public static string Escape(string term) =>
        term.Replace(@"\", @"\\").Replace("%", @"\%").Replace("_", @"\_");
}