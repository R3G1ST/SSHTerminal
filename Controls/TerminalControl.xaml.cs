using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace SSHTerminal.Controls;

public partial class TerminalControl : UserControl
{
    private readonly List<TerminalLine> _lines = new();
    private readonly StringBuilder _currentLine = new();
    private readonly DispatcherTimer _renderTimer;
    private int _cursorX;
    private bool _cursorVisible = true;
    private readonly List<string> _commandHistory = new();
    private int _historyIndex = -1;

    public event Action<string>? CommandSent;
    public event Action<string>? KeyPressed;

    public TerminalControl()
    {
        InitializeComponent();
        Focusable = true;

        _renderTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(500)
        };
        _renderTimer.Tick += (s, e) =>
        {
            _cursorVisible = !_cursorVisible;
            RenderTerminal();
        };
        _renderTimer.Start();

        Loaded += (s, e) => Focus();
        MouseLeftButtonDown += (s, e) => Focus();
    }

    public void SetFont(string fontFamily, int fontSize)
    {
        TerminalText.FontFamily = new FontFamily(fontFamily);
        TerminalText.FontSize = fontSize;
    }

    private void Grid_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        e.Handled = true;

        switch (e.Key)
        {
            case Key.Enter:
                var cmd = _currentLine.ToString();
                _commandHistory.Add(cmd);
                _historyIndex = _commandHistory.Count;
                _lines.Add(new TerminalLine { Text = cmd, Type = LineType.Command });
                _currentLine.Clear();
                _cursorX = 0;
                CommandSent?.Invoke(cmd);
                break;

            case Key.Back:
                if (_currentLine.Length > 0 && _cursorX > 0)
                {
                    _currentLine.Remove(_cursorX - 1, 1);
                    _cursorX--;
                }
                break;

            case Key.Delete:
                if (_cursorX < _currentLine.Length)
                {
                    _currentLine.Remove(_cursorX, 1);
                }
                break;

            case Key.Up:
                if (_historyIndex > 0)
                {
                    _historyIndex--;
                    ReplaceCurrentLine(_commandHistory[_historyIndex]);
                }
                break;

            case Key.Down:
                if (_historyIndex < _commandHistory.Count - 1)
                {
                    _historyIndex++;
                    ReplaceCurrentLine(_commandHistory[_historyIndex]);
                }
                else
                {
                    _historyIndex = _commandHistory.Count;
                    ReplaceCurrentLine("");
                }
                break;

            case Key.Left:
                _cursorX = Math.Max(0, _cursorX - 1);
                break;

            case Key.Right:
                _cursorX = Math.Min(_currentLine.Length, _cursorX + 1);
                break;

            case Key.Home:
                _cursorX = 0;
                break;

            case Key.End:
                _cursorX = _currentLine.Length;
                break;

            case Key.Tab:
                KeyPressed?.Invoke("Tab");
                break;

            case Key.F1: KeyPressed?.Invoke("F1"); break;
            case Key.F2: KeyPressed?.Invoke("F2"); break;
            case Key.F3: KeyPressed?.Invoke("F3"); break;
            case Key.F4: KeyPressed?.Invoke("F4"); break;
            case Key.F5: KeyPressed?.Invoke("F5"); break;
            case Key.F6: KeyPressed?.Invoke("F6"); break;
            case Key.F7: KeyPressed?.Invoke("F7"); break;
            case Key.F8: KeyPressed?.Invoke("F8"); break;
            case Key.F9: KeyPressed?.Invoke("F9"); break;
            case Key.F10: KeyPressed?.Invoke("F10"); break;
            case Key.F11: KeyPressed?.Invoke("F11"); break;
            case Key.F12: KeyPressed?.Invoke("F12"); break;

            case Key.C:
                if (Keyboard.Modifiers == ModifierKeys.Control)
                {
                    if (TerminalText.SelectionLength > 0)
                        Clipboard.SetText(TerminalText.SelectedText);
                    else
                        KeyPressed?.Invoke("Ctrl+C");
                }
                break;

            case Key.V:
                if (Keyboard.Modifiers == ModifierKeys.Control)
                {
                    if (Clipboard.ContainsText())
                    {
                        var text = Clipboard.GetText();
                        _currentLine.Insert(_cursorX, text);
                        _cursorX += text.Length;
                        CommandSent?.Invoke(text);
                    }
                }
                break;

            case Key.A:
                if (Keyboard.Modifiers == ModifierKeys.Control)
                {
                    TerminalText.SelectAll();
                }
                else
                {
                    goto default;
                }
                break;

            default:
                if (Keyboard.Modifiers == ModifierKeys.Control)
                {
                    var key = e.Key.ToString();
                    if (key.StartsWith("Key"))
                        key = key.Substring(3);
                    KeyPressed?.Invoke($"Ctrl+{key}");
                }
                break;
        }

        RenderTerminal();
    }

    private void Grid_PreviewTextInput(object sender, TextCompositionEventArgs e)
    {
        if (e.Text.Length > 0)
        {
            _currentLine.Insert(_cursorX, e.Text);
            _cursorX += e.Text.Length;
            RenderTerminal();
        }
        e.Handled = true;
    }

    private void ReplaceCurrentLine(string text)
    {
        _currentLine.Clear();
        _currentLine.Append(text);
        _cursorX = _currentLine.Length;
    }

    public void AppendOutput(string text)
    {
        var segments = text.Split('\n');
        foreach (var segment in segments)
        {
            if (string.IsNullOrEmpty(segment) && segments.Length > 1)
            {
                _lines.Add(new TerminalLine { Text = _currentLine.ToString(), Type = LineType.Output });
                _currentLine.Clear();
                continue;
            }
            _currentLine.Append(segment);
        }
        _cursorX = _currentLine.Length;
        RenderTerminal();
    }

    public void AppendLine(string text, LineType type = LineType.Output)
    {
        _lines.Add(new TerminalLine { Text = text, Type = type });
        RenderTerminal();
    }

    public void AppendOutputLine(string text)
    {
        _lines.Add(new TerminalLine { Text = text, Type = LineType.Output });
        RenderTerminal();
    }

    public void ClearTerminal()
    {
        _lines.Clear();
        _currentLine.Clear();
        _cursorX = 0;
        RenderTerminal();
    }

    public void SetPrompt(string prompt)
    {
        // Prompt is rendered as prefix to current line
    }

    private void RenderTerminal()
    {
        var sb = new StringBuilder();
        foreach (var line in _lines)
        {
            sb.AppendLine(AnsiToPlainText(line.Text));
        }
        sb.Append(_currentLine.ToString());

        TerminalText.Text = sb.ToString();
        TerminalScrollViewer.ScrollToEnd();
    }

    private static string AnsiToPlainText(string text)
    {
        return Regex.Replace(text, @"\x1b\[[0-9;]*[a-zA-Z]", "");
    }

    private void Copy_Click(object sender, RoutedEventArgs e)
    {
        if (TerminalText.SelectionLength > 0)
            Clipboard.SetText(TerminalText.SelectedText);
    }

    private void Paste_Click(object sender, RoutedEventArgs e)
    {
        if (Clipboard.ContainsText())
        {
            var text = Clipboard.GetText();
            _currentLine.Insert(_cursorX, text);
            _cursorX += text.Length;
            CommandSent?.Invoke(text);
            RenderTerminal();
        }
    }

    private void SelectAll_Click(object sender, RoutedEventArgs e)
    {
        TerminalText.SelectAll();
    }

    private void Clear_Click(object sender, RoutedEventArgs e)
    {
        ClearTerminal();
    }
}

public class TerminalLine
{
    public string Text { get; set; } = "";
    public LineType Type { get; set; }
}

public enum LineType
{
    Output,
    Command,
    Error,
    Info,
    System
}
