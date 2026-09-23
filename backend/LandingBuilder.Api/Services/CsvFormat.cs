namespace LandingBuilder.Api.Services;

public static class CsvFormat
{
    // Значения, начинающиеся с этих символов, Excel/LibreOffice трактуют как формулу.
    private static bool IsFormulaTrigger(char c) => c is '=' or '+' or '-' or '@' or '\t' or '\r';

    public static string Escape(string? value)
    {
        var s = value ?? string.Empty;
        if (s.Length > 0 && IsFormulaTrigger(s[0]))
            s = "'" + s;

        s = s.Replace("\"", "\"\"");
        return $"\"{s}\"";
    }
}
