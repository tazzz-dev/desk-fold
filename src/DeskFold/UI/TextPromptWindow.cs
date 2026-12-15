using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace DeskFold.UI;

public sealed class TextPromptWindow : Window
{
    private readonly TextBox _box;

    private TextPromptWindow(string title, string prompt, string initial)
    {
        Title = title;
        Width = 340;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        ShowInTaskbar = false;
        FontFamily = new System.Windows.Media.FontFamily("Segoe UI");
        FontSize = 12;

        _box = new TextBox
        {
            Text = initial,
            Margin = new Thickness(0, 6, 0, 12),
            Padding = new Thickness(4, 3, 4, 3)
        };

        var ok = new Button { Content = "Simpan", Width = 84, Padding = new Thickness(0, 3, 0, 3), IsDefault = true };
        var cancel = new Button { Content = "Batal", Width = 84, Padding = new Thickness(0, 3, 0, 3), IsCancel = true, Margin = new Thickness(8, 0, 0, 0) };

        ok.Click += (_, _) => DialogResult = true;

        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right
        };
        buttons.Children.Add(ok);
        buttons.Children.Add(cancel);

        var panel = new StackPanel { Margin = new Thickness(16) };
        panel.Children.Add(new TextBlock { Text = prompt, TextWrapping = TextWrapping.Wrap });
        panel.Children.Add(_box);
        panel.Children.Add(buttons);

        Content = panel;
        Loaded += (_, _) =>
        {
            _box.Focus();
            _box.SelectAll();
        };
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape)
            {
                DialogResult = false;
            }
        };
    }

    public static string? Ask(string title, string prompt, string initial)
    {
        var window = new TextPromptWindow(title, prompt, initial);
        return window.ShowDialog() == true ? window._box.Text.Trim() : null;
    }
}
