using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using DeskFold.Core;
using DeskFold.Services;

namespace DeskFold.UI;

public partial class FolderPanelWindow : Window
{
    public const double PanelWidth = (4 * 80) + 17 + 24;
    private const double RowHeight = 86;
    private const double EntryWidth = 80;
    private const int MaxRows = 3;
    private const double ExtraHeight = 58;

    private readonly DesktopController _controller;
    private readonly TileView _tile;
    private readonly PanelNavigation _navigation = new();
    private readonly List<EntryItem> _items = new();

    private FolderWatcher? _watcher;
    private bool _menuOpen;
    private bool _closed;

    private EntryItem? _pressedItem;
    private Point _pressPosition;
    private bool _dragging;
    private int _reorderTarget = -1;
    private Border? _highlighted;

    private EntryItem? _deleteCandidate;
    private TextBox? _renameBox;

    public FolderPanelWindow(DesktopController controller, TileView tile)
    {
        InitializeComponent();

        _controller = controller;
        _tile = tile;

        Frame.Background = Theme.PanelBackground;
        Frame.BorderBrush = Theme.PanelBorder;
        HintText.Foreground = Theme.TextMuted;
        StatusText.Foreground = Theme.TextMuted;
        ConfirmText.Foreground = Theme.Text;

        ConfirmYes.Click += (_, _) => ExecuteDelete();
        ConfirmNo.Click += (_, _) => CancelDelete();

        AllowDrop = true;
        DragOver += OnDragOver;
        Drop += OnDrop;
        PreviewKeyDown += OnPreviewKeyDown;
        Deactivated += OnDeactivated;
        Closed += OnPanelClosed;

        Reload();
    }

    public SizeI PanelSize { get; private set; } = new((int)PanelWidth, 220);

    public TileView Tile => _tile;

    public void FocusInput()
    {
        Activate();
        Focus();
    }

    private void Reload()
    {
        var directory = _navigation.ResolveAbsolute(_tile.Config.Path);
        IReadOnlyList<string> order = _navigation.CurrentRelativePath.Length == 0 ? _tile.Config.Order : Array.Empty<string>();
        var listing = _controller.ListOrdered(directory, order);

        ItemsHost.Children.Clear();
        _items.Clear();
        _renameBox = null;

        if (listing.AccessDenied)
        {
            ShowStatus("Folder tidak bisa dibaca. Periksa izin akses folder ini.", error: true);
            UpdatePanelSize(1);
            RenderBreadcrumbs();
            return;
        }

        foreach (var entry in listing.Entries)
        {
            var item = new EntryItem(entry, System.IO.Path.Combine(directory, entry.Name));
            _items.Add(item);
            ItemsHost.Children.Add(BuildEntryView(item));
        }

        if (listing.Entries.Count == 0)
        {
            ItemsHost.Children.Add(new TextBlock
            {
                Text = "Folder ini kosong.",
                Foreground = Theme.TextMuted,
                FontSize = 11.5,
                Margin = new Thickness(6, 12, 6, 0)
            });
        }

        UpdatePanelSize(Math.Max(1, listing.Entries.Count));
        RenderBreadcrumbs();
        AttachWatcher(directory);
    }

    private void UpdatePanelSize(int count)
    {
        var rows = Math.Clamp((count + 3) / 4, 1, MaxRows);
        Scroller.Height = (rows * RowHeight) + 2;
        var height = ExtraHeight + (rows * RowHeight);
        PanelSize = new SizeI((int)PanelWidth, (int)Math.Ceiling(height));
        Width = PanelWidth;
        Height = PanelSize.Height;
    }

    private void RenderBreadcrumbs()
    {
        BreadcrumbHost.Children.Clear();
        var segments = _navigation.GetBreadcrumbs(_tile.Label);

        for (var index = 0; index < segments.Count; index++)
        {
            if (index > 0)
            {
                BreadcrumbHost.Children.Add(new TextBlock
                {
                    Text = "›",
                    Foreground = Theme.TextMuted,
                    Margin = new Thickness(4, 0, 4, 0),
                    VerticalAlignment = VerticalAlignment.Center,
                    FontSize = 11
                });
            }

            var segment = segments[index];
            var isCurrent = index == segments.Count - 1;
            var link = new TextBlock
            {
                Text = segment.Label,
                Foreground = isCurrent ? Theme.Text : Theme.TextMuted,
                Cursor = Cursors.Hand,
                FontSize = 11.5,
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis,
                MaxWidth = 160
            };

            var target = segment.RelativePath;
            link.MouseLeftButtonUp += (_, _) => NavigateTo(target);
            BreadcrumbHost.Children.Add(link);
        }
    }

