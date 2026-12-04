using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Media;
using ArkaSoft.Notepad.UI.Helpers;
using ArkaSoft.Notepad.UI.Services;

namespace ArkaSoft.Notepad.UI.Models;

public sealed class DocumentTab : INotifyPropertyChanged
{
    private string? _filePath;
    private bool _isDirty;
    private string _encodingLabel;
    private bool _isRightToLeft;
    private double _scrollVertical;
    private double _scrollHorizontal;
    private readonly List<(int Start, int Length)> _highlights = new();

    public DocumentTab(RichTextBox editor, Encoding encoding, string encodingLabel, string? filePath)
    {
        Editor = editor;
        TextLayout = new BilingualText(editor);
        LastText = editor.GetText();
        Encoding = encoding;
        _encodingLabel = encodingLabel;
        _filePath = filePath;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public RichTextBox Editor { get; }
    public BilingualText TextLayout { get; }
    public string LastText { get; set; }

    /// <summary>Layout host that pairs the editor with its line-number gutter.</summary>
    public Grid Host { get; internal set; } = new();

    /// <summary>Canvas that hosts line numbers for LTR paragraphs.</summary>
    public Canvas Gutter { get; internal set; } = new();

    /// <summary>Canvas that hosts line numbers for RTL paragraphs.</summary>
    public Canvas RightGutter { get; internal set; } = new();

    /// <summary>Visible vertical scrollbar hosted at the outer edge of the editor.</summary>
    public ScrollBar VerticalScrollBar { get; internal set; } = new();

    /// <summary>Prevents many layout/scroll notifications from queuing duplicate renders.</summary>
    public bool GutterUpdateQueued { get; set; }

    /// <summary>Last known write time of the file on disk, for change detection.</summary>
    public DateTime LastWriteStamp { get; set; }

    /// <summary>Set when the file changed on disk while the tab was not visible.</summary>
    public bool PendingDiskChange { get; set; }

    /// <summary>Incremented when a batched direction change starts, so an older
    /// chunked run stops when a newer one (or an edit) supersedes it.</summary>
    public int DirectionApplyGeneration { get; set; }

    /// <summary>When true the active tab is shown rendered as HTML (WebView2).</summary>
    public bool RenderHtml { get; set; }

    public Encoding Encoding { get; set; }

    public IReadOnlyList<(int Start, int Length)> Highlights => _highlights;

    public string? FilePath
    {
        get => _filePath;
        set
        {
            if (_filePath != value)
            {
                _filePath = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(FileName));
                OnPropertyChanged(nameof(Title));
            }
        }
    }

    public string FileName => FilePath is null
        ? LocalizationService.Get("Untitled")
        : Path.GetFileName(FilePath);

    public bool IsDirty
    {
        get => _isDirty;
        set
        {
            if (_isDirty != value)
            {
                _isDirty = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(Title));
            }
        }
    }

    public string Title => IsDirty ? $"● {FileName}" : FileName;

    public string EncodingLabel
    {
        get => _encodingLabel;
        set
        {
            if (_encodingLabel != value)
            {
                _encodingLabel = value;
                OnPropertyChanged();
            }
        }
    }

    public bool IsRightToLeft
    {
        get => _isRightToLeft;
        set
        {
            if (_isRightToLeft != value)
            {
                _isRightToLeft = value;
                OnPropertyChanged();
            }
        }
    }

    public double ScrollVertical
    {
        get => _scrollVertical;
        set => _scrollVertical = value;
    }

    public double ScrollHorizontal
    {
        get => _scrollHorizontal;
        set => _scrollHorizontal = value;
    }

    public void SetHighlights(IEnumerable<(int Start, int Length)> ranges)
    {
        _highlights.Clear();
        _highlights.AddRange(ranges);
    }

    public void ClearHighlights() => _highlights.Clear();

    public void RefreshTitle()
    {
        OnPropertyChanged(nameof(FileName));
        OnPropertyChanged(nameof(Title));
    }

    private void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
