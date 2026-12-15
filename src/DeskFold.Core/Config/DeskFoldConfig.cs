namespace DeskFold.Core;

public sealed class DeskFoldConfig
{
    public int SchemaVersion { get; set; } = 1;

    public List<FolderTileConfig> Folders { get; set; } = new();

    public SettingsConfig Settings { get; set; } = new();
}

public sealed class FolderTileConfig
{
    public string Id { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string Path { get; set; } = string.Empty;

    public string Monitor { get; set; } = string.Empty;

    public int GridX { get; set; }

    public int GridY { get; set; }

    public List<string> Order { get; set; } = new();
}

public sealed class SettingsConfig
{
    public const int DefaultCellSize = 96;
    public const int DefaultGridSpacing = 16;
    public const int DefaultIconCacheLimit = 512;

    public int CellSize { get; set; } = DefaultCellSize;

    public int GridSpacing { get; set; } = DefaultGridSpacing;

    public bool Autostart { get; set; } = true;

    public bool TilesVisible { get; set; } = true;

    public int IconCacheLimit { get; set; } = DefaultIconCacheLimit;

    public GridSpec ToGridSpec() => new(CellSize, GridSpacing);
}
