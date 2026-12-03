using System;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

static class Updater
{
    const string Repo = "XxReSlayerxX/ClearSys_widget";
    const string InstallerName = "ClearSys_widget_install.exe";

    static readonly HttpClient Http = CreateClient();

    static HttpClient CreateClient()
    {
        var c = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
        c.DefaultRequestHeaders.UserAgent.ParseAdd("ClearSys_widget-updater");
        return c;
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern int MessageBoxW(IntPtr hWnd, string text, string caption, uint type);

    record UpdateInfo(string Tag, string DownloadUrl, string PageUrl);

    // ---------- Versiones ----------

    static Version Normalize(Version v) =>
        new Version(v.Major, Math.Max(v.Minor, 0), Math.Max(v.Build, 0));

    // ---------- Versión omitida ----------

    static string SkipFile
    {
        get
        {
            var dir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "ClearSys_widget");
            Directory.CreateDirectory(dir);
            return Path.Combine(dir, "skipped_version.txt");
        }
    }

    static string? GetSkippedVersion()
    {
        try { return File.Exists(SkipFile) ? File.ReadAllText(SkipFile).Trim() : null; }
        catch { return null; }
    }

    static void SetSkippedVersion(string tag)
    {
        try { File.WriteAllText(SkipFile, tag); }
        catch { }
    }

    // ---------- Consulta a GitHub ----------

    static async Task<UpdateInfo?> CheckAsync()
    {
        try
        {
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(15));
            var json = await Http.GetStringAsync(
                $"https://api.github.com/repos/{Repo}/releases/latest", cts.Token);

            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            var tag = root.GetProperty("tag_name").GetString()!;

            if (!Version.TryParse(tag.TrimStart('v', 'V'), out var latest)) return null;

            var current = Assembly.GetExecutingAssembly().GetName().Version!;
            if (Normalize(latest) <= Normalize(current)) return null;

            string? url = null;
            foreach (var a in root.GetProperty("assets").EnumerateArray())
            {
                if (a.GetProperty("name").GetString() == InstallerName)
                    url = a.GetProperty("browser_download_url").GetString();
            }

            return url == null
                ? null
                : new UpdateInfo(tag, url, root.GetProperty("html_url").GetString()!);
        }
        catch
        {
            return null;   // sin internet o error: no molestar al usuario
        }
    }

    // ---------- Instalación ----------

    // Si existe unins000.exe junto al programa, es la versión instalada.
    static bool IsInstalled() =>
        File.Exists(Path.Combine(AppContext.BaseDirectory, "unins000.exe"));

    static async Task InstallAsync(UpdateInfo u)
    {
        var path = Path.Combine(Path.GetTempPath(), InstallerName);

        using (var s = await Http.GetStreamAsync(u.DownloadUrl))
        using (var f = File.Create(path))
        {
            await s.CopyToAsync(f);
        }

        Process.Start(new ProcessStartInfo(path, "/SILENT /SUPPRESSMSGBOXES /CLOSEAPPLICATIONS")
        {
            UseShellExecute = true
        });

        Environment.Exit(0);
    }

    // ---------- Punto de entrada ----------

    // manual = true cuando el usuario pulsa "Buscar actualizaciones" en Ajustes
    public static async Task RunAsync(bool manual = false)
    {
        var u = await CheckAsync();

        if (u == null)
        {
            if (manual)
                MessageBoxW(IntPtr.Zero, "Ya tienes la última versión.",
                    "ClearSys_widget", 0x40);
            return;
        }

        if (!manual && GetSkippedVersion() == u.Tag) return;

        int r = MessageBoxW(IntPtr.Zero,
            $"Hay una nueva versión disponible: {u.Tag}\n\n" +
            "Sí = Actualizar ahora\n" +
            "No = Recordármelo más tarde\n" +
            "Cancelar = Omitir esta versión",
            "ClearSys_widget",
            0x3 | 0x40 | 0x40000);   // Sí/No/Cancelar + icono + siempre visible

        if (r == 6)          // Sí
        {
            if (IsInstalled())
                await InstallAsync(u);
            else
                Process.Start(new ProcessStartInfo(u.PageUrl) { UseShellExecute = true });
        }
        else if (r == 2)     // Cancelar = omitir esta versión
        {
            SetSkippedVersion(u.Tag);
        }
        // r == 7 (No): no hace nada, volverá a avisar en el próximo inicio
    }
}