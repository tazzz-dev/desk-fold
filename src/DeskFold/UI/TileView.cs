using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using DeskFold.Core;

namespace DeskFold.UI;

public enum TileState
{
    Loading,
    Ready,
    Missing,
    AccessDenied
}

public sealed record TileIcon(BitmapSource Image, EntryKind Kind);

public sealed class TileView : FrameworkElement
{
    public const double CellSize = 96;
    public const double LabelHeight = 20;
    public const double TotalHeight = CellSize + LabelHeight;


    private static readonly Typeface StateTypeface =
        new(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);

    private IReadOnlyList<TileIcon> _icons = Array.Empty<TileIcon>();
    private TileState _state = TileState.Loading;
    private int _overflow;
    private bool _hovered;
    private bool _pressed;
    private bool _dragging;
    private Point _pressPoint;
    private Vector _dragOffset;

    public TileView(FolderTileConfig config)
    {
        Config = config;
        Width = CellSize;
        Height = TotalHeight;
        Cursor = Cursors.Hand;
        SnapsToDevicePixels = true;
        ToolTip = config.Path;
        RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.HighQuality);
    }

    public event EventHandler? Clicked;

    public event EventHandler<Point>? MenuRequested;

    public event EventHandler<Point>? Dragged;

    public event EventHandler? DragCompleted;

    public FolderTileConfig Config { get; }

    public TileState State => _state;

    public string Label
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(Config.Name))
            {
                return Config.Name;
            }

            var trimmed = Config.Path.TrimEnd('\\', '/');
            var name = System.IO.Path.GetFileName(trimmed);
            return string.IsNullOrEmpty(name) ? Config.Path : name;
        }
    }

    public void SetPreview(IReadOnlyList<TileIcon> icons, int overflow)
    {
        _icons = icons;
        _overflow = overflow;
        _state = TileState.Ready;
        InvalidateVisual();
    }

    public void SetMissing()
    {
        _state = TileState.Missing;
        _overflow = 0;
        InvalidateVisual();
    }

    public void SetAccessDenied()
    {
        _state = TileState.AccessDenied;
        _overflow = 0;
        InvalidateVisual();
    }

    public void Refresh()
    {
        ToolTip = Config.Path;
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        var pixelsPerDip = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        var box = new Rect(0, 0, CellSize, CellSize);
        var pen = new Pen(_hovered ? Theme.TileBorderHover : Theme.TileBorder, _hovered ? 1.6 : 1.0);

        drawingContext.DrawRoundedRectangle(Theme.TileBackground, pen, box, 12, 12);

        if (_state == TileState.Ready)
        {
            DrawPreview(drawingContext);
        }
        else
        {
            DrawState(drawingContext, pixelsPerDip);
        }

        DrawLabel(drawingContext, pixelsPerDip);
    }

    protected override void OnMouseEnter(MouseEventArgs e)
    {
        base.OnMouseEnter(e);
        _hovered = true;
        InvalidateVisual();
    }

    protected override void OnMouseLeave(MouseEventArgs e)
    {
        base.OnMouseLeave(e);
        _hovered = false;
        InvalidateVisual();
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        _pressed = true;
        _dragging = false;
        _pressPoint = e.GetPosition(this);
        CaptureMouse();
        e.Handled = true;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (!_pressed || Parent is not Canvas canvas)
        {
            return;
        }

        var position = e.GetPosition(this);
        if (!_dragging
            && (Math.Abs(position.X - _pressPoint.X) > 4 || Math.Abs(position.Y - _pressPoint.Y) > 4))
        {
            var inCanvas = e.GetPosition(canvas);
            _dragOffset = new Vector(
                inCanvas.X - Canvas.GetLeft(this),
                inCanvas.Y - Canvas.GetTop(this));
            _dragging = true;
            Opacity = 0.85;
        }

        if (!_dragging)
        {
            return;
        }

        var pointer = e.GetPosition(canvas);
        Dragged?.Invoke(this, new Point(pointer.X - _dragOffset.X, pointer.Y - _dragOffset.Y));
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonUp(e);
        if (!_pressed)
        {
            return;
        }

        _pressed = false;
        ReleaseMouseCapture();
        e.Handled = true;

        if (_dragging)
        {
            _dragging = false;
            Opacity = 1.0;
            DragCompleted?.Invoke(this, EventArgs.Empty);
            return;
        }

        Clicked?.Invoke(this, EventArgs.Empty);
    }

    protected override void OnMouseRightButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseRightButtonUp(e);
        e.Handled = true;
        MenuRequested?.Invoke(this, PointToScreen(e.GetPosition(this)));
    }

    protected override void OnLostMouseCapture(MouseEventArgs e)
    {
        base.OnLostMouseCapture(e);
        if (!_dragging)
        {
            _pressed = false;
        }
    }

    private void DrawPreview(DrawingContext drawingContext)
    {
        var pixelsPerDip = VisualTreeHelper.GetDpi(this).PixelsPerDip;

        if (_icons.Count == 0)
        {
            var text = BuildText("Kosong", 11, Theme.TextMuted, pixelsPerDip);
            text.TextAlignment = TextAlignment.Center;
            text.MaxTextWidth = CellSize;
            drawingContext.DrawText(text, new Point(0, 40));
            return;
        }

        var slots = new[]
        {
            new Rect(9, 9, 36, 36),
            new Rect(51, 9, 36, 36),
            new Rect(9, 51, 36, 36),
            new Rect(51, 51, 36, 36)
        };

        for (var index = 0; index < _icons.Count && index < slots.Length; index++)
        {
            drawingContext.DrawImage(_icons[index].Image, slots[index]);
        }

        if (_overflow <= 0)
        {
            return;
        }

        var badgeCenter = new Point(84, 84);
        drawingContext.DrawEllipse(Theme.Accent, null, badgeCenter, 12.5, 12.5);
        var badge = BuildText($"+{_overflow}", 10.5, Brushes.White, pixelsPerDip);
        badge.TextAlignment = TextAlignment.Center;
        badge.MaxTextWidth = 25;
        drawingContext.DrawText(badge, new Point(badgeCenter.X - 12.5, badgeCenter.Y - 8));
    }

    private void DrawState(DrawingContext drawingContext, double pixelsPerDip)
    {
        var message = _state switch
        {
            TileState.Missing => "Folder tidak ditemukan",
            TileState.AccessDenied => "Akses ditolak",
            _ => "Memuat…"
        };

        var warning = BuildText("!", 22, _state == TileState.AccessDenied ? Theme.Danger : Theme.TextMuted, pixelsPerDip);
        warning.TextAlignment = TextAlignment.Center;
        warning.MaxTextWidth = CellSize;
        drawingContext.DrawText(warning, new Point(0, 22));

        var lines = Wrap(message, 78, 10.5, Theme.TextMuted, pixelsPerDip);
        var y = 46.0;
        foreach (var line in lines)
        {
            drawingContext.DrawText(line, new Point(0, y));
            y += line.Height;
        }
    }

    private void DrawLabel(DrawingContext drawingContext, double pixelsPerDip)
    {
        var label = BuildText(Label, 11.5, Theme.Text, pixelsPerDip);
        label.MaxTextWidth = CellSize;
        label.MaxTextHeight = LabelHeight;
        label.TextAlignment = TextAlignment.Center;
        label.Trimming = TextTrimming.CharacterEllipsis;
        drawingContext.DrawText(label, new Point(0, CellSize + 3));
    }

    private static IEnumerable<FormattedText> Wrap(string message, double maxWidth, double size, Brush brush, double pixelsPerDip)
    {
        var words = message.Split(' ');
        var current = string.Empty;
        var lines = new List<FormattedText>();

        foreach (var word in words)
        {
            var candidate = current.Length == 0 ? word : current + " " + word;
            var probe = BuildText(candidate, size, brush, pixelsPerDip);
            if (probe.Width > maxWidth && current.Length > 0)
            {
                lines.Add(Center(current, maxWidth, size, brush, pixelsPerDip));
                current = word;
            }
            else
            {
                current = candidate;
            }
        }

        if (current.Length > 0)
        {
            lines.Add(Center(current, maxWidth, size, brush, pixelsPerDip));
        }

        return lines;
    }

    private static FormattedText Center(string text, double maxWidth, double size, Brush brush, double pixelsPerDip)
    {
        var formatted = BuildText(text, size, brush, pixelsPerDip);
        formatted.TextAlignment = TextAlignment.Center;
        formatted.MaxTextWidth = maxWidth;
        return formatted;
    }

    private static FormattedText BuildText(string text, double size, Brush brush, double pixelsPerDip) =>
        new(
            text,
            CultureInfo.CurrentUICulture,
            FlowDirection.LeftToRight,
            StateTypeface,
            size,
            brush,
            pixelsPerDip);
}
