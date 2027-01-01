using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;

namespace MDRG_Analyzer_Multi_Platform;

/// <summary>Replacement for MessageBox.Show, which Avalonia does not have.</summary>
public static class Dialogs
{
    /// <returns>The label of the button pressed, or null if the window was closed.</returns>
    public static Task<string?> Show(Window owner, string title, string text, params string[] buttons)
    {
        if (buttons.Length == 0) buttons = new[] { Loc.S("DialogOk") };

        var window = new Window
        {
            Title = title,
            SizeToContent = SizeToContent.Height,
            Width = 520,
            MaxHeight = 600,
            CanResize = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            RequestedThemeVariant = owner.RequestedThemeVariant
        };

        var row = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Spacing = 8,
            Margin = new Thickness(0, 12, 0, 0)
        };
        foreach (var label in buttons)
        {
            var button = new Button { Content = label, MinWidth = 80 };
            button.Click += (_, _) => window.Close(label);
            row.Children.Add(button);
        }

        var panel = new DockPanel { Margin = new Thickness(16) };
        DockPanel.SetDock(row, Dock.Bottom);
        panel.Children.Add(row);
        panel.Children.Add(new ScrollViewer
        {
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Content = new SelectableTextBlock { Text = text, TextWrapping = TextWrapping.Wrap }
        });
        window.Content = panel;

        return window.ShowDialog<string?>(owner);
    }
}
