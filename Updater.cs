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

    // ---------- Carpeta de datos y registro ----------

    static string DataDir
    {
        get
        {
            var dir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "ClearSys_widget");
            Directory.CreateDirectory(dir);
            return dir;
        }
    }

    static void Log(string msg)
    {
        try
        {
            File.AppendAllText(Path.Combine(DataDir, "updater.log"),
                $"{DateTime.Now:yyyy-MM-dd HH:mm:ss}  {msg}\n");
        }
        catch { }
    }

    // ---------- Versiones ----------

    static Version Normalize(Version v) =>
        new Version(v.Major, Math.Max(v.Minor, 0), Math.Max(v.Build, 0));

    // ---------- Versión omitida ----------

    static string? GetSkippedVersion()
    {
        try
        {
            var f = Path.Combine(DataDir, "skipped_version.txt");
            return File.Exists(f) ? File.ReadAllText(f).Trim() : null;
        }
        catch { return null; }
    }

    static void SetSkippedVersion(string tag)
    {
        try { File.WriteAllText(Path.Combine(DataDir, "skipped_version.txt"), tag); }
        catch { }
    }

    // ---------- Consulta a GitHub ----------

    static async Task<UpdateInfo?> CheckAsync()
    {
        try
        {
            Log("Consultando GitHub...");
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(15));
            var json = await Http.GetStringAsync(
                $"https://api.github.com/repos/{Repo}/releases/latest", cts.Token);

            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            var tag = root.GetProperty("tag_name").GetString()!;
            Log($"Tag en GitHub: {tag}");

            if (!Version.TryParse(tag.TrimStart('v', 'V'), out var latest))
            {
                Log("No pude leer la versión del tag");
                return null;
            }

            var current = Assembly.GetExecutingAssembly().GetName().Version!;
            Log($"Versión actual: {current} | última: {latest}");

            if (Normalize(latest) <= Normalize(current))
            {
                Log("No hay versión nueva");
                return null;
            }

            string? url = null;
            foreach (var a in root.GetProperty("assets").EnumerateArray())
            {
                var name = a.GetProperty("name").GetString();
                Log("Asset: " + name);
                if (name == InstallerName)
                    url = a.GetProperty("browser_download_url").GetString();
            }

            if (url == null)
            {
                Log("No encontré el instalador en el release");
                return null;
            }

            Log("Actualización encontrada: " + url);
            return new UpdateInfo(tag, url, root.GetProperty("html_url").GetString()!);
        }
        catch (Exception ex)
        {
            Log("ERROR: " + ex);
            return null;
        }
    }

    // ---------- Instalación ----------

    // Si existe unins000.exe junto al programa, es la versión instalada.
    static bool IsInstalled() =>
        File.Exists(Path.Combine(AppContext.BaseDirectory, "unins000.exe"));

    static async Task InstallAsync(UpdateInfo u)
    {
        try
        {
            var path = Path.Combine(Path.GetTempPath(), InstallerName);
            Log("Descargando instalador...");

            using (var s = await Http.GetStreamAsync(u.DownloadUrl))
            using (var f = File.Create(path))
            {
                await s.CopyToAsync(f);
            }

            Log("Ejecutando instalador");
            Process.Start(new ProcessStartInfo(path, "/SILENT /SUPPRESSMSGBOXES /CLOSEAPPLICATIONS")
            {
                UseShellExecute = true
            });

            Environment.Exit(0);
        }
        catch (Exception ex)
        {
            Log("ERROR al instalar: " + ex);
            MessageBoxW(IntPtr.Zero, "No se pudo descargar la actualización.",
                "ClearSys_widget", 0x10);
        }
    }

    // ---------- Punto de entrada ----------

    // manual = true cuando el usuario pulsa "Buscar actualizaciones" en Ajustes
    public static async Task RunAsync(bool manual = false)
    {
        Log("RunAsync iniciado");
        var u = await CheckAsync();

        if (u == null)
        {
            if (manual)
                MessageBoxW(IntPtr.Zero, "Ya tienes la última versión.",
                    "ClearSys_widget", 0x40);
            return;
        }

        if (!manual && GetSkippedVersion() == u.Tag)
        {
            Log("Versión omitida por el usuario: " + u.Tag);
            return;
        }

        int r = MessageBoxW(IntPtr.Zero,
            $"Hay una nueva versión disponible: {u.Tag}\n\n" +
            "Sí = Actualizar ahora\n" +
            "No = Recordármelo más tarde\n" +
            "Cancelar = Omitir esta versión",
            "ClearSys_widget",
            0x3 | 0x40 | 0x40000);   // Sí/No/Cancelar + icono + siempre visible

        Log("Respuesta del usuario: " + r);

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
        // r == 7 (No): volverá a avisar en el próximo inicio
    }
}