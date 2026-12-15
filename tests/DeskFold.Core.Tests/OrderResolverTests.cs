using DeskFold.Core;
using Xunit;

namespace DeskFold.Core.Tests;

public sealed class OrderResolverTests
{
    private static ListingEntry File(string name) => new(name, EntryKind.File);

    [Fact]
    public void Apply_KeepsStoredOrderThenAppendsNewNamesAlphabetically()
    {
        var order = new[] { "z.txt", "b.txt" };
        var entries = new[] { File("a.txt"), File("b.txt"), File("c.txt"), File("z.txt") };

        var result = OrderResolver.Apply(order, entries).Select(entry => entry.Name).ToArray();

        Assert.Equal(new[] { "z.txt", "b.txt", "a.txt", "c.txt" }, result);
    }

    [Fact]
    public void Apply_DropsOrderNamesThatNoLongerExist()
    {
        var result = OrderResolver.Apply(new[] { "gone.txt" }, new[] { File("b.txt"), File("a.txt") })
            .Select(entry => entry.Name)
            .ToArray();

        Assert.Equal(new[] { "a.txt", "b.txt" }, result);
    }

    [Fact]
    public void Apply_WithoutOrderSortsByNameIgnoringCase()
    {
        var result = OrderResolver.Apply(Array.Empty<string>(), new[] { File("cherry.txt"), File("Apple.txt"), File("banana.txt") })
            .Select(entry => entry.Name)
            .ToArray();

        Assert.Equal(new[] { "Apple.txt", "banana.txt", "cherry.txt" }, result);
    }

    [Fact]
    public void Apply_EmptyFolderYieldsEmptyResult()
    {
        Assert.Empty(OrderResolver.Apply(new[] { "anything.txt" }, Array.Empty<ListingEntry>()));
    }

    [Fact]
    public void Apply_MatchesOrderNamesIgnoringCaseAndKeepsDiskSpelling()
    {
        var result = OrderResolver.Apply(new[] { "LAPORAN.XLSX" }, new[] { File("laporan.xlsx"), File("a.txt") })
            .Select(entry => entry.Name)
            .ToArray();

        Assert.Equal(new[] { "laporan.xlsx", "a.txt" }, result);
    }

    [Fact]
    public void Prune_KeepsDiskSpellingAndDropsMissingAndDuplicateNames()
    {
        var pruned = OrderResolver.Prune(new[] { "Laporan.xlsx", "gone.txt", "laporan.xlsx" }, new[] { "laporan.xlsx", "catatan.docx" });

        Assert.Equal(new[] { "laporan.xlsx" }, pruned);
    }
}
