namespace DeskFold.Core;

public sealed class PanelNavigation
{
    public const char Separator = '/';

    public string CurrentRelativePath { get; private set; } = string.Empty;

    public void Reset()
    {
        CurrentRelativePath = string.Empty;
    }

    public bool TryEnter(string entryName)
    {
        if (string.IsNullOrWhiteSpace(entryName))
        {
            return false;
        }

        var segment = entryName.Trim();
        if (segment is "." or ".." || segment.IndexOfAny(new[] { Separator, '\\' }) >= 0)
        {
            return false;
        }

        CurrentRelativePath = CurrentRelativePath.Length == 0
            ? segment
            : CurrentRelativePath + Separator + segment;
        return true;
    }

    public bool Up()
    {
        if (CurrentRelativePath.Length == 0)
        {
            return false;
        }

        var cut = CurrentRelativePath.LastIndexOf(Separator);
        CurrentRelativePath = cut < 0 ? string.Empty : CurrentRelativePath[..cut];
        return true;
    }

    public IReadOnlyList<BreadcrumbSegment> GetBreadcrumbs(string rootLabel)
    {
        var segments = new List<BreadcrumbSegment> { new(rootLabel, string.Empty) };
        if (CurrentRelativePath.Length == 0)
        {
            return segments;
        }

        var parts = CurrentRelativePath.Split(Separator);
        var cumulative = string.Empty;
        foreach (var part in parts)
        {
            cumulative = cumulative.Length == 0 ? part : cumulative + Separator + part;
            segments.Add(new BreadcrumbSegment(part, cumulative));
        }

        return segments;
    }

    public string ResolveAbsolute(string rootPath)
    {
        if (CurrentRelativePath.Length == 0)
        {
            return rootPath;
        }

        var relative = CurrentRelativePath.Replace(Separator, Path.DirectorySeparatorChar);
        return Path.Combine(rootPath, relative);
    }
}
