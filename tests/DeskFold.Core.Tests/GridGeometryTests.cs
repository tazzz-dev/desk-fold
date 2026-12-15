using DeskFold.Core;
using Xunit;

namespace DeskFold.Core.Tests;

public sealed class GridGeometryTests
{
    private static readonly GridSpec Spec = new(96, 16);
    private static readonly RectI Primary = new(0, 0, 1920, 1080);

    [Fact]
    public void Snap_RoundsToTheNearestCell()
    {
        Assert.Equal(new GridCell(1, 0), GridGeometry.Snap(100, 4, Spec, Primary));
        Assert.Equal(new GridCell(2, 1), GridGeometry.Snap(224, 118, Spec, Primary));
    }

    [Fact]
    public void Snap_ClampsToTheLastCellThatStillFits()
    {
        var bottomRight = GridGeometry.Snap(5000, 5000, Spec, Primary);
        var aboveLeft = GridGeometry.Snap(-400, -400, Spec, Primary);

        Assert.Equal(new GridCell((1920 - 96) / 112, (1080 - 96) / 112), bottomRight);
        Assert.Equal(new GridCell(0, 0), aboveLeft);
    }

    [Fact]
    public void ToPixel_OffsetsByWorkAreaOrigin()
    {
        var secondary = new RectI(1920, 0, 1920, 1080);

        var point = GridGeometry.ToPixel(new GridCell(2, 3), Spec, secondary);

        Assert.Equal(new PointI(1920 + (2 * 112), 3 * 112), point);
    }

    [Fact]
    public void Clamp_PullsCellsBackAfterResolutionShrinks()
    {
        var small = new RectI(0, 0, 500, 300);

        var clamped = GridGeometry.Clamp(new GridCell(10, 8), Spec, small);

        Assert.Equal(new GridCell((500 - 96) / 112, (300 - 96) / 112), clamped);
    }

    [Fact]
    public void PlacePanel_OpensBelowAndToTheRightWhenThereIsRoom()
    {
        var tile = new RectI(100, 100, 96, 120);
        var panel = new SizeI(400, 240);

        var placement = GridGeometry.PlacePanel(tile, panel, Primary);

        Assert.Equal(PanelAnchor.BottomLeft, placement.Anchor);
        Assert.Equal(100, placement.X);
        Assert.Equal(100 + 120 + GridGeometry.PanelGap, placement.Y);
    }

    [Fact]
    public void PlacePanel_FlipsRightEdgeToTheLeft()
    {
        var tile = new RectI(1800, 100, 96, 120);
        var panel = new SizeI(400, 240);

        var placement = GridGeometry.PlacePanel(tile, panel, Primary);

        Assert.Equal(PanelAnchor.BottomRight, placement.Anchor);
        Assert.Equal(1896 - 400, placement.X);
    }

    [Fact]
    public void PlacePanel_FlipsToAboveWhenTheBottomIsTight()
    {
        var tile = new RectI(100, 900, 96, 120);
        var panel = new SizeI(400, 240);

        var placement = GridGeometry.PlacePanel(tile, panel, Primary);

        Assert.Equal(PanelAnchor.TopLeft, placement.Anchor);
        Assert.Equal(900 - GridGeometry.PanelGap - 240, placement.Y);
    }

    [Fact]
    public void PlacePanel_ClampsInsideANarrowWorkArea()
    {
        var narrow = new RectI(0, 0, 200, 160);
        var tile = new RectI(0, 0, 96, 120);
        var panel = new SizeI(400, 300);

        var placement = GridGeometry.PlacePanel(tile, panel, narrow);

        Assert.Equal(0, placement.X);
        Assert.Equal(0, placement.Y);
    }
}
