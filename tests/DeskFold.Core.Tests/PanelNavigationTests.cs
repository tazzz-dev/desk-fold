using DeskFold.Core;
using Xunit;

namespace DeskFold.Core.Tests;

public sealed class PanelNavigationTests
{
    [Fact]
    public void TryEnter_BuildsRelativePathFromRoot()
    {
        var navigation = new PanelNavigation();

        Assert.True(navigation.TryEnter("Laporan 2026"));
        Assert.True(navigation.TryEnter("Januari"));

        Assert.Equal("Laporan 2026/Januari", navigation.CurrentRelativePath);
    }

    [Fact]
    public void Up_RemovesOneSegmentAndStopsAtRoot()
    {
        var navigation = new PanelNavigation();
        navigation.TryEnter("a");
        navigation.TryEnter("b");

        Assert.True(navigation.Up());
        Assert.Equal("a", navigation.CurrentRelativePath);
        Assert.True(navigation.Up());
        Assert.Equal(string.Empty, navigation.CurrentRelativePath);
        Assert.False(navigation.Up());
    }

    [Fact]
    public void GetBreadcrumbs_StartsWithRootThenAccumulates()
    {
        var navigation = new PanelNavigation();
        navigation.TryEnter("Kerja");
        navigation.TryEnter("Rapat Ünïcode");

        var breadcrumbs = navigation.GetBreadcrumbs("DeskFold");

        Assert.Equal(new[] { "DeskFold", "Kerja", "Rapat Ünïcode" }, breadcrumbs.Select(segment => segment.Label));
        Assert.Equal(new[] { string.Empty, "Kerja", "Kerja/Rapat Ünïcode" }, breadcrumbs.Select(segment => segment.RelativePath));
    }

    [Fact]
    public void Reset_ReturnsToRoot()
    {
        var navigation = new PanelNavigation();
        navigation.TryEnter("a");

        navigation.Reset();

        Assert.Equal(string.Empty, navigation.CurrentRelativePath);
        Assert.Single(navigation.GetBreadcrumbs("root"));
    }

    [Fact]
    public void TryEnter_RejectsNamesWithSeparators()
    {
        var navigation = new PanelNavigation();

        Assert.False(navigation.TryEnter("a/b"));
        Assert.False(navigation.TryEnter(@"a\b"));
        Assert.False(navigation.TryEnter(".."));
        Assert.False(navigation.TryEnter("   "));
        Assert.Equal(string.Empty, navigation.CurrentRelativePath);
    }

    [Fact]
    public void ResolveAbsolute_CombinesRootWithRelativePath()
    {
        var navigation = new PanelNavigation();
        navigation.TryEnter("Kerja");
        navigation.TryEnter("Rapat");

        var absolute = navigation.ResolveAbsolute(@"D:\Kerja");

        Assert.Equal(Path.Combine(@"D:\Kerja", "Kerja", "Rapat"), absolute);
    }
}