    private void NavigateTo(string relativePath)
    {
        if (relativePath == _navigation.CurrentRelativePath)
        {
            return;
        }

        _navigation.Reset();
        if (relativePath.Length > 0)
        {
            foreach (var part in relativePath.Split(PanelNavigation.Separator))
            {
                _navigation.TryEnter(part);
            }
        }

        ShowStatus(string.Empty);
        Reload();
    }

    private FrameworkElement BuildEntryView(EntryItem item)
    {
        var image = new Image
        {
            Source = _controller.Icon(item.FullPath, item.Entry.Kind, 64),
            Width = 42,
            Height = 42,
            Stretch = Stretch.Uniform
        };
        RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.HighQuality);

        var label = new TextBlock
        {
            Text = item.Entry.Name,
            TextTrimming = TextTrimming.CharacterEllipsis,
            TextAlignment = TextAlignment.Center,
            FontSize = 11,
            Foreground = Theme.Text,
            MaxWidth = EntryWidth - 8,
            Margin = new Thickness(1, 5, 1, 0)
        };

        var stack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        stack.Children.Add(image);
        stack.Children.Add(label);

        var container = new Border
        {
            Width = EntryWidth,
            Height = RowHeight,
            CornerRadius = new CornerRadius(8),
            Background = Brushes.Transparent,
            Child = stack,
            Tag = item,
            ToolTip = item.FullPath,
            Cursor = Cursors.Hand
        };

        item.Container = container;
        item.Label = label;
        item.Stack = stack;

        container.MouseEnter += (_, _) =>
        {
            if (!ReferenceEquals(_highlighted, container))
            {
                container.Background = Theme.ItemHover;
            }
        };
        container.MouseLeave += (_, _) =>
        {
            if (!ReferenceEquals(_highlighted, container))
            {
                container.Background = Brushes.Transparent;
            }
        };
        container.MouseLeftButtonDown += (_, e) => BeginPress(item, container, e);
        container.MouseMove += (_, e) => TrackDrag(item, container, e);
        container.MouseLeftButtonUp += (_, e) => EndPress(item, container, e);
        container.MouseRightButtonUp += (_, e) =>
        {
            e.Handled = true;
            ShowEntryMenu(item);
        };

