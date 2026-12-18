using System.IO;
using System.Runtime.Versioning;
using FortniteAFKXPMonitor.Services;

namespace FortniteAFKXPMonitor.Platform.Windows;

/// <summary>
/// A Start menu shortcut, which is also what makes the app show up in Windows search.
/// Creating a .lnk needs COM; the Windows Script Host object does it without any extra package.
/// </summary>
[SupportedOSPlatform("windows")]
internal static class WindowsShortcut
{
    private const string ShortcutName = "Fortnite AFK XP Tool.lnk";

    /// <summary>Points an existing Start menu shortcut of ours at the newest cached icon (no-op if there isn't one).</summary>
    public static void RefreshIcon(string exePath, string? programsDir = null)
    {
        try
        {
            string? ico = RemoteIcon.CachedIcoPathOrNull;
            string lnk = Path.Combine(programsDir ?? Environment.GetFolderPath(Environment.SpecialFolder.Programs), ShortcutName);
            if (ico is null || !File.Exists(lnk) || Type.GetTypeFromProgID("WScript.Shell") is not { } shellType)
                return;

            dynamic shell = Activator.CreateInstance(shellType)!;
            dynamic link = shell.CreateShortcut(lnk);
            if (!string.Equals(Path.GetFullPath((string)link.TargetPath), Path.GetFullPath(exePath), StringComparison.OrdinalIgnoreCase))
                return;   // points at another copy; leave it alone
            link.IconLocation = ico + ",0";
            link.Save();
        }
        catch
        {
            // purely cosmetic
        }
    }

    /// <param name="programsDir">The Start menu "Programs" folder (overridable so it can be tested without touching the real one).</param>
    public static ShortcutResult Install(string exePath, string? programsDir = null)
    {
        programsDir ??= Environment.GetFolderPath(Environment.SpecialFolder.Programs);
        Directory.CreateDirectory(programsDir);

        Type? shellType = Type.GetTypeFromProgID("WScript.Shell");
        if (shellType is null)
            return new ShortcutResult(false, "Windows Script Host isn't available here, so the shortcut can't be created.");

        dynamic shell = Activator.CreateInstance(shellType)!;
        string ours = Path.Combine(programsDir, ShortcutName);
        string exeName = Path.GetFileName(exePath);
        string? movedFrom = null;   // where an existing shortcut used to point, if it pointed somewhere else
        bool existed = false;

        // Older versions and other copies: any shortcut in the folder that launches an exe with our name.
        foreach (string lnk in Directory.EnumerateFiles(programsDir, "*.lnk", SearchOption.TopDirectoryOnly))
        {
            string target;
            try { target = shell.CreateShortcut(lnk).TargetPath; }
            catch { continue; }

            if (!string.Equals(Path.GetFileName(target), exeName, StringComparison.OrdinalIgnoreCase))
                continue;

            existed = true;
            if (!string.Equals(target, exePath, StringComparison.OrdinalIgnoreCase))
                movedFrom ??= target;
            if (!string.Equals(lnk, ours, StringComparison.OrdinalIgnoreCase))
                File.Delete(lnk);   // an older shortcut under another name: replaced by ours
        }

        dynamic link = shell.CreateShortcut(ours);
        link.TargetPath = exePath;
        link.WorkingDirectory = Path.GetDirectoryName(exePath) ?? "";
        link.Description = "Fortnite AFK XP Tool";
        link.IconLocation = RemoteIcon.CachedIcoPathOrNull is { } ico ? ico + ",0" : exePath + ",0";
        link.Save();

        string message = movedFrom is not null
            ? $"Replaced the old Start menu shortcut (it pointed at {movedFrom}). Search for \"Fortnite AFK XP Tool\"."
            : existed
                ? "The Start menu shortcut was already there; it's refreshed."
                : "Added to the Start menu. Search for \"Fortnite AFK XP Tool\" to launch it.";
        return new ShortcutResult(true, message);
    }
}
