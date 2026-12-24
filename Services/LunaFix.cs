using System.IO;
using System.Reflection;

namespace FortniteAFKXPMonitor.Services;

/// <summary>
/// The "Luna browser fix" extension (LunaFix/), carried inside the app so that updates ship it too.
/// Browsers don't let a program install an extension, so this writes it to a folder the user loads once.
/// </summary>
internal static class LunaFix
{
    private static readonly string[] Files = { "manifest.json", "content.js" };

    /// <summary>In Documents: extension pickers hide dot folders such as ~/.config.</summary>
    public static string Folder
    {
        get
        {
            string documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            if (documents.Length == 0)
                documents = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            return Path.Combine(documents, "luna-keyboard-fix");
        }
    }

    /// <summary>Writes the extension and returns its folder.</summary>
    public static string Write()
    {
        Directory.CreateDirectory(Folder);
        Assembly assembly = Assembly.GetExecutingAssembly();
        foreach (string name in Files)
        {
            using Stream source = assembly.GetManifestResourceStream("LunaFix." + name)
                ?? throw new InvalidOperationException($"{name} is missing from the app.");
            using var buffer = new MemoryStream();
            source.CopyTo(buffer);
            File.WriteAllBytes(Path.Combine(Folder, name), buffer.ToArray());
        }
        return Folder;
    }

    /// <summary>Startup: bring a copy the user already set up in line with this version (never creates one).</summary>
    public static void RefreshIfPresent()
    {
        try
        {
            if (File.Exists(Path.Combine(Folder, "manifest.json")))
                Write();
        }
        catch
        {
            // the old copy keeps working
        }
    }
}
