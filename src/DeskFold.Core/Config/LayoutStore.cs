using System.Text.Json;

namespace DeskFold.Core;

public sealed class LayoutStore
{
    public const string FileName = "config.json";
    public const string CorruptPrefix = "config.corrupt-";

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        AllowTrailingCommas = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        WriteIndented = true
    };

    private readonly IFileSystem _fileSystem;
    private readonly IClock _clock;

    public LayoutStore(IFileSystem fileSystem, IClock clock, string? directoryPath = null)
    {
        _fileSystem = fileSystem;
        _clock = clock;
        DirectoryPath = directoryPath ?? DefaultDirectory;
    }

    public static string DefaultDirectory => System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "DeskFold");

    public string DirectoryPath { get; }

    public string ConfigPath => System.IO.Path.Combine(DirectoryPath, FileName);

    public DeskFoldConfig Load()
    {
        var text = _fileSystem.TryReadAllText(ConfigPath);
        if (text is null)
        {
            return new DeskFoldConfig();
        }

        DeskFoldConfig? config;
        try
        {
            config = JsonSerializer.Deserialize<DeskFoldConfig>(text, SerializerOptions);
        }
        catch (JsonException)
        {
            BackupCorrupt(text);
            return new DeskFoldConfig();
        }

        if (config is null)
        {
            BackupCorrupt(text);
            return new DeskFoldConfig();
        }

        Sanitize(config);
        return config;
    }

    public void Save(DeskFoldConfig config)
    {
        _fileSystem.CreateDirectory(DirectoryPath);
        var json = JsonSerializer.Serialize(config, SerializerOptions);
        var temporary = ConfigPath + ".tmp";
        _fileSystem.WriteAllText(temporary, json);

        if (_fileSystem.FileExists(ConfigPath))
        {
            _fileSystem.ReplaceFile(temporary, ConfigPath);
        }
        else
        {
            _fileSystem.MoveFile(temporary, ConfigPath);
        }
    }

    public string? LastCorruptBackup { get; private set; }

    private void BackupCorrupt(string content)
    {
        var stamp = _clock.Now.ToString("yyyyMMdd-HHmmss");
        var path = System.IO.Path.Combine(DirectoryPath, $"{CorruptPrefix}{stamp}.json");
        try
        {
            _fileSystem.CreateDirectory(DirectoryPath);
            _fileSystem.WriteAllText(path, content);
            LastCorruptBackup = path;
        }
        catch (IOException)
        {
            LastCorruptBackup = null;
        }
        catch (UnauthorizedAccessException)
        {
            LastCorruptBackup = null;
        }
    }

    private void Sanitize(DeskFoldConfig config)
    {
        config.Folders ??= new List<FolderTileConfig>();
        config.Settings ??= new SettingsConfig();
        if (config.SchemaVersion <= 0)
        {
            config.SchemaVersion = 1;
        }

        if (config.Settings.CellSize <= 0)
        {
            config.Settings.CellSize = SettingsConfig.DefaultCellSize;
        }

        if (config.Settings.GridSpacing < 0)
        {
            config.Settings.GridSpacing = SettingsConfig.DefaultGridSpacing;
        }

        if (config.Settings.IconCacheLimit <= 0)
        {
            config.Settings.IconCacheLimit = SettingsConfig.DefaultIconCacheLimit;
        }

        foreach (var folder in config.Folders)
        {
            folder.Id ??= string.Empty;
            folder.Name ??= string.Empty;
            folder.Path ??= string.Empty;
            folder.Monitor ??= string.Empty;
            folder.Order ??= new List<string>();

            if (folder.Order.Count == 0 || !_fileSystem.DirectoryExists(folder.Path))
            {
                continue;
            }

            try
            {
                var names = new List<string>();
                foreach (var entry in _fileSystem.EnumerateEntries(folder.Path))
                {
                    names.Add(entry.Name);
                }

                folder.Order = OrderResolver.Prune(folder.Order, names);
            }
            catch (UnauthorizedAccessException)
            {
            }
            catch (IOException)
            {
            }
        }
    }
}
