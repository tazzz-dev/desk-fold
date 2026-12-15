namespace DeskFold.Core;

public static class GridGeometry
{
    public const int PanelGap = 8;

    public static GridCell Snap(double left, double top, GridSpec spec, RectI workArea)
    {
        var stride = Math.Max(1, spec.Stride);
        var maxColumn = Math.Max(0, (workArea.Width - spec.CellSize) / stride);
        var maxRow = Math.Max(0, (workArea.Height - spec.CellSize) / stride);
        var column = (int)Math.Round((left - workArea.X) / stride, MidpointRounding.AwayFromZero);
        var row = (int)Math.Round((top - workArea.Y) / stride, MidpointRounding.AwayFromZero);
        return new GridCell(Math.Clamp(column, 0, maxColumn), Math.Clamp(row, 0, maxRow));
    }

    public static PointI ToPixel(GridCell cell, GridSpec spec, RectI workArea)
    {
        var stride = Math.Max(1, spec.Stride);
        var maxColumn = Math.Max(0, (workArea.Width - spec.CellSize) / stride);
        var maxRow = Math.Max(0, (workArea.Height - spec.CellSize) / stride);
        var column = Math.Clamp(cell.Column, 0, maxColumn);
        var row = Math.Clamp(cell.Row, 0, maxRow);
        return new PointI(workArea.X + (column * stride), workArea.Y + (row * stride));
    }

    public static GridCell Clamp(GridCell cell, GridSpec spec, RectI workArea)
    {
        var stride = Math.Max(1, spec.Stride);
        var maxColumn = Math.Max(0, (workArea.Width - spec.CellSize) / stride);
        var maxRow = Math.Max(0, (workArea.Height - spec.CellSize) / stride);
        return new GridCell(Math.Clamp(cell.Column, 0, maxColumn), Math.Clamp(cell.Row, 0, maxRow));
    }

    public static PanelPlacement PlacePanel(RectI tile, SizeI panel, RectI workArea)
    {
        var maxX = Math.Max(workArea.X, workArea.Right - panel.Width);
        var maxY = Math.Max(workArea.Y, workArea.Bottom - panel.Height);

        var spaceBelow = workArea.Bottom - tile.Bottom;
        var below = spaceBelow >= panel.Height + PanelGap;
        var spaceRight = workArea.Right - tile.X;
        var rightward = spaceRight >= panel.Width;

        var anchor = below
            ? (rightward ? PanelAnchor.BottomLeft : PanelAnchor.BottomRight)
            : (rightward ? PanelAnchor.TopLeft : PanelAnchor.TopRight);

        var x = rightward ? tile.X : tile.Right - panel.Width;
        var y = below ? tile.Bottom + PanelGap : tile.Y - PanelGap - panel.Height;

        return new PanelPlacement(anchor, Math.Clamp(x, workArea.X, maxX), Math.Clamp(y, workArea.Y, maxY));
    }
}
