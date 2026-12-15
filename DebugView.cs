using System;
using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;

namespace MDRG_Analyzer_Multi_Platform;

public partial class MainWindow
{
    private const int DebugLineLength = 130;

    // A ListBox only draws the rows on screen, unlike one huge TextBox.
    private void ShowDebugText(string text)
    {
        var rows = new List<string>();
        foreach (var line in text.ReplaceLineEndings("\n").Split('\n'))
        {
            int start = 0;
            do
            {
                int length = Math.Min(DebugLineLength, line.Length - start);
                // Don't cut an emoji (surrogate pair) in half.
                if (length > 1 && char.IsHighSurrogate(line[start + length - 1])) length--;
                rows.Add(line.Substring(start, length));
                start += length;
            } while (start < line.Length);
        }
        debugTextBox.ItemsSource = rows;
        debugTextBox.Tag = text; // the original, for copying
    }

    private async void CopyDebugText_Click(object? sender, RoutedEventArgs e)
    {
        if (Clipboard is { } clipboard)
            await clipboard.SetTextAsync(debugTextBox.Tag as string ?? "");
    }
}
