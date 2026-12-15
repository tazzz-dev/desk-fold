using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using DeskFold.Core;
using DeskFold.Interop;

namespace DeskFold.Services;

public sealed class IconProvider : IDisposable
{
    private readonly Dictionary<string, BitmapSource> _cache = new(StringComparer.OrdinalIgnoreCase);
    private readonly Queue<string> _order = new();
    private readonly int _limit;
    private readonly BitmapSource _fallback;

    public IconProvider(int limit)
    {
        _limit = Math.Max(32, limit);
        _fallback = CreateFallback();
    }

    public BitmapSource Get(string path, EntryKind kind, int size)
    {
        var key = BuildKey(path, kind, size);
        if (_cache.TryGetValue(key, out var cached))
        {
            return cached;
        }

        var icon = Extract(path, kind, size) ?? _fallback;
        if (icon.CanFreeze)
        {
            icon.Freeze();
        }

        Remember(key, icon);
        return icon;
    }

    public void Dispose() => _cache.Clear();

    private void Remember(string key, BitmapSource icon)
    {
        _cache[key] = icon;
        _order.Enqueue(key);
        while (_order.Count > _limit)
        {
            var evicted = _order.Dequeue();
            if (!_order.Contains(evicted))
            {
                _cache.Remove(evicted);
            }
        }
    }

    private static string BuildKey(string path, EntryKind kind, int size)
    {
        if (kind == EntryKind.Folder)
        {
            return $"dir|{path}|{size}";
        }

        try
        {
            var info = new FileInfo(path);
            if (info.Exists)
            {
                return $"file|{path}|{info.LastWriteTimeUtc.Ticks}|{info.Length}|{size}";
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }

        return $"missing|{Path.GetExtension(path)}|{size}";
    }

    private static BitmapSource? Extract(string path, EntryKind kind, int size)
    {
        var factory = ShellItemFactory.TryCreateImageFactory(path);
        if (factory is not null)
        {
            try
            {
                var hresult = factory.GetImage(
                    new SIZE { Width = size, Height = size },
                    SIIGBF.IconOnly | SIIGBF.BiggerSizeOk,
                    out var hBitmap);

                if (hresult >= 0 && hBitmap != IntPtr.Zero)
                {
                    try
                    {
                        return FromHBitmap(hBitmap);
                    }
                    finally
                    {
                        NativeMethods.DeleteObject(hBitmap);
                    }
                }
            }
            finally
            {
                ShellItemFactory.Release(factory);
            }
        }

        return FromShellIcon(path, kind);
    }

    private static BitmapSource? FromHBitmap(IntPtr hBitmap)
    {
        try
        {
            using var bitmap = Image.FromHbitmap(hBitmap);
            using var stream = new MemoryStream();
            bitmap.Save(stream, ImageFormat.Png);
            stream.Position = 0;
            var decoder = new PngBitmapDecoder(
                stream,
                BitmapCreateOptions.PreservePixelFormat,
                BitmapCacheOption.OnLoad);
            var frame = decoder.Frames[0];
            frame.Freeze();
            return frame;
        }
        catch (ArgumentException)
        {
            return null;
        }
        catch (ExternalException)
        {
            return null;
        }
    }

    private static BitmapSource? FromShellIcon(string path, EntryKind kind)
    {
        var exists = kind == EntryKind.Folder ? Directory.Exists(path) : File.Exists(path);
        var target = exists ? path : kind == EntryKind.Folder ? "folder" : ".txt";
        var attributes = kind == EntryKind.Folder
            ? NativeMethods.FILE_ATTRIBUTE_DIRECTORY
            : NativeMethods.FILE_ATTRIBUTE_NORMAL;

        var flags = NativeMethods.SHGFI_ICON | NativeMethods.SHGFI_LARGEICON;
        if (!exists)
        {
            flags |= NativeMethods.SHGFI_USEFILEATTRIBUTES;
        }

        var info = new NativeMethods.SHFILEINFO();
        var result = NativeMethods.SHGetFileInfo(
            target,
            attributes,
            ref info,
            (uint)Marshal.SizeOf<NativeMethods.SHFILEINFO>(),
            flags);

        if (result == 0 || info.hIcon == IntPtr.Zero)
        {
            return null;
        }

        try
        {
            var source = Imaging.CreateBitmapSourceFromHIcon(
                info.hIcon,
                Int32Rect.Empty,
                BitmapSizeOptions.FromEmptyOptions());
            source.Freeze();
            return source;
        }
        finally
        {
            NativeMethods.DestroyIcon(info.hIcon);
        }
    }

    private static BitmapSource CreateFallback()
    {
        var drawingVisual = new DrawingVisual();
        using (var context = drawingVisual.RenderOpen())
        {
            var background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(0x5F, 0x6B, 0x7A));
            var page = new SolidColorBrush(System.Windows.Media.Color.FromRgb(0xF2, 0xF4, 0xF7));
            context.DrawRoundedRectangle(background, null, new Rect(2, 2, 28, 36), 3, 3);
            context.DrawRectangle(page, null, new Rect(7, 9, 18, 2));
            context.DrawRectangle(page, null, new Rect(7, 15, 18, 2));
            context.DrawRectangle(page, null, new Rect(7, 21, 12, 2));
        }

        var bitmap = new RenderTargetBitmap(32, 40, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(drawingVisual);
        bitmap.Freeze();
        return bitmap;
    }
}
