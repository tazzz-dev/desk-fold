using DeskFold.Core;
using Xunit;

namespace DeskFold.Core.Tests;

public sealed class LayoutStoreTests
{
    private const string Directory = @"C:\Users\Test\AppData\Roaming\DeskFold";
    private const string ConfigPath = Directory + @"\config.json";
    private const string Root = @"D:\Kerja";

    private static readonly DateTimeOffset FixedNow = new(2026, 12, 10, 10, 11, 12, TimeSpan.FromHours(7));

    private static LayoutStore CreateStore(FakeFileSystem fileSystem) => new(fileSystem, new FakeClock(FixedNow), Directory);

    [Fact]
    public void Save_ThenLoad_RoundTripsFoldersOrderAndSettings()
    {
        var fileSystem = new FakeFileSystem();
        fileSystem.AddDirectory(Root, new RawEntry("laporan.xlsx", EntryKind.File));
        var store = CreateStore(fileSystem);
        var config = new DeskFoldConfig
        {
            Folders =
            {
                new FolderTileConfig
                {
                    Id = "8f0c1d2e",
                    Name = "Kerja",
                    Path = Root,
                    Monitor = @"\\.\DISPLAY1",
                    GridX = 2,
                    GridY = 1,
                    Order = new List<string> { "laporan.xlsx" }
                }
            },
            Settings = new SettingsConfig { Autostart = false, TilesVisible = false, IconCacheLimit = 64 }
        };

        store.Save(config);
        var loaded = store.Load();

        Assert.Contains("\"gridX\"", fileSystem.Files[ConfigPath]);
        Assert.Contains("\"order\"", fileSystem.Files[ConfigPath]);
        var folder = Assert.Single(loaded.Folders);
        Assert.Equal("Kerja", folder.Name);
        Assert.Equal(Root, folder.Path);
        Assert.Equal(2, folder.GridX);
        Assert.Equal(1, folder.GridY);
        Assert.Equal(new[] { "laporan.xlsx" }, folder.Order);
        Assert.False(loaded.Settings.Autostart);
        Assert.False(loaded.Settings.TilesVisible);
        Assert.Equal(64, loaded.Settings.IconCacheLimit);
    }

    [Fact]
    public void Load_MissingFileStartsFromDefaults()
    {
        var config = CreateStore(new FakeFileSystem()).Load();

        Assert.Empty(config.Folders);
        Assert.Equal(96, config.Settings.CellSize);
        Assert.Equal(16, config.Settings.GridSpacing);
        Assert.True(config.Settings.Autostart);
        Assert.Equal(512, config.Settings.IconCacheLimit);
    }

    [Fact]
    public void Load_MissingFieldsFallBackToDefaults()
    {
        var fileSystem = new FakeFileSystem();
        fileSystem.AddFile(ConfigPath, "{ \"schemaVersion\": 1, \"folders\": [ { \"path\": \"D:\\\\Kerja\" } ] }");

        var config = CreateStore(fileSystem).Load();

        var folder = Assert.Single(config.Folders);
        Assert.Equal(string.Empty, folder.Name);
        Assert.Equal(96, config.Settings.CellSize);
        Assert.Empty(folder.Order);
    }

    [Fact]
    public void Load_CorruptFileIsBackedUpAndConfigStartsEmpty()
    {
        var fileSystem = new FakeFileSystem();
        fileSystem.AddFile(ConfigPath, "{ \"folders\": [ oops");

        var config = CreateStore(fileSystem).Load();

        Assert.Empty(config.Folders);
        var backup = Directory + @"\config.corrupt-20261210-101112.json";
        Assert.True(fileSystem.FileExists(backup));
        Assert.Contains("oops", fileSystem.Files[backup]);
    }

    [Fact]
    public void Save_LeavesNoTemporaryFileBehind()
    {
        var fileSystem = new FakeFileSystem();
        var store = CreateStore(fileSystem);

        store.Save(new DeskFoldConfig());
        store.Save(new DeskFoldConfig());

        Assert.True(fileSystem.FileExists(ConfigPath));
        Assert.False(fileSystem.FileExists(ConfigPath + ".tmp"));
        Assert.DoesNotContain(fileSystem.Files.Keys, path => path.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Load_PrunesOrderNamesThatNoLongerExist()
    {
        var fileSystem = new FakeFileSystem();
        fileSystem.AddDirectory(Root,
            new RawEntry("laporan.xlsx", EntryKind.File),
            new RawEntry("catatan.docx", EntryKind.File));
        var store = CreateStore(fileSystem);
        store.Save(new DeskFoldConfig
        {
            Folders =
            {
                new FolderTileConfig
                {
                    Id = "id",
                    Name = "Kerja",
                    Path = Root,
                    Order = new List<string> { "hilang.txt", "laporan.xlsx" }
                }
            }
        });

        var loaded = store.Load();

        Assert.Equal(new[] { "laporan.xlsx" }, loaded.Folders[0].Order);
    }
}
