using Avalonia.Controls;
using Avalonia.Interactivity;
using FortniteAFKXPMonitor.Services;

namespace FortniteAFKXPMonitor;

/// <summary>The "a newer release is out" prompt: a small window of its own so it never changes the main window's size.</summary>
public partial class UpdateWindow : Window
{
    private readonly UpdateInfo _info;
    private readonly Func<UpdateInfo, IProgress<double>, Task> _install;
    private bool _busy;

    /// <param name="install">Does the whole update (stop the engine, download, swap, restart); throws if it fails.</param>
    public UpdateWindow(UpdateInfo info, Func<UpdateInfo, IProgress<double>, Task> install)
    {
        InitializeComponent();
        _info = info;
        _install = install;
        MessageText.Text = $"{info.Tag} is out";
        DetailText.Text = $"You have v{UpdateService.CurrentVersion}. Updating replaces the app and restarts it.";
    }

    private async void UpdateNow_Click(object? sender, RoutedEventArgs e)
    {
        if (_busy) return;
        _busy = true;
        UpdateNowButton.IsEnabled = false;
        LaterButton.IsEnabled = false;
        Progress.Value = 0;
        Progress.IsVisible = true;
        var progress = new Progress<double>(p =>
        {
            Progress.Value = p * 100;
            DetailText.Text = $"Downloading {_info.Tag}... {p:P0}";
        });

        try
        {
            await _install(_info, progress);
            DetailText.Text = "Updated. Restarting...";   // the main window closes itself and the new copy starts
        }
        catch (Exception ex)
        {
            DetailText.Text = $"Couldn't update: {ex.Message}";
            Progress.IsVisible = false;
            UpdateNowButton.IsEnabled = true;
            LaterButton.IsEnabled = true;
            _busy = false;
        }
    }

    private void ReleaseNotes_Click(object? sender, RoutedEventArgs e) =>
        UpdateService.OpenInBrowser(_info.ReleaseUrl ?? UpdateService.ReleasesPage);

    private void Later_Click(object? sender, RoutedEventArgs e) => Close();

    protected override void OnClosing(WindowClosingEventArgs e)
    {
        e.Cancel = _busy;   // not while the download is running
        base.OnClosing(e);
    }
}
