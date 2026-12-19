namespace Tracker.Core;

/// <summary>Showdown-style ids: lowercase letters and digits only ("Great Tusk" -> "greattusk").</summary>
public static class ShowdownId
{
    public static string From(string? text)
    {
        if (string.IsNullOrEmpty(text)) return string.Empty;
        Span<char> buffer = text.Length <= 256 ? stackalloc char[text.Length] : new char[text.Length];
        var n = 0;
        foreach (var c in text)
        {
            var lower = char.ToLowerInvariant(c);
            if (lower is >= 'a' and <= 'z' or >= '0' and <= '9') buffer[n++] = lower;
        }
        return new string(buffer[..n]);
    }

    /// <summary>Sprite/url slug: "Ogerpon-Wellspring" -> "ogerpon-wellspring", "Great Tusk" -> "great-tusk".</summary>
    public static string Slug(string name)
    {
        var parts = name.ToLowerInvariant()
            .Split(new[] { ' ', '-' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(p => new string(p.Where(char.IsLetterOrDigit).ToArray()))
            .Where(p => p.Length > 0);
        return string.Join('-', parts);
    }
}
