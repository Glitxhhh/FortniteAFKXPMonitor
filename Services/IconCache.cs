using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using FortniteAFKXPMonitor.Platform.Linux;

namespace FortniteAFKXPMonitor.Services;

/// <summary>
/// Desktops cache app icons by path, so a new icon (or a replaced exe) can keep showing the old picture.
/// This nudges the shell to forget: once per exe/version change, at startup.
/// </summary>
internal static class IconCache
{
    [DllImport("shell32.dll")]
    private static extern void SHChangeNotify(int eventId, uint flags, IntPtr item1, IntPtr item2);

    [DllImport("shell32.dll", EntryPoint = "SHChangeNotify", CharSet = CharSet.Unicode)]
    private static extern void SHChangeNotifyPath(int eventId, uint flags, string item1, IntPtr item2);

    private const int AssocChanged = 0x08000000, UpdateItem = 0x00002000;
    private const uint IdList = 0x0000, PathW = 0x0005, Flush = 0x1000;

    /// <summary>Call early at startup. Does nothing unless this exe is new or changed since the last run.</summary>
    public static void RefreshIfAppChanged()
    {
        try
        {
            string? exe = Environment.ProcessPath;
            if (string.IsNullOrEmpty(exe))
                return;

            string stamp = $"{UpdateService.CurrentVersion}|{File.GetLastWriteTimeUtc(exe).Ticks}";
            AppSettings settings = AppSettings.Load();
            if (settings.LastIconRefresh == stamp)
                return;

            if (OperatingSystem.IsWindows())
                NotifyWindows(exe);
            else if (OperatingSystem.IsLinux())
                DesktopEntry.RefreshIfPresent();

            settings.LastIconRefresh = stamp;
            settings.Save();
        }
        catch
        {
            // purely cosmetic
        }
    }

    /// <summary>Tells Explorer the exe's icon (and every icon derived from it) changed, so it re-reads instead of using its cache.</summary>
    public static void NotifyWindows(string exePath)
    {
        try
        {
            SHChangeNotifyPath(UpdateItem, PathW | Flush, exePath, IntPtr.Zero);
            SHChangeNotify(AssocChanged, IdList | Flush, IntPtr.Zero, IntPtr.Zero);
        }
        catch
        {
            // purely cosmetic
        }
    }

    /// <summary>KDE keeps its own application cache; rebuilding it makes a new Icon= path show up straight away.</summary>
    public static void RebuildKdeCache()
    {
        foreach (string tool in new[] { "kbuildsycoca6", "kbuildsycoca5" })
        {
            try
            {
                Process.Start(new ProcessStartInfo(tool, "--noincremental")
                {
                    UseShellExecute = false,
                    RedirectStandardError = true,
                    RedirectStandardOutput = true,
                })?.Dispose();   // fire and forget
                return;
            }
            catch
            {
                // not installed, try the next one
            }
        }
    }
}
