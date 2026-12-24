using Avalonia.Controls;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;

namespace FortniteAFKXPMonitor;

/// <summary>Shows how to load the extension that was just written to disk.</summary>
public partial class LunaFixWindow : Window
{
    public LunaFixWindow(string folder)
    {
        InitializeComponent();
        FolderBox.Text = folder;
    }

    private async void Copy_Click(object? sender, RoutedEventArgs e)
    {
        if (Clipboard is null) return;
        await Clipboard.SetTextAsync(FolderBox.Text ?? "");
        CopyButton.Content = "Copied";
    }

    private void Close_Click(object? sender, RoutedEventArgs e) => Close();
}
