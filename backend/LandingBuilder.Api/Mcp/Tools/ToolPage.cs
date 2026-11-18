namespace LandingBuilder.Api.Mcp.Tools;

internal static class ToolPage
{
    public static object From<T>(IEnumerable<T> source, int page, int pageSize)
    {
        page = Math.Clamp(page, 1, 1_000_000);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var items = source.ToList();
        return new { items = items.Skip((page - 1) * pageSize).Take(pageSize), total = items.Count, page, pageSize };
    }
}
