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
    private string _prompt = "";

    public event Action<string>? CommandSent;
    public event Action<string>? KeyPressed;

    public TerminalControl()
    {
        InitializeComponent();

        _renderTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(530)
        };
        _renderTimer.Tick += (s, e) =>
        {
            _cursorVisible = !_cursorVisible;
            UpdateDisplay();
        };
        _renderTimer.Start();

        Loaded += (s, e) =>
        {
            Focus();
            UpdateDisplay();
        };
    }

    public void SetFont(string fontFamily, int fontSize)
    {
        TerminalText.FontFamily = new FontFamily(fontFamily);
        TerminalText.FontSize = fontSize;
    }

    public void SetPrompt(string prompt)
    {
        _prompt = prompt;
    }

    private void FocusTerminal()
    {
        InputGrid.Focus();
        Keyboard.Focus(InputGrid);
    }

    private void InputGrid_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        FocusTerminal();
    }

    private void InputGrid_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        e.Handled = true;
        bool changed = false;

        switch (e.Key)
        {
            case Key.Enter:
                var cmd = _currentLine.ToString();
                _commandHistory.Add(cmd);
                _historyIndex = _commandHistory.Count;
                _lines.Add(new TerminalLine { Text = _prompt + cmd, Type = LineType.Command });
                _currentLine.Clear();
                _cursorX = 0;
                CommandSent?.Invoke(cmd);
                changed = true;
                break;

            case Key.Back:
                if (_currentLine.Length > 0 && _cursorX > 0)
                {
                    _currentLine.Remove(_cursorX - 1, 1);
                    _cursorX--;
                    changed = true;
                }
                break;

            case Key.Delete:
                if (_cursorX < _currentLine.Length)
                {
                    _currentLine.Remove(_cursorX, 1);
                    changed = true;
                }
                break;

            case Key.Up:
                if (_historyIndex > 0)
                {
                    _historyIndex--;
                    SetCurrentLine(_commandHistory[_historyIndex]);
                    changed = true;
                }
                break;

            case Key.Down:
                if (_historyIndex < _commandHistory.Count - 1)
                {
                    _historyIndex++;
                    SetCurrentLine(_commandHistory[_historyIndex]);
                    changed = true;
                }
                else
                {
                    _historyIndex = _commandHistory.Count;
                    SetCurrentLine("");
                    changed = true;
                }
                break;

            case Key.Left:
                if (_cursorX > 0) { _cursorX--; changed = true; }
                break;

            case Key.Right:
                if (_cursorX < _currentLine.Length) { _cursorX++; changed = true; }
                break;

            case Key.Home:
                _cursorX = 0;
                changed = true;
                break;

            case Key.End:
                _cursorX = _currentLine.Length;
                changed = true;
                break;

            case Key.Tab:
                KeyPressed?.Invoke("Tab");
                break;

            case Key.C:
                if (Keyboard.Modifiers == ModifierKeys.Control)
                {
                    // Copy selected text or send Ctrl+C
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
                        changed = true;
                    }
                }
                break;

            case Key.A:
                if (Keyboard.Modifiers == ModifierKeys.Control)
                {
                    _cursorX = 0;
                    changed = true;
                }
                break;

            case Key.E:
                if (Keyboard.Modifiers == ModifierKeys.Control)
                {
                    _cursorX = _currentLine.Length;
                    changed = true;
                }
                break;

            case Key.K:
                if (Keyboard.Modifiers == ModifierKeys.Control)
                {
                    if (_cursorX < _currentLine.Length)
                    {
                        _currentLine.Remove(_cursorX, _currentLine.Length - _cursorX);
                        changed = true;
                    }
                }
                break;

            case Key.U:
                if (Keyboard.Modifiers == ModifierKeys.Control)
                {
                    if (_cursorX > 0)
                    {
                        _currentLine.Remove(0, _cursorX);
                        _cursorX = 0;
                        changed = true;
                    }
                }
                break;

            case Key.L:
                if (Keyboard.Modifiers == ModifierKeys.Control)
                {
                    ClearTerminal();
                    changed = true;
                }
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

            default:
                // Handle Ctrl+key combos
                if (Keyboard.Modifiers == ModifierKeys.Control && e.Key != Key.None)
                {
                    var key = e.Key.ToString();
                    if (key.StartsWith("Key")) key = key.Substring(3);
                    KeyPressed?.Invoke($"Ctrl+{key}");
                }
                break;
        }

        if (changed)
            UpdateDisplay();
    }

    private void InputGrid_PreviewTextInput(object sender, TextCompositionEventArgs e)
    {
        if (e.Text.Length > 0)
        {
            _currentLine.Insert(_cursorX, e.Text);
            _cursorX += e.Text.Length;
            UpdateDisplay();
        }
        e.Handled = true;
    }

    private void SetCurrentLine(string text)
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
        UpdateDisplay();
    }

    public void AppendLine(string text, LineType type = LineType.Output)
    {
        _lines.Add(new TerminalLine { Text = text, Type = type });
        UpdateDisplay();
    }

    public void AppendOutputLine(string text)
    {
        _lines.Add(new TerminalLine { Text = text, Type = LineType.Output });
        UpdateDisplay();
    }

    public void ClearTerminal()
    {
        _lines.Clear();
        _currentLine.Clear();
        _cursorX = 0;
        UpdateDisplay();
    }

    private void UpdateDisplay()
    {
        var sb = new StringBuilder();

        foreach (var line in _lines)
        {
            sb.AppendLine(CleanAnsi(line.Text));
        }

        // Current input line with cursor
        var inputLine = _prompt + _currentLine.ToString();
        if (_cursorVisible)
        {
            if (_cursorX < inputLine.Length)
            {
                sb.Append(inputLine.AsSpan(0, _cursorX));
                sb.Append('\u2588'); // Block cursor
                sb.Append(inputLine.AsSpan(_cursorX + 1));
            }
            else
            {
                sb.Append(inputLine);
                sb.Append('\u2588');
            }
        }
        else
        {
            sb.Append(inputLine);
        }

        TerminalText.Text = sb.ToString();
        TerminalScrollViewer.ScrollToEnd();
    }

    private static string CleanAnsi(string text)
    {
        return Regex.Replace(text, @"\x1b\[[0-9;]*[a-zA-Z]", "");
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
