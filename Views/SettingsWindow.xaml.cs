using System.Windows;
using SSHTerminal.Services;

namespace SSHTerminal.Views;

public partial class SettingsWindow : Window
{
    private readonly SettingsService _settings;

    public SettingsWindow(SettingsService settings)
    {
        InitializeComponent();
        _settings = settings;

        FontCombo.Text = settings.Settings.FontFamily;
        FontSizeBox.Text = settings.Settings.FontSize.ToString();
        ShellCombo.Text = settings.Settings.DefaultShell;
        WidthBox.Text = settings.Settings.TabWidth.ToString();
        HeightBox.Text = settings.Settings.ScrollBackLines.ToString();
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        _settings.Settings.FontFamily = FontCombo.Text;
        _settings.Settings.FontSize = int.TryParse(FontSizeBox.Text, out var fs) ? fs : 14;
        _settings.Settings.DefaultShell = ShellCombo.Text;
        _settings.Settings.TabWidth = int.TryParse(WidthBox.Text, out var tw) ? tw : 4;
        _settings.Settings.ScrollBackLines = int.TryParse(HeightBox.Text, out var sb) ? sb : 10000;

        _settings.SaveSettings();
        DialogResult = true;
        Close();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
