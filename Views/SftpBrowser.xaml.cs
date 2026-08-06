using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using Microsoft.Win32;
using SSHTerminal.Services;

namespace SSHTerminal.Views;

public partial class SftpBrowser : Window
{
    private readonly SshService _sshService;
    private string _currentPath = "/";

    public SftpBrowser(SshService sshService)
    {
        InitializeComponent();
        _sshService = sshService;
        LoadDirectory("/");
    }

    private void LoadDirectory(string path)
    {
        try
        {
            var entries = _sshService.ListDirectory(path);
            var items = new List<FileEntry>();

            if (path != "/")
            {
                items.Add(new FileEntry { Type = "..", Name = "..", Permissions = "" });
            }

            foreach (var entry in entries)
            {
                if (entry.StartsWith(".") && entry.Length > 1) continue;

                var parts = entry.Split(new[] { ' ' }, 5, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length < 4) continue;

                items.Add(new FileEntry
                {
                    Type = parts[0].StartsWith("d") ? "DIR" : "FILE",
                    Name = parts[^1],
                    Size = parts[0].StartsWith("d") ? "<DIR>" : parts[1],
                    Modified = parts[2] + " " + parts[3],
                    Permissions = parts[0]
                });
            }

            _currentPath = path;
            PathText.Text = _currentPath;
            FileGrid.ItemsSource = items;
            StatusText.Text = $"{items.Count} items";
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error: {ex.Message}", "SFTP Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void Up_Click(object sender, RoutedEventArgs e)
    {
        var parent = Path.GetDirectoryName(_currentPath.Replace("/", "\\"));
        if (parent != null)
        {
            LoadDirectory(parent.Replace("\\", "/"));
        }
    }

    private void Refresh_Click(object sender, RoutedEventArgs e)
    {
        LoadDirectory(_currentPath);
    }

    private void FileGrid_DoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (FileGrid.SelectedItem is FileEntry entry)
        {
            if (entry.Type == "..")
            {
                Up_Click(sender, e);
            }
            else if (entry.Type == "DIR")
            {
                var newPath = _currentPath.TrimEnd('/') + "/" + entry.Name;
                LoadDirectory(newPath);
            }
        }
    }

    private void Download_Click(object sender, RoutedEventArgs e)
    {
        if (FileGrid.SelectedItem is FileEntry entry && entry.Type != "DIR" && entry.Type != "..")
        {
            var dialog = new SaveFileDialog
            {
                FileName = entry.Name,
                Title = "Save file as..."
            };
            if (dialog.ShowDialog() == true)
            {
                try
                {
                    var remotePath = _currentPath.TrimEnd('/') + "/" + entry.Name;
                    var data = _sshService.DownloadFile(remotePath);
                    File.WriteAllBytes(dialog.FileName, data);
                    StatusText.Text = $"Downloaded: {entry.Name}";
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Download failed: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }
    }

    private void Upload_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Title = "Select file to upload" };
        if (dialog.ShowDialog() == true)
        {
            try
            {
                var data = File.ReadAllBytes(dialog.FileName);
                var remotePath = _currentPath.TrimEnd('/') + "/" + Path.GetFileName(dialog.FileName);
                _sshService.UploadFile(remotePath, data);
                LoadDirectory(_currentPath);
                StatusText.Text = $"Uploaded: {Path.GetFileName(dialog.FileName)}";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Upload failed: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}

public class FileEntry
{
    public string Type { get; set; } = "";
    public string Name { get; set; } = "";
    public string Size { get; set; } = "";
    public string Modified { get; set; } = "";
    public string Permissions { get; set; } = "";
}
