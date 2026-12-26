using System.Linq;

namespace Content.Server._Funkystation.Lockers;

public static class LockerNames
{
    private static readonly string[] Suffixes = ["jr", "jr.", "sr", "sr.", "ii", "iii", "iv", "v"];

    // Aglaya "Silver" Kaina -> A. Kaina. leaves names alone if they don't work like that
    public static string Shorten(string name)
    {
        var words = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);

        // one word, or a "the soandso of somewhere"
        if (words.Length < 2
            || words[0].Equals("the", StringComparison.OrdinalIgnoreCase)
            || words.Contains("of", StringComparer.OrdinalIgnoreCase))
            return name.Trim();

        var initial = words[0].FirstOrDefault(char.IsLetterOrDigit);
        if (initial == 0)
            return name.Trim();

        // keep jr. attached to an actual surname
        var last = words.Length - 1;
        if (last > 1 && Suffixes.Contains(words[last].ToLowerInvariant()))
            last--;

        // and the van der in van der linde
        while (last > 1 && char.IsLower(words[last - 1][0]))
        {
            last--;
        }

        return $"{char.ToUpperInvariant(initial)}. {string.Join(' ', words[last..])}";
    }
}
