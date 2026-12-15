using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using DeskFold.Core;
using DeskFold.Interop;

namespace DeskFold.UI;

public sealed class DesktopLayerHost : Window
{
    private readonly Canvas _canvas;
    private readonly List<TileView> _tiles = new();
    private HwndSource? _source;

    public DesktopLayerHost(string deviceName, RectI workAreaPixels, double scale, GridSpec spec)
    {
        DeviceName = deviceName;
        Spec = spec;

        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ShowInTaskbar = false;
        Topmost = false;
        ShowActivated = false;
        Focusable = false;
        WindowStartupLocation = WindowStartupLocation.Manual;
        UseLayoutRounding = true;

        _canvas = new Canvas();
        Content = _canvas;
        ContentRendered += (_, _) => EnsureAtBottom();

        ApplyLayout(workAreaPixels, scale);
    }

    public string DeviceName { get; }

    public GridSpec Spec { get; }

    public RectI LocalWorkArea { get; private set; }

    public RectI WorkAreaPixels { get; private set; }

    public PointI AbsoluteOrigin { get; private set; }

    public double Scale { get; private set; } = 1.0;

    public IReadOnlyList<TileView> Tiles => _tiles;

    public void ApplyLayout(RectI workAreaPixels, double scale)
    {
        Scale = scale <= 0 ? 1.0 : scale;
        WorkAreaPixels = workAreaPixels;

        var width = (int)Math.Round(workAreaPixels.Width / Scale);
        var height = (int)Math.Round(workAreaPixels.Height / Scale);
        AbsoluteOrigin = new PointI(
            (int)Math.Round(workAreaPixels.X / Scale),
            (int)Math.Round(workAreaPixels.Y / Scale));
        LocalWorkArea = new RectI(0, 0, width, height);

        Left = AbsoluteOrigin.X;
        Top = AbsoluteOrigin.Y;
        Width = Math.Max(1, width);
        Height = Math.Max(1, height);
    }

    public void AddTile(TileView tile, GridCell cell)
    {
        if (!_tiles.Contains(tile))
        {
            _tiles.Add(tile);
        }

        if (!_canvas.Children.Contains(tile))
        {
            _canvas.Children.Add(tile);
        }

        PlaceTile(tile, cell);
    }

    public void RemoveTile(TileView tile)
    {
        _tiles.Remove(tile);
        _canvas.Children.Remove(tile);
    }

    public void PlaceTile(TileView tile, GridCell cell)
    {
        var point = GridGeometry.ToPixel(cell, Spec, LocalWorkArea);
        Canvas.SetLeft(tile, point.X);
        Canvas.SetTop(tile, point.Y);
    }

    public GridCell CellOf(TileView tile) =>
        GridGeometry.Snap(Canvas.GetLeft(tile), Canvas.GetTop(tile), Spec, LocalWorkArea);

    public void MoveTile(TileView tile, Point topLeft)
    {
        var maxX = Math.Max(LocalWorkArea.X, LocalWorkArea.Right - TileView.CellSize);
        var maxY = Math.Max(LocalWorkArea.Y, LocalWorkArea.Bottom - TileView.TotalHeight);
        Canvas.SetLeft(tile, Math.Clamp(topLeft.X, LocalWorkArea.X, maxX));
        Canvas.SetTop(tile, Math.Clamp(topLeft.Y, LocalWorkArea.Y, maxY));
    }

    public RectI AbsoluteRectOf(TileView tile) => new(
        AbsoluteOrigin.X + (int)Math.Round(Canvas.GetLeft(tile)),
        AbsoluteOrigin.Y + (int)Math.Round(Canvas.GetTop(tile)),
        (int)TileView.CellSize,
        (int)TileView.TotalHeight);

    public void EnsureAtBottom()
    {
        var handle = new WindowInteropHelper(this).Handle;
        if (handle == IntPtr.Zero)
        {
            return;
        }

        var anchor = FindDesktopAnchor(handle);
        if (anchor == handle)
        {
            return;
        }

        NativeMethods.SetWindowPos(
            handle,
            anchor,
            0,
            0,
            0,
            0,
            NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOACTIVATE);
    }

