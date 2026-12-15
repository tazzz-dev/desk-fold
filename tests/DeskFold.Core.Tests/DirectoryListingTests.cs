using DeskFold.Core;
using Xunit;

namespace DeskFold.Core.Tests;

public sealed class DirectoryListingTests
{
    private const string Root = @"C:\Kerja";

    [Fact]
    public void Read_MapsEntryKinds()
    {
        var fileSystem = new FakeFileSystem();
        fileSystem.AddDirectory(Root,
            new RawEntry("sub", EntryKind.Folder),
            new RawEntry("a.txt", EntryKind.File),
            new RawEntry("shortcut.lnk", EntryKind.Link));

        var result = DirectoryListing.Read(fileSystem, Root);

        Assert.False(result.AccessDenied);
        Assert.Equal(new[] { "sub", "a.txt", "shortcut.lnk" }, result.Entries.Select(entry => entry.Name));
        Assert.Equal(new[] { EntryKind.Folder, EntryKind.File, EntryKind.Link }, result.Entries.Select(entry => entry.Kind));
    }

    [Fact]
    public void SelectPreview_TakesFourAndCountsTheRest()
    {
        var entries = Enumerable.Range(1, 9)
            .Select(index => new ListingEntry($"f{index}.txt", EntryKind.File))
            .ToArray();

        var preview = DirectoryListing.SelectPreview(entries);

        Assert.Equal(4, preview.Items.Count);
        Assert.Equal(5, preview.Overflow);
    }

    [Fact]
    public void SelectPreview_FourOrFewerEntriesHaveNoOverflow()
    {
        var entries = new[]
        {
            new ListingEntry("a.txt", EntryKind.File),
            new ListingEntry("b.txt", EntryKind.File)
        };

        var preview = DirectoryListing.SelectPreview(entries);

        Assert.Equal(2, preview.Items.Count);
        Assert.Equal(0, preview.Overflow);
    }

    [Fact]
    public void Read_AccessDeniedFolderReportsDenialInsteadOfThrowing()
    {
        var fileSystem = new FakeFileSystem();
        fileSystem.AddDirectory(Root);
        fileSystem.Deny(Root);

        var result = DirectoryListing.Read(fileSystem, Root);

        Assert.True(result.AccessDenied);
        Assert.Empty(result.Entries);
    }

    [Fact]
    public void Read_MissingFolderReportsDenialInsteadOfThrowing()
    {
        var result = DirectoryListing.Read(new FakeFileSystem(), Root);

        Assert.True(result.AccessDenied);
    }

    [Fact]
    public void ReadOrdered_AppliesStoredOrder()
    {
        var fileSystem = new FakeFileSystem();
        fileSystem.AddDirectory(Root,
            new RawEntry("a.txt", EntryKind.File),
            new RawEntry("b.txt", EntryKind.File),
            new RawEntry("c.txt", EntryKind.File));

        var result = DirectoryListing.ReadOrdered(fileSystem, Root, new[] { "c.txt" });

        Assert.Equal(new[] { "c.txt", "a.txt", "b.txt" }, result.Entries.Select(entry => entry.Name));
    }
}