        return container;
    }

    private void BeginPress(EntryItem item, Border container, MouseButtonEventArgs e)
    {
        _pressedItem = item;
        _pressPosition = e.GetPosition(this);
        _dragging = false;
        _reorderTarget = -1;
        container.CaptureMouse();
        e.Handled = true;
    }

    private void TrackDrag(EntryItem item, Border container, MouseEventArgs e)
    {
        if (!ReferenceEquals(_pressedItem, item) || e.LeftButton != MouseButtonState.Pressed)
        {
            return;
        }

        var position = e.GetPosition(this);
        if (!_dragging
            && Math.Abs(position.X - _pressPosition.X) < 4
            && Math.Abs(position.Y - _pressPosition.Y) < 4)
        {
            return;
        }

        _dragging = true;

        var inside = position.X >= 0 && position.Y >= 0 && position.X <= ActualWidth && position.Y <= ActualHeight;
        if (!inside)
        {
            _pressedItem = null;
            ClearHighlight();
            container.ReleaseMouseCapture();
            StartShellDrag(item, container);
            return;
        }

        UpdateReorderTarget(position);
    }

    private void EndPress(EntryItem item, Border container, MouseButtonEventArgs e)
    {
        if (!ReferenceEquals(_pressedItem, item))
        {
            return;
        }

        var wasDragging = _dragging;
        var target = _reorderTarget;

        _pressedItem = null;
        _dragging = false;
        _reorderTarget = -1;
        ClearHighlight();
        container.ReleaseMouseCapture();
        e.Handled = true;

        if (wasDragging)
        {
            if (target >= 0)
            {
                ApplyReorder(item, target);
            }

            return;
        }

        Activate(item);
    }

    private void UpdateReorderTarget(Point position)
    {
        var hit = InputHitTest(position) as DependencyObject;
        var target = FindItem(hit);
        var index = target is null ? -1 : _items.IndexOf(target);
        if (index == _reorderTarget)
        {
            return;
        }

        ClearHighlight();
        _reorderTarget = index;
        if (index >= 0 && _items[index].Container is { } border)
        {
            border.Background = Theme.ItemReorderTarget;
            _highlighted = border;
        }
    }

    private void ClearHighlight()
    {
        if (_highlighted is not null)
        {
            _highlighted.Background = Brushes.Transparent;
            _highlighted = null;
        }
    }

    private static EntryItem? FindItem(DependencyObject? hit)
    {
        while (hit is not null)
        {
            if (hit is Border { Tag: EntryItem item })
            {
                return item;
            }

            hit = VisualTreeHelper.GetParent(hit);
        }

        return null;
    }

    private void StartShellDrag(EntryItem item, Border container)
    {
        var data = new DataObject(DataFormats.FileDrop, new[] { item.FullPath });
        try
        {
            DragDrop.DoDragDrop(container, data, DragDropEffects.Copy | DragDropEffects.Move);
        }
        catch (COMException exception)
        {
            _controller.NotifyMessage("Gagal menyeret file: " + exception.Message);
        }

        Reload();
    }

    private void ApplyReorder(EntryItem source, int targetIndex)
    {
        if (_navigation.CurrentRelativePath.Length > 0)
        {
            ShowStatus("Urutan hanya bisa diubah di folder utama tile.", error: true);
            return;
        }

        var index = _items.IndexOf(source);
        if (index < 0 || index == targetIndex)
        {
            return;
        }

        var visible = _items.Select(item => item.Entry).ToList();
        _tile.Config.Order = OrderResolver.Reorder(_tile.Config.Order, visible, source.Entry.Name, targetIndex);
        _controller.Persist();
        Reload();
    }

    private void Activate(EntryItem item)
    {
        if (item.Entry.Kind == EntryKind.Folder)
        {
            if (_navigation.TryEnter(item.Entry.Name))
            {
                ShowStatus(string.Empty);
                Reload();
            }

            return;
        }

        if (!_controller.Launch(item.FullPath))
        {
            _controller.NotifyMessage($"Tidak bisa membuka \"{item.Entry.Name}\".");
        }
    }

    private void ShowEntryMenu(EntryItem item)
    {
        _menuOpen = true;
        var menu = new ContextMenu { Placement = PlacementMode.MousePoint };

        var rename = new MenuItem { Header = "Ganti nama" };
        rename.Click += (_, _) => BeginRename(item);

        var delete = new MenuItem { Header = "Hapus" };
        delete.Click += (_, _) => BeginDelete(item);

        menu.Items.Add(rename);
        menu.Items.Add(delete);
        menu.Closed += (_, _) => _menuOpen = false;
        menu.IsOpen = true;
    }

    private void BeginRename(EntryItem item)
    {
        if (item.Stack is null || item.Label is null || item.Container is null)
        {
            return;
        }

        var box = new TextBox
        {
            Text = item.Entry.Name,
            FontSize = 11,
            Width = EntryWidth - 10,
            Padding = new Thickness(2, 1, 2, 1),
            BorderBrush = Theme.Accent,
            VerticalContentAlignment = VerticalAlignment.Center
        };

        var index = item.Stack.Children.IndexOf(item.Label);
        item.Stack.Children.Remove(item.Label);
        item.Stack.Children.Insert(index, box);
        _renameBox = box;

        box.Focus();
        if (box.Text.Length > 0)
        {
            box.SelectAll();
        }

        box.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter)
            {
                e.Handled = true;
                CommitRename(item, box);
            }
            else if (e.Key == Key.Escape)
            {
                e.Handled = true;
                CancelRename(item, box);
            }
        };
    }

    private void CommitRename(EntryItem item, TextBox box)
    {
        var directory = _navigation.ResolveAbsolute(_tile.Config.Path);
        var proposed = box.Text.Trim();
        var verdict = _controller.ValidateRename(directory, item.Entry.Name, proposed);

        if (verdict.Status == RenameStatus.Unchanged)
        {
            Reload();
            return;
        }

        if (!verdict.Accepted)
        {
            box.BorderBrush = Theme.Danger;
            ShowStatus(verdict.Message ?? "Nama tidak valid.", error: true);
            return;
        }

        if (!_controller.Rename(directory, item.Entry.Name, proposed, out var error))
        {
            box.BorderBrush = Theme.Danger;
            ShowStatus(error ?? "Ganti nama gagal.", error: true);
            return;
        }

        ShowStatus(string.Empty);
        Reload();
    }

    private void CancelRename(EntryItem item, TextBox box)
    {
        if (item.Stack is null || item.Label is null)
        {
            return;
        }

        var index = item.Stack.Children.IndexOf(box);
        if (index < 0)
        {
            return;
        }

        item.Stack.Children.Remove(box);
        item.Stack.Children.Insert(index, item.Label);
        _renameBox = null;
    }

    private void BeginDelete(EntryItem item)
    {
        _deleteCandidate = item;
        ConfirmText.Text = $"Hapus \"{item.Entry.Name}\" ke Recycle Bin?";
        ConfirmText.Foreground = Theme.Text;
        ConfirmBar.Visibility = Visibility.Visible;
    }

    private void ExecuteDelete()
    {
        if (_deleteCandidate is null)
        {
            return;
        }

        _controller.DeleteToRecycleBin(new[] { _deleteCandidate.FullPath });
        _deleteCandidate = null;
        ConfirmBar.Visibility = Visibility.Collapsed;
        Reload();
    }

    private void CancelDelete()
    {
        _deleteCandidate = null;
        ConfirmBar.Visibility = Visibility.Collapsed;
    }

    private void AttachWatcher(string directory)
    {
        _watcher?.Dispose();
        _watcher = new FolderWatcher(directory);
        _watcher.Changed += (_, _) =>
        {
            if (!_closed)
            {
                Reload();
            }
        };
    }

    private void ShowStatus(string message, bool error = false)
    {
        StatusText.Text = message;
        StatusText.Foreground = error ? Theme.Danger : Theme.TextMuted;
    }

    private void OnDragOver(object sender, DragEventArgs e)
    {
        if (!e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            e.Effects = DragDropEffects.None;
            e.Handled = true;
            return;
        }

        var modifier = DropPlanner.ModifierFrom(
            (Keyboard.Modifiers & ModifierKeys.Shift) != 0,
            (Keyboard.Modifiers & ModifierKeys.Control) != 0);

        e.Effects = modifier == DropModifier.Control ? DragDropEffects.Copy : DragDropEffects.Move;
        e.Handled = true;
    }

    private void OnDrop(object sender, DragEventArgs e)
    {
        if (e.Data.GetData(DataFormats.FileDrop) is not string[] paths || paths.Length == 0)
        {
            return;
        }

        var modifier = DropPlanner.ModifierFrom(
            (Keyboard.Modifiers & ModifierKeys.Shift) != 0,
            (Keyboard.Modifiers & ModifierKeys.Control) != 0);

        var target = _navigation.ResolveAbsolute(_tile.Config.Path);
        _controller.DropInto(target, paths, modifier);
        e.Handled = true;
        Reload();
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            e.Handled = true;
            if (ConfirmBar.Visibility == Visibility.Visible)
            {
                CancelDelete();
            }
            else
            {
                Close();
            }

            return;
        }

        if (e.Key == Key.Back && _renameBox is null)
        {
            e.Handled = true;
            if (_navigation.Up())
            {
                ShowStatus(string.Empty);
                Reload();
            }
        }
    }

    private void OnDeactivated(object? sender, EventArgs e)
    {
        if (_menuOpen || _renameBox is not null)
        {
            return;
        }

        _controller.ClosePanel(this);
    }

    private void OnPanelClosed(object? sender, EventArgs e)
    {
        _closed = true;
        _watcher?.Dispose();
        _watcher = null;
        _controller.PanelClosed(this);
    }

    private sealed class EntryItem
    {
        public EntryItem(ListingEntry entry, string fullPath)
        {
            Entry = entry;
            FullPath = fullPath;
        }

        public ListingEntry Entry { get; }

        public string FullPath { get; }

        public Border? Container { get; set; }

        public TextBlock? Label { get; set; }

        public StackPanel? Stack { get; set; }
    }
}
