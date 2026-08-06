using System;
using System.IO;
using System.Windows;
using Microsoft.Win32;
using SSHTerminal.Models;

namespace SSHTerminal.Views;

public partial class ConnectionDialog : Window
{
    public SshConnectionProfile Profile { get; private set; } = new();
    public bool IsSaved { get; private set; }

    public ConnectionDialog(SshConnectionProfile? existing = null)
    {
        InitializeComponent();
        if (existing != null)
        {
            Profile = existing;
            Title = "Edit Connection";
            NameBox.Text = existing.Name;
            HostBox.Text = existing.Host;
            PortBox.Text = existing.Port.ToString();
            UsernameBox.Text = existing.Username;
            AuthMethodBox.SelectedIndex = (int)existing.AuthMethod;
            if (!string.IsNullOrEmpty(existing.Password))
                PasswordBox.Password = existing.Password;
            if (!string.IsNullOrEmpty(existing.PrivateKeyPath))
                KeyFileBox.Text = existing.PrivateKeyPath;
        }
        AuthMethodBox.SelectionChanged += AuthMethodChanged;
    }

    private void AuthMethodChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        var idx = AuthMethodBox.SelectedIndex;
        PasswordPanel.Visibility = idx == 1 ? Visibility.Collapsed : Visibility.Visible;
        KeyFilePanel.Visibility = idx == 0 ? Visibility.Collapsed : Visibility.Visible;
    }

    private void BrowseKeyFile_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Filter = "Private Key Files|*.pem;*.key;*.ppk;*.*|All Files|*.*",
            Title = "Select Private Key File"
        };
        if (dialog.ShowDialog() == true)
        {
            KeyFileBox.Text = dialog.FileName;
        }
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(HostBox.Text))
        {
            MessageBox.Show("Host is required", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        if (string.IsNullOrWhiteSpace(UsernameBox.Text))
        {
            MessageBox.Show("Username is required", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        Profile.Name = NameBox.Text;
        Profile.Host = HostBox.Text;
        Profile.Port = int.TryParse(PortBox.Text, out var p) ? p : 22;
        Profile.Username = UsernameBox.Text;
        Profile.AuthMethod = (AuthMethod)AuthMethodBox.SelectedIndex;
        Profile.Password = PasswordBox.Password;
        Profile.PrivateKeyPath = KeyFileBox.Text;

        IsSaved = true;
        DialogResult = true;
        Close();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
