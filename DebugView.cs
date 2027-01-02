using System;
using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;

namespace MDRG_Analyzer_Multi_Platform;

public partial class MainWindow
{
    private const int DebugLineLength = 130;
    private string _debugFallbackText = ""; // shown when no save is loaded
    private bool _debugDirty = true;        // rows need to be (re)built before the next display

    // The Debug tab is lazy: rows are built only when the tab is first selected
    // (see the IsVisibleProperty hook in the MainWindow constructor), and the full
    // text is never retained — it is re-serialized from the save on demand.
    // A ListBox only draws the rows on screen, unlike one huge TextBox.
    // The wrapped lines are computed on demand, so a large file doesn't
    // materialize (and retain) one string per wrapped line.
    private void ShowDebugText(string text)
    {
        _debugFallbackText = text;
        InvalidateDebugRows();
    }

    private void InvalidateDebugRows()
    {
        _debugDirty = true;
        if (tabPage3.IsVisible) BuildDebugRows();
    }

    private void BuildDebugRows()
    {
        if (!_debugDirty) return;
        _debugDirty = false;
        debugTextBox.ItemsSource = new WrappedLines(GetDebugText());
    }

    private string GetDebugText() => _save?.ToJson() ?? _debugFallbackText;

    private async void CopyDebugText_Click(object? sender, RoutedEventArgs e)
    {
        if (Clipboard is { } clipboard)
            await clipboard.SetTextAsync(GetDebugText());
    }

    /// <summary>
    /// Fixed-width wrapped view of a string. Only the start offset and length of each
    /// wrapped line are stored; the substring is materialized when a row is displayed.
    /// </summary>
    private sealed class WrappedLines : IReadOnlyList<string>
    {
        private readonly string _text;
        private readonly List<int> _start = new();
        private readonly List<int> _length = new();

        public WrappedLines(string text)
        {
            _text = text;
            int i = 0;
            while (true)
            {
                int lineStart = i;
                while (i < text.Length && text[i] != '\n' && text[i] != '\r') i++;
                AddWrapped(lineStart, i);
                if (i >= text.Length) break;
                i++; // skip '\n'
                if (i < text.Length && text[i] == '\n' && text[i - 1] == '\r') i++; // skip the '\n' of "\r\n"
            }
        }

        public int Count => _start.Count;

        public string this[int index] => _text.Substring(_start[index], _length[index]);

        public IEnumerator<string> GetEnumerator()
        {
            for (int i = 0; i < _start.Count; i++) yield return this[i];
        }

        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();

        private void AddWrapped(int lineStart, int lineEnd)
        {
            int start = lineStart;
            do
            {
                int length = Math.Min(DebugLineLength, lineEnd - start);
                // Don't cut an emoji (surrogate pair) in half.
                if (length > 1 && char.IsHighSurrogate(_text[start + length - 1])) length--;
                _start.Add(start);
                _length.Add(length);
                start += length;
            } while (start < lineEnd);
        }
    }
}
