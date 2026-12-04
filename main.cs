// =====================================================================
//  main.cs  -  ARRANQUE, DATOS, ESTADO, AJUSTES GUARDADOS Y API NATIVA
// =====================================================================
//  QUÉ HAY AQUÍ
//    Programa.Main ... punto de entrada; solo llama a Ventana.Ejecutar().
//    It .............. lista de los 6 datos que puede mostrar el widget:
//                      CPU, CPU °C, GPU, GPU °C, RAM y FPS. Para cada uno
//                      define su nombre en Ajustes, la etiqueta, un texto de
//                      medida (para calcular el ancho), su clave en
//                      config.ini y si aparece por defecto (solo CPU y RAM).
//    Est ............. códigos de estado de un dato (cargando, ok, no
//                      disponible, sin administrador...).
//    S ............... estado global compartido: qué datos se muestran, sus
//                      valores (-1 = no disponible), transparencia, "siempre
//                      encima", si está hibernando (Activo) y si el programa
//                      está cerrando (Salir). También EsAdministrador().
//    Ini ............. guarda y carga config.ini en
//                      %APPDATA%\ClearSys_widget.
//    N ............... funciones nativas de kernel32, user32, pdh y psapi
//                      (CPU, memoria, contadores, ventana en primer plano,
//                      posición de ventanas).
//
//  QUÉ HACE
//    Es el punto de unión: los demás archivos leen y escriben S, usan Ini
//    para recordar ajustes y N para hablar con Windows.
//
//  PARA AGREGAR UN DATO NUEVO
//    1) Añadirlo en It (y subir N).  2) Medirlo en su propio archivo y
//    escribir el resultado en S.Valor[It.X] (ejemplo: read_fps.cs).
//    3) Si necesita un formato especial (°C, sin %), ajustar FormatearItem
//    en widget_draw.cs.
// =====================================================================

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace ClearSys_widget
{
    // #####################################################################
    //  PUNTO DE ENTRADA, CONFIGURACIÓN Y ESTADO
    // #####################################################################

    static class Programa
    {
        [STAThread]
        public static void Main()
        {
            _ = Task.Run(async () =>
            {
                await Task.Delay(1000);      // espera a que el widget ya esté visible
                await Updater.RunAsync();
            });

            Ventana.Ejecutar();
        }
    }

    static class It
    {
        public const int CPU = 0, CPUTEMP = 1, GPU = 2, GPUTEMP = 3, RAM = 4, FPS = 5, N = 6;
        public static readonly string[] NombreCasilla = { "CPU (uso %)", "CPU (\u00B0C)", "GPU (uso %)", "GPU (\u00B0C)", "RAM (uso %)", "FPS" };
        public static readonly string[] Etiqueta = { "CPU", "CPU", "GPU", "GPU", "RAM", "FPS" };
        public static readonly string[] Plantilla = { "CPU 100%", "CPU 100\u00B0C", "GPU 100%", "GPU 100\u00B0C", "RAM 100%", "FPS 999" };
        public static readonly string[] ClaveIni = { "MostrarCPU", "MostrarCPUTemp", "MostrarGPU", "MostrarGPUTemp", "MostrarRAM", "MostrarFPS" };
        public static readonly bool[] MostrarInicial = { true, false, false, false, true, false };
    }

    static class Info
    {
        public static readonly string Version =
            System.Reflection.Assembly.GetExecutingAssembly().GetName().Version!.ToString(2);
    }

    static class Est
    {
        public const int CARGANDO = 0, OK = 1, NO_DISP = 2, SIN_LHM = 3, SIN_ADMIN = 4;
    }

    // =====================================================================
    //  ESTADO GLOBAL COMPARTIDO
    // =====================================================================
    static class S
    {
        public static readonly bool[] Mostrar = new bool[It.N];
        public static readonly int[] Valor = new int[It.N];
        public static readonly int[] Estado = new int[It.N];
        public static int TranspPct = Cfg.TRANSPARENCIA_INICIAL;
        public static bool Encima = Cfg.ENCIMA_INICIAL;
        public static volatile int Activo = 1;      // 1 = midiendo, 0 = hibernado
        public static volatile int Salir = 0;

        public static readonly object Lock = new object();

        public static string RutaIni = "";

        public static bool EsAdministrador()
        {
            try
            {
                using (var id = WindowsIdentity.GetCurrent())
                    return new WindowsPrincipal(id).IsInRole(WindowsBuiltInRole.Administrator);
            }
            catch { return false; }
        }

        public static void Init()
        {
            for (int i = 0; i < It.N; i++) { Valor[i] = -1; Estado[i] = Est.CARGANDO; }
        }
    }

    // =====================================================================
    //  GUARDAR / CARGAR CONFIGURACIÓN
    // =====================================================================
    static class Ini
    {
        public static void PrepararRuta()
        {
            string appdata = Environment.GetEnvironmentVariable("APPDATA");
            string dir = string.IsNullOrEmpty(appdata) ? "." : Path.Combine(appdata, "ClearSys_widget");
            try { Directory.CreateDirectory(dir); } catch { }
            S.RutaIni = Path.Combine(dir, "config.ini");
        }

        public static int LeerInt(string clave, int porDefecto)
        {
            var sb = new StringBuilder(32);
            N.GetPrivateProfileString("Widget", clave, "", sb, 32, S.RutaIni);
            if (sb.Length == 0) return porDefecto;
            return int.TryParse(sb.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int v) ? v : 0;
        }

        public static void GuardarInt(string clave, int valor)
        {
            N.WritePrivateProfileString("Widget", clave, valor.ToString(CultureInfo.InvariantCulture), S.RutaIni);
        }

        public static void GuardarAjustes()
        {
            for (int i = 0; i < It.N; i++) GuardarInt(It.ClaveIni[i], S.Mostrar[i] ? 1 : 0);
            GuardarInt("Transparencia", S.TranspPct);
            GuardarInt("SiempreEncima", S.Encima ? 1 : 0);
        }

        public static void CargarAjustes()
        {
            for (int i = 0; i < It.N; i++) S.Mostrar[i] = LeerInt(It.ClaveIni[i], It.MostrarInicial[i] ? 1 : 0) != 0;
            int t = LeerInt("Transparencia", Cfg.TRANSPARENCIA_INICIAL);
            if (t < 0) t = 0;
            if (t > Cfg.TRANSPARENCIA_MAXIMA) t = Cfg.TRANSPARENCIA_MAXIMA;
            S.TranspPct = t;
            S.Encima = LeerInt("SiempreEncima", Cfg.ENCIMA_INICIAL ? 1 : 0) != 0;
        }
    }

    // =====================================================================
    //  API NATIVA
    // =====================================================================
    static class N
    {
        public delegate IntPtr HookProc(int code, IntPtr wp, IntPtr lp);

        public static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        public static readonly IntPtr HWND_NOTOPMOST = new IntPtr(-2);
        public const uint SWP_NOSIZE = 1, SWP_NOMOVE = 2, SWP_NOZORDER = 4, SWP_NOACTIVATE = 0x10;

        [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
        [DllImport("user32.dll")] public static extern int SetWindowRgn(IntPtr h, IntPtr rgn, bool redraw);
        [DllImport("gdi32.dll")] public static extern IntPtr CreateRoundRectRgn(int l, int t, int r, int b, int w, int h);
        [DllImport("user32.dll")] public static extern bool SetLayeredWindowAttributes(IntPtr h, uint key, byte alpha, uint flags);
        [DllImport("user32.dll")] public static extern IntPtr WindowFromPoint(POINT p);
        [DllImport("user32.dll")] public static extern IntPtr GetAncestor(IntPtr h, uint flags);
        [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
        [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
        [DllImport("user32.dll", SetLastError = true)] public static extern IntPtr SetWindowsHookEx(int id, HookProc proc, IntPtr mod, uint thread);
        [DllImport("user32.dll")] public static extern bool UnhookWindowsHookEx(IntPtr hook);
        [DllImport("user32.dll")] public static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr wp, IntPtr lp);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr GetModuleHandle(string name);
        [DllImport("kernel32.dll")] public static extern bool GetSystemTimes(out ulong idle, out ulong kernel, out ulong user);
        [DllImport("kernel32.dll")] public static extern bool GlobalMemoryStatusEx(ref MEMSTAT m);
        [DllImport("kernel32.dll")] public static extern uint GetCurrentProcessId();

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        public static extern int GetPrivateProfileString(string app, string key, string def, StringBuilder ret, int size, string file);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        public static extern bool WritePrivateProfileString(string app, string key, string val, string file);

        [DllImport("pdh.dll", CharSet = CharSet.Unicode)] public static extern uint PdhOpenQueryW(string src, IntPtr user, out IntPtr q);
        [DllImport("pdh.dll", CharSet = CharSet.Unicode)] public static extern uint PdhAddEnglishCounterW(IntPtr q, string path, IntPtr user, out IntPtr c);
        [DllImport("pdh.dll")] public static extern uint PdhCollectQueryData(IntPtr q);
        [DllImport("pdh.dll", CharSet = CharSet.Unicode)]
        public static extern uint PdhGetFormattedCounterArrayW(IntPtr c, uint fmt, ref uint size, out uint count, IntPtr buf);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern IntPtr CreateFileW(string name, uint access, uint share, IntPtr sec, uint disp, uint flags, IntPtr tmpl);
        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool DeviceIoControl(IntPtr h, uint code, byte[] inBuf, uint inSize, byte[] outBuf, uint outSize, out uint ret, IntPtr ov);
        [DllImport("kernel32.dll")] public static extern bool CloseHandle(IntPtr h);
        [DllImport("kernel32.dll")] public static extern IntPtr OpenProcess(uint access, bool inherit, uint pid);
        [DllImport("psapi.dll")] public static extern bool EmptyWorkingSet(IntPtr h);

        [StructLayout(LayoutKind.Sequential)]
        public struct MEMSTAT
        {
            public uint dwLength, dwMemoryLoad;
            public ulong ullTotalPhys, ullAvailPhys, ullTotalPageFile, ullAvailPageFile, ullTotalVirtual, ullAvailVirtual, ullAvailExtendedVirtual;
        }

        public static MEMSTAT MemoriaActual()
        {
            var m = new MEMSTAT();
            m.dwLength = (uint)Marshal.SizeOf<MEMSTAT>();
            GlobalMemoryStatusEx(ref m);
            return m;
        }
    }
}