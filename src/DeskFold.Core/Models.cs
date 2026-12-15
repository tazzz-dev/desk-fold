namespace DeskFold.Core;

public enum EntryKind
{
    File,
    Folder,
    Link
}

public readonly record struct RawEntry(string Name, EntryKind Kind);

public sealed record ListingEntry(string Name, EntryKind Kind);

public sealed record ListingResult(IReadOnlyList<ListingEntry> Entries, bool AccessDenied)
{
    public static ListingResult Denied { get; } = new(Array.Empty<ListingEntry>(), true);
}

public sealed record PreviewSelection(IReadOnlyList<ListingEntry> Items, int Overflow);

public readonly record struct GridSpec(int CellSize, int Spacing)
{
    public int Stride => CellSize + Spacing;
}

public readonly record struct RectI(int X, int Y, int Width, int Height)
{
    public int Right => X + Width;

    public int Bottom => Y + Height;
}

public readonly record struct PointI(int X, int Y);

public readonly record struct SizeI(int Width, int Height);

public readonly record struct GridCell(int Column, int Row);

public enum PanelAnchor
{
    BottomLeft,
    BottomRight,
    TopLeft,
    TopRight
}

public sealed record PanelPlacement(PanelAnchor Anchor, int X, int Y);

public sealed record BreadcrumbSegment(string Label, string RelativePath);