    private static IntPtr FindDesktopAnchor(IntPtr ownHandle)
    {
        var host = FindDesktopHost();
        if (host == IntPtr.Zero)
        {
            return NativeMethods.HWND_BOTTOM;
        }

        var above = NativeMethods.GetWindow(host, NativeMethods.GW_HWNDPREV);
        if (above == ownHandle)
        {
            return ownHandle;
        }

        return above != IntPtr.Zero ? above : host;
    }

    private static IntPtr FindDesktopHost()
    {
        var progman = NativeMethods.FindWindow("Progman", null);
        if (progman != IntPtr.Zero && HostsDesktopIcons(progman))
        {
            return progman;
        }

        var found = IntPtr.Zero;
        NativeMethods.EnumWindows(
            (handle, _) =>
            {
                if (!HostsDesktopIcons(handle))
                {
                    return true;
                }

                found = handle;
                return false;
            },
            IntPtr.Zero);

        return found != IntPtr.Zero ? found : progman;
    }

    private static bool HostsDesktopIcons(IntPtr handle) =>
        NativeMethods.FindWindowEx(handle, IntPtr.Zero, "SHELLDLL_DefView", null) != IntPtr.Zero;

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        var handle = new WindowInteropHelper(this).Handle;
        var style = NativeMethods.GetWindowLongPtr(handle, NativeMethods.GWL_EXSTYLE).ToInt64();
        NativeMethods.SetWindowLongPtr(
            handle,
            NativeMethods.GWL_EXSTYLE,
            new IntPtr(style | NativeMethods.WS_EX_TOOLWINDOW | NativeMethods.WS_EX_NOACTIVATE));

        _source = HwndSource.FromHwnd(handle);
        _source?.AddHook(WndProc);
        EnsureAtBottom();
    }

    protected override void OnClosed(EventArgs e)
    {
        if (_source is not null)
        {
            _source.RemoveHook(WndProc);
            _source = null;
        }

        base.OnClosed(e);
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        switch (msg)
        {
            case NativeMethods.WM_MOUSEACTIVATE:
                handled = true;
                return new IntPtr(NativeMethods.MA_NOACTIVATE);

            case NativeMethods.WM_ACTIVATEAPP:
                Dispatcher.BeginInvoke(new Action(EnsureAtBottom));
                break;

            case NativeMethods.WM_WINDOWPOSCHANGING:
                if (!ForceDesktopAnchor(lParam))
                {
                    return IntPtr.Zero;
                }

                break;

            case NativeMethods.WM_NCHITTEST:
                if (IsOverTile(lParam))
                {
                    return IntPtr.Zero;
                }

                handled = true;
                return new IntPtr(NativeMethods.HTTRANSPARENT);
        }

        return IntPtr.Zero;
    }

    private static bool ForceDesktopAnchor(IntPtr lParam)
    {
        try
        {
            var position = Marshal.PtrToStructure<NativeMethods.WINDOWPOS>(lParam);
            if ((position.flags & NativeMethods.SWP_NOZORDER) != 0)
            {
                return false;
            }

            var anchor = FindDesktopAnchor(position.hwnd);
            if (anchor == position.hwnd || position.hwndInsertAfter == anchor)
            {
                return false;
            }

            position.hwndInsertAfter = anchor;
            Marshal.StructureToPtr(position, lParam, fDeleteOld: false);
            return true;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    private bool IsOverTile(IntPtr lParam)
    {
        if (ActualWidth <= 0 || ActualHeight <= 0)
        {
            return false;
        }

        var packed = lParam.ToInt64();
        var screenX = (short)(packed & 0xFFFF);
        var screenY = (short)((packed >> 16) & 0xFFFF);

        var scale = VisualTreeHelper.GetDpi(this).DpiScaleX;
        if (scale <= 0)
        {
            scale = 1.0;
        }

        var local = new Point((screenX / scale) - Left, (screenY / scale) - Top);

        if (local.X < 0 || local.Y < 0 || local.X > ActualWidth || local.Y > ActualHeight)
        {
            return false;
        }

        var hit = InputHitTest(local) as DependencyObject;
        while (hit is not null)
        {
            if (hit is TileView)
            {
                return true;
            }

            hit = hit is Visual or Visual3D
                ? VisualTreeHelper.GetParent(hit)
                : LogicalTreeHelper.GetParent(hit);
        }

        return false;
    }
}
