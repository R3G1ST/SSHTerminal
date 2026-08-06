using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using SSHTerminal.Controls;
using SSHTerminal.Models;
using SSHTerminal.Services;
using SSHTerminal.Views;

namespace SSHTerminal;

public partial class MainWindow : Window
{
    private readonly SettingsService _settings = new();
    private readonly List<TabState> _tabs = new();
    private int _activeTabIndex = -1;
    private bool _isDragging;

    public MainWindow()
    {
        InitializeComponent();
        _settings.Load();
        RefreshConnectionsList();
    }

    #region Title Bar
    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2)
        {
            MaximizeBtn_Click(sender, e);
            return;
        }
        _isDragging = true;
        DragMove();
    }

    private void TitleBar_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        _isDragging = false;
    }

    private void TitleBar_MouseMove(object sender, MouseEventArgs e)
    {
        _isDragging = false;
    }

    private void MinimizeBtn_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    private void MaximizeBtn_Click(object sender, RoutedEventArgs e)
    {
        WindowState = WindowState == WindowState.Maximized
            ? WindowState.Normal : WindowState.Maximized;
    }
    private void CloseBtn_Click(object sender, RoutedEventArgs e)
    {
        foreach (var tab in _tabs)
            tab.SshService?.Disconnect();
        Close();
    }
    #endregion

    #region Connections
    private void RefreshConnectionsList()
    {
        ConnectionsPanel.Children.Clear();
        foreach (var profile in _settings.Profiles)
        {
            var btn = new Button
            {
                Content = profile.Name,
                Style = (Style)FindResource("SidebarButton"),
                Tag = profile
            };
            btn.Click += ConnectProfile_Click;

            var wrapper = new StackPanel { Margin = new Thickness(0, 0, 0, 2) };
            wrapper.Children.Add(new TextBlock
            {
                Text = profile.Name,
                FontSize = 12,
                Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E0E0E0")),
                FontFamily = new FontFamily("Cascadia Code, Consolas"),
                Margin = new Thickness(20, 4, 0, 0)
            });
            wrapper.Children.Add(new TextBlock
            {
                Text = $"{profile.Username}@{profile.Host}",
                FontSize = 10,
                Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#555")),
                FontFamily = new FontFamily("Cascadia Code, Consolas"),
                Margin = new Thickness(20, 0, 0, 2)
            });
            wrapper.Children.Add(btn);

            var deleteBtn = new Button
            {
                Content = "x",
                FontSize = 10,
                Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF4444")),
                Background = Brushes.Transparent,
                BorderBrush = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Cursor = Cursors.Hand,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, -22, 16, 0),
                Tag = profile
            };
            deleteBtn.Click += DeleteConnection_Click;
            wrapper.Children.Add(deleteBtn);

            ConnectionsPanel.Children.Add(wrapper);
        }
    }

    private async void ConnectProfile_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is SshConnectionProfile profile)
        {
            await ConnectToServer(profile);
        }
    }

    private void DeleteConnection_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is SshConnectionProfile profile)
        {
            if (MessageBox.Show($"Delete '{profile.Name}'?", "Confirm",
                MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                _settings.RemoveProfile(profile.Id);
                RefreshConnectionsList();
            }
        }
    }

    private void NewConnection_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new ConnectionDialog();
        if (dialog.ShowDialog() == true && dialog.IsSaved)
        {
            _settings.AddProfile(dialog.Profile);
            RefreshConnectionsList();
            ConnectToServer(dialog.Profile);
        }
    }
    #endregion

    #region Quick Connect
    private void QuickConnect_Click(object sender, RoutedEventArgs e)
    {
        var host = QuickHostBox.Text;
        var user = QuickUserBox.Text;
        var pass = QuickPassBox.Password;

        if (string.IsNullOrWhiteSpace(host))
        {
            MessageBox.Show("Enter host", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var parts = host.Split(':');
        var profile = new SshConnectionProfile
        {
            Name = $"Quick: {host}",
            Host = parts[0],
            Port = parts.Length > 1 && int.TryParse(parts[1], out var p) ? p : 22,
            Username = string.IsNullOrWhiteSpace(user) ? "root" : user,
            Password = pass,
            AuthMethod = AuthMethod.Password
        };

        ConnectToServer(profile);
    }

    private void QuickConnectFocus_Click(object sender, RoutedEventArgs e)
    {
        QuickHostBox.Focus();
    }
    #endregion

    #region Tabs
    private async Task ConnectToServer(SshConnectionProfile profile)
    {
        var tab = CreateTab(profile);
        SwitchToTab(tab.Index);

        var terminal = tab.TerminalControl;
        terminal.SetPrompt($"{profile.Username}@{profile.Host}:~$ ");
        terminal.AppendLine($"Connecting to {profile.Username}@{profile.Host}:{profile.Port}...", LineType.Info);

        try
        {
            tab.SshService = new SshService();
            tab.SshService.OutputReceived += text =>
            {
                Dispatcher.Invoke(() => terminal.AppendOutput(text));
            };
            tab.SshService.Disconnected += () =>
            {
                Dispatcher.Invoke(() =>
                {
                    terminal.AppendLine("\n[Connection closed]", LineType.System);
                    UpdateStatus(false, profile);
                });
            };
            tab.SshService.ErrorOccurred += err =>
            {
                Dispatcher.Invoke(() => terminal.AppendLine($"\n[Error: {err}]", LineType.Error));
            };

            await tab.SshService.ConnectAsync(profile);

            terminal.AppendLine($"Connected to {profile.Host}", LineType.System);
            terminal.ClearTerminal();
            terminal.SetPrompt($"{profile.Username}@{profile.Host}:~$ ");

            UpdateStatus(true, profile);
            UpdateConnectionInfo(profile);
            _settings.UpdateProfile(profile);
            RefreshConnectionsList();
        }
        catch (Exception ex)
        {
            terminal.AppendLine($"Failed: {ex.Message}", LineType.Error);
            UpdateStatus(false, profile);
        }
    }

    private TabState CreateTab(SshConnectionProfile profile)
    {
        var terminal = new TerminalControl();
        terminal.CommandSent += cmd =>
        {
            if (_activeTabIndex >= 0 && _activeTabIndex < _tabs.Count)
            {
                var tab = _tabs[_activeTabIndex];
                tab.SshService?.SendCommand(cmd);
            }
        };

        var tabState = new TabState
        {
            Profile = profile,
            TerminalControl = terminal,
            Index = _tabs.Count
        };

        _tabs.Add(tabState);
        RefreshTabButtons();
        return tabState;
    }

    private void SwitchToTab(int index)
    {
        if (index < 0 || index >= _tabs.Count) return;
        _activeTabIndex = index;

        TerminalContainer.Children.Clear();
        WelcomePanel.Visibility = Visibility.Collapsed;

        var tab = _tabs[index];
        TerminalContainer.Children.Add(tab.TerminalControl);
        tab.TerminalControl.Focus();

        RefreshTabButtons();
    }

    private void RefreshTabButtons()
    {
        TabPanel.Children.Clear();
        for (int i = 0; i < _tabs.Count; i++)
        {
            var tab = _tabs[i];
            var idx = i;

            var tabBtn = new Button
            {
                Content = tab.Profile?.Name ?? $"Tab {i + 1}",
                Style = (Style)FindResource("TabButton"),
                Tag = i,
                Padding = new Thickness(16, 8, 8, 8)
            };
            tabBtn.Click += (s, e) => SwitchToTab(idx);

            var closeBtn = new Button
            {
                Content = "x",
                FontSize = 10,
                Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#888")),
                Background = Brushes.Transparent,
                BorderBrush = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Cursor = Cursors.Hand,
                Margin = new Thickness(6, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Tag = i
            };
            closeBtn.Click += CloseTab_Click;

            var stack = new StackPanel { Orientation = Orientation.Horizontal };
            stack.Children.Add(tabBtn);
            stack.Children.Add(closeBtn);

            if (i == _activeTabIndex)
            {
                tabBtn.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#00FF88"));
            }

            TabPanel.Children.Add(stack);
        }
    }

    private void CloseTab_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is int idx && idx < _tabs.Count)
        {
            _tabs[idx].SshService?.Disconnect();
            _tabs.RemoveAt(idx);

            if (_tabs.Count == 0)
            {
                _activeTabIndex = -1;
                TerminalContainer.Children.Clear();
                WelcomePanel.Visibility = Visibility.Visible;
            }
            else
            {
                _activeTabIndex = Math.Min(idx, _tabs.Count - 1);
                SwitchToTab(_activeTabIndex);
            }

            RefreshTabButtons();
        }
    }

    private void NewTab_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new ConnectionDialog();
        if (dialog.ShowDialog() == true)
        {
            _settings.AddProfile(dialog.Profile);
            RefreshConnectionsList();
            ConnectToServer(dialog.Profile);
        }
    }
    #endregion

    #region SFTP
    private void OpenSftp_Click(object sender, RoutedEventArgs e)
    {
        if (_activeTabIndex >= 0 && _activeTabIndex < _tabs.Count)
        {
            var tab = _tabs[_activeTabIndex];
            if (tab.SshService?.IsConnected == true)
            {
                var sftp = new SftpBrowser(tab.SshService);
                sftp.Show();
            }
            else
            {
                MessageBox.Show("Connect to a server first", "SFTP",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
        else
        {
            MessageBox.Show("Connect to a server first", "SFTP",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
    #endregion

    #region Settings
    private void OpenSettings_Click(object sender, RoutedEventArgs e)
    {
        var window = new SettingsWindow(_settings);
        if (window.ShowDialog() == true)
        {
            _settings.Load();
            foreach (var tab in _tabs)
            {
                tab.TerminalControl?.SetFont(_settings.Settings.FontFamily, _settings.Settings.FontSize);
            }
        }
    }
    #endregion

    #region Status
    private void UpdateStatus(bool connected, SshConnectionProfile profile)
    {
        StatusDot.Background = new SolidColorBrush(
            (Color)ColorConverter.ConvertFromString(connected ? "#00FF88" : "#FF4444"));
        StatusText.Text = connected ? $"Connected: {profile.Host}" : "Disconnected";
    }

    private void UpdateConnectionInfo(SshConnectionProfile profile)
    {
        ConnectionInfo.Text = $"{profile.Username}@{profile.Host}:{profile.Port}";
    }
    #endregion
}

public class TabState
{
    public int Index { get; set; }
    public SshConnectionProfile? Profile { get; set; }
    public SshService? SshService { get; set; }
    public TerminalControl? TerminalControl { get; set; }
}
