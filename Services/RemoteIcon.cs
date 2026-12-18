using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using Avalonia.Media.Imaging;

namespace FortniteAFKXPMonitor.Services;

/// <summary>
/// Keeps the app icon current without an app update: the repo's Assets/Icon.png and icon.ico (which the
/// update-icon workflow keeps in step with the Fortnite listing on Google Play) are fetched, checked and
/// cached. The window/taskbar icon, the Start menu shortcut and the Linux launcher entry use the cached copy.
/// The icon baked into the exe itself (what Explorer shows for the file) can only change with a release.
/// </summary>
internal static class RemoteIcon
{
    private const string BaseUrl = "https://raw.githubusercontent.com/Glitxhhh/FortniteAFKXPMonitor/main/Assets/";
    private const int MaxPngBytes = 4 * 1024 * 1024;
    private const int MaxIcoBytes = 2 * 1024 * 1024;

    private static readonly HttpClient Http = CreateClient();

    private static HttpClient CreateClient()
    {
        // No redirects: raw.githubusercontent.com answers directly, so anything else is not what we expect.
        var client = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false }) { Timeout = TimeSpan.FromSeconds(30) };
        client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("FortniteAFKXPMonitor", UpdateService.CurrentVersion.ToString()));
        return client;
    }

    public static string Folder => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "FortniteAFKXPMonitor", "icons");

    public static string PngPath => Path.Combine(Folder, "Icon.png");
    public static string IcoPath => Path.Combine(Folder, "icon.ico");

    /// <summary>The cached picture, or null when there isn't a usable one yet.</summary>
    public static byte[]? ReadCachedPng()
    {
        try { return File.Exists(PngPath) ? File.ReadAllBytes(PngPath) : null; }
        catch { return null; }
    }

    public static string? CachedIcoPathOrNull => File.Exists(IcoPath) ? IcoPath : null;

    /// <summary>
    /// Looks for a newer icon. Returns true when the cached icon changed (so the caller should re-apply it).
    /// Never throws: the icon is cosmetic, and a failed check just keeps what's there.
    /// </summary>
    public static async Task<bool> RefreshAsync(AppSettings settings, CancellationToken ct = default)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, BaseUrl + "Icon.png");
            if (settings.IconEtag.Length > 0 && File.Exists(PngPath))
                request.Headers.TryAddWithoutValidation("If-None-Match", settings.IconEtag);

            using HttpResponseMessage response = await Http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
            if (response.StatusCode == HttpStatusCode.NotModified)
                return false;
            if (response.StatusCode != HttpStatusCode.OK)
                return false;
            if (response.Content.Headers.ContentLength is > MaxPngBytes)
                return false;

            byte[] png = await ReadLimitedAsync(response, MaxPngBytes, ct);
            if (!LooksLikeIcon(png))
                return false;

            string etag = response.Headers.ETag?.ToString() ?? "";
            byte[]? current = ReadCachedPng();
            if (current is not null && current.AsSpan().SequenceEqual(png))
            {
                settings.IconEtag = etag;   // same picture, just remember the tag
                return false;
            }

            // The .ico is optional (only the Windows Start menu shortcut uses it); take it when it's sane.
            byte[]? ico = await TryFetchIcoAsync(ct);

            Directory.CreateDirectory(Folder);
            WriteAtomic(PngPath, png);
            if (ico is not null)
                WriteAtomic(IcoPath, ico);
            settings.IconEtag = etag;
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static async Task<byte[]?> TryFetchIcoAsync(CancellationToken ct)
    {
        try
        {
            using HttpResponseMessage response = await Http.GetAsync(BaseUrl + "icon.ico", HttpCompletionOption.ResponseHeadersRead, ct);
            if (response.StatusCode != HttpStatusCode.OK || response.Content.Headers.ContentLength is > MaxIcoBytes)
                return null;
            byte[] ico = await ReadLimitedAsync(response, MaxIcoBytes, ct);
            // ICO header: reserved 0, type 1, then a non-zero image count.
            return ico.Length > 22 && ico[0] == 0 && ico[1] == 0 && ico[2] == 1 && ico[3] == 0 && ico[4] > 0 ? ico : null;
        }
        catch
        {
            return null;
        }
    }

    private static async Task<byte[]> ReadLimitedAsync(HttpResponseMessage response, int limit, CancellationToken ct)
    {
        await using Stream body = await response.Content.ReadAsStreamAsync(ct);
        using var buffer = new MemoryStream();
        var chunk = new byte[81920];
        int read;
        while ((read = await body.ReadAsync(chunk, ct)) > 0)
        {
            if (buffer.Length + read > limit)
                throw new InvalidDataException("Icon download is larger than expected.");
            buffer.Write(chunk, 0, read);
        }
        return buffer.ToArray();
    }

    /// <summary>A real, square, reasonably large PNG - not an error page or a broken file.</summary>
    private static bool LooksLikeIcon(byte[] data)
    {
        byte[] magic = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
        if (data.Length < 1024 || !data.AsSpan(0, 8).SequenceEqual(magic))
            return false;
        try
        {
            using var bitmap = new Bitmap(new MemoryStream(data));
            return bitmap.PixelSize.Width == bitmap.PixelSize.Height && bitmap.PixelSize.Width >= 128;
        }
        catch
        {
            return false;
        }
    }

    private static void WriteAtomic(string path, byte[] data)
    {
        string temp = path + ".tmp";
        File.WriteAllBytes(temp, data);
        File.Move(temp, path, overwrite: true);
    }
}
