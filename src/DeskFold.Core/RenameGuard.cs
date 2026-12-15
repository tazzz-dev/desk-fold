namespace DeskFold.Core;

public enum RenameStatus
{
    Valid,
    Unchanged,
    Empty,
    InvalidCharacters,
    Reserved,
    Collision
}

public sealed record RenameVerdict(RenameStatus Status, string? Message)
{
    public bool Accepted => Status is RenameStatus.Valid;
}

public static class RenameGuard
{
    private static readonly HashSet<string> ReservedNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "CON", "PRN", "AUX", "NUL",
        "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
        "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9"
    };

    private static readonly char[] InvalidCharacters = BuildInvalidCharacters();

    public static RenameVerdict Validate(string currentName, string proposedName, IEnumerable<string> siblingNames)
    {
        var proposed = (proposedName ?? string.Empty).Trim();

        if (proposed.Length == 0)
        {
            return new RenameVerdict(RenameStatus.Empty, "Nama tidak boleh kosong.");
        }

        if (string.Equals(proposed, currentName, StringComparison.Ordinal))
        {
            return new RenameVerdict(RenameStatus.Unchanged, null);
        }

        if (proposed.IndexOfAny(InvalidCharacters) >= 0 || proposed.EndsWith(' ') || proposed.EndsWith('.'))
        {
            return new RenameVerdict(RenameStatus.InvalidCharacters, "Nama memuat karakter yang tidak diizinkan.");
        }

        var stem = proposed.Split('.')[0];
        if (ReservedNames.Contains(stem))
        {
            return new RenameVerdict(RenameStatus.Reserved, "Nama ini dicadangkan Windows.");
        }

        foreach (var sibling in siblingNames)
        {
            if (string.Equals(sibling, currentName, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (string.Equals(sibling, proposed, StringComparison.OrdinalIgnoreCase))
            {
                return new RenameVerdict(RenameStatus.Collision, $"\"{sibling}\" sudah ada di folder ini.");
            }
        }

        return new RenameVerdict(RenameStatus.Valid, null);
    }

    private static char[] BuildInvalidCharacters()
    {
        var set = new HashSet<char>(Path.GetInvalidFileNameChars());
        foreach (var extra in new[] { '\\', '/', ':', '*', '?', '"', '<', '>', '|' })
        {
            set.Add(extra);
        }

        if (OperatingSystem.IsWindows())
        {
            return set.ToArray();
        }

        set.Remove('/');
        return set.ToArray();
    }
}
