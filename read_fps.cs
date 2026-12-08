// =====================================================================
//  read_fps.cs  -  FPS DEL JUEGO EN PRIMER PLANO (ETW, SIN RIVATUNER)
// =====================================================================
//  QUÉ HAY AQUÍ
//    FpsCfg ... ajustes de esta función: nombre de la sesión ETW, eventos
//               que se cuentan (DXGI, Direct3D 9 y kernel de gráficos) y la
//               estabilidad de la lectura (VENTANA_MS, SUAVIZADO,
//               SALTO_BRUSCO, SIN_DATOS_MS).
//    FpsApi ... pequeñas llamadas a Windows propias de este archivo
//               (tamaño de la ventana y del monitor).
//    Fps ...... Iniciar (arranca el hilo), Arrancar/Parar (sesión ETW),
//               OnEvento (anota la hora de cada cuadro), Calcular (FPS de
//               un proceso), BuscarAlternativo (juego que dibuja desde otro
//               proceso) y Run (bucle que elige el programa en primer
//               plano, suaviza y escribe S.Valor[It.FPS]).
//
//  QUÉ HACE
//    Cada vez que un juego dibuja un cuadro, Windows emite un evento.
//    Se escuchan tres fuentes, en este orden de prioridad:
//      1) DXGI   (DirectX 10/11/12)
//      2) D3D9   (DirectX 9: muchos simuladores)
//      3) Kernel (DxgKrnl: OpenGL, Vulkan y lo que no pasa por las anteriores)
//    Cada proceso usa UNA sola fuente (la de mayor prioridad con datos)
//    para no contar los cuadros dos veces.
//    Se guarda la hora de cada cuadro y los FPS se calculan con los de los
//    últimos instantes, suavizados.
//    Mide el programa en primer plano (nunca el propio widget). Si ese
//    programa no tiene datos y su ventana cubre toda la pantalla, se usa el
//    proceso que más está dibujando (juegos con lanzador o proceso hijo).
//    Si no llegan cuadros durante SIN_DATOS_MS, se muestra "--".
//    La sesión ETW solo está abierta mientras FPS esté activado en Ajustes
//    y el widget no esté hibernando.
//
//  REQUISITOS
//    - Ejecutar como administrador (ya lo pide app.manifest).
//    - Paquete NuGet "Microsoft.Diagnostics.Tracing.TraceEvent" en el .csproj.
//    - Fps.Iniciar() debe llamarse al crear la ventana, junto a Gpu.Iniciar().
//
//  DIAGNÓSTICO
//    Si algo falla, queda un registro en
//    %APPDATA%\ClearSys_widget\read_fps.log (máximo 40 líneas).
//    También anota qué programa y qué fuente se está midiendo.
// =====================================================================

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Diagnostics.Tracing;
using Microsoft.Diagnostics.Tracing.Session;

namespace ClearSys_widget
{
    // #####################################################################
    //  AJUSTES DE ESTA FUNCIÓN
    // #####################################################################
    static class FpsCfg
    {
        public const string NOMBRE_SESION = "ClearSysFps";                // nombre de la sesión ETW

        // ---- Eventos que cuentan como "un cuadro" ----
        public const int EVENTO_PRESENT = 42;                             // DXGI: Present_Start
        public const int EVENTO_PRESENT_OVERLAY = 45;                     // DXGI: PresentMultiplaneOverlay_Start
        public const int EVENTO_D3D9_PRESENT = 1;                         // Direct3D 9: Present_Start
        public const int EVENTO_KERNEL_PRESENT = 184;                     // DxgKrnl: Present_Info (OpenGL, Vulkan...)
        public const ulong KERNEL_PALABRAS_CLAVE = 0x8000000;             // solo eventos de "present" (menos carga que activarlo todo)

        public const int MIN_FPS_VALIDO = 1;                              // por debajo de esto se muestra "--"
        public const int FALLBACK_MIN_FPS = 5;                            // para elegir otro proceso cuando el de primer plano no tiene datos

        public static readonly Guid PROVEEDOR_DXGI = new Guid("CA11C036-0102-4A2D-A6AD-F03CFED5D3C9");
        public static readonly Guid PROVEEDOR_D3D9 = new Guid("783ACA0A-790E-4D7F-8451-AA850511C6B9");
        public static readonly Guid PROVEEDOR_KERNEL = new Guid("802EC45A-1E99-4B83-9920-87C98277BA9D");

        // Programas del sistema que nunca se consideran "el juego" (dibujan a todas horas)
        public static readonly string[] IGNORAR =
        {
            "dwm", "explorer", "applicationframehost", "shellexperiencehost", "searchhost", "searchapp",
            "startmenuexperiencehost", "textinputhost", "csrss", "system", "idle", "taskmgr", "msedgewebview2"
        };

        // ---- Estabilidad de la lectura ----
        public const double VENTANA_MS = 1500;     // cuadros de los últimos X ms que entran en el cálculo (más alto = más estable, más lento)
        public const double SUAVIZADO = 0.35;      // 0..1: cuánto pesa la lectura nueva (más bajo = más suave)
        public const double SALTO_BRUSCO = 0.5;    // si el valor cambia más de este % de golpe, se toma directo sin suavizar
        public const int SIN_DATOS_MS = 2500;      // sin cuadros durante este tiempo = se muestra "--"
    }

    static class Fps
    {
        // Fuentes de cuadros, de mayor a menor prioridad
        const int F_DXGI = 0, F_D3D9 = 1, F_KERNEL = 2, N_FUENTES = 3;
        static readonly string[] NOMBRE_FUENTE = { "DXGI", "D3D9", "Kernel" };

        // Cuadros de un proceso y una fuente: horas (ms, relativas a la sesión) y cuándo llegó el último evento
        sealed class Hist
        {
            public readonly List<double> T = new List<double>();
            public long Llegada;
        }

        // Llamadas a Windows propias de este archivo
        static class FpsApi
        {
            [StructLayout(LayoutKind.Sequential)]
            public struct Rc { public int Left, Top, Right, Bottom; }

            [StructLayout(LayoutKind.Sequential)]
            public struct MonInfo { public uint cbSize; public Rc rcMonitor; public Rc rcWork; public uint dwFlags; }

            [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hwnd, out Rc r);
            [DllImport("user32.dll")] public static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint flags);
            [DllImport("user32.dll")] public static extern bool GetMonitorInfoW(IntPtr mon, ref MonInfo mi);
        }

        static bool _iniciado;
        static TraceEventSession _sesion;
        static Thread _hiloEtw;

        static readonly object _lk = new object();
        // clave = (pid << 2) | fuente
        static readonly Dictionary<long, Hist> _hist = new Dictionary<long, Hist>();
        static readonly Dictionary<int, bool> _ignorar = new Dictionary<int, bool>();   // caché: ¿este proceso es del sistema?
        static double _suave = -1;
        static int _pidActual = -1, _fuenteActual = -1;

        static long Clave(int pid, int fuente) { return ((long)pid << 2) | (long)fuente; }

        // ---------- registro: %APPDATA%\ClearSys_widget\read_fps.log ----------
        static int _nLog;
        static void Log(string m)
        {
            try
            {
                if (_nLog++ > 40) return;
                string dir = string.IsNullOrEmpty(S.RutaIni) ? "." : Path.GetDirectoryName(S.RutaIni);
                File.AppendAllText(Path.Combine(dir, "read_fps.log"), DateTime.Now.ToString("HH:mm:ss ") + m + "\r\n");
            }
            catch { }
        }

        public static void Iniciar()
        {
            if (_iniciado) return;
            _iniciado = true;
            new Thread(Run) { IsBackground = true, Name = "FPS" }.Start();
        }

        // ---------- sesión ETW ----------
        static bool Arrancar()
        {
            if (!S.EsAdministrador()) { S.Estado[It.FPS] = Est.SIN_ADMIN; Log("Sin administrador: ETW no se puede abrir"); return false; }
            try
            {
                _sesion = new TraceEventSession(FpsCfg.NOMBRE_SESION) { StopOnDispose = true };
                _sesion.EnableProvider(FpsCfg.PROVEEDOR_DXGI);
                _sesion.EnableProvider(FpsCfg.PROVEEDOR_D3D9);
                try
                {
                    // Kernel de gráficos: cubre OpenGL, Vulkan y otros. Si falla, siguen funcionando DXGI y D3D9.
                    _sesion.EnableProvider(FpsCfg.PROVEEDOR_KERNEL, TraceEventLevel.Informational, FpsCfg.KERNEL_PALABRAS_CLAVE);
                }
                catch (Exception ex) { Log("No se pudo activar DxgKrnl: " + ex.Message); }

                _sesion.Source.AllEvents += OnEvento;

                var src = _sesion.Source;
                _hiloEtw = new Thread(() => { try { src.Process(); } catch (Exception ex) { Log("Process terminó: " + ex.Message); } })
                { IsBackground = true, Name = "FPS-ETW" };
                _hiloEtw.Start();

                S.Estado[It.FPS] = Est.OK;
                Log("Sesión ETW iniciada (DXGI + D3D9 + Kernel)");
                return true;
            }
            catch (Exception ex)
            {
                Log("Error al iniciar ETW: " + ex);
                S.Estado[It.FPS] = Est.NO_DISP;
                Parar();
                return false;
            }
        }

        static void Parar()
        {
            try { _sesion?.Dispose(); } catch { }
            _sesion = null;
            _hiloEtw = null;
            lock (_lk) { _hist.Clear(); _ignorar.Clear(); }
            _suave = -1;
            _pidActual = -1;
            _fuenteActual = -1;
        }

        // Se ejecuta en el hilo de ETW por cada evento: solo anota la hora del cuadro.
        static void OnEvento(TraceEvent e)
        {
            int id = (int)e.ID;
            Guid g = e.ProviderGuid;
            int fuente;

            if (g == FpsCfg.PROVEEDOR_DXGI)
            {
                if (id != FpsCfg.EVENTO_PRESENT && id != FpsCfg.EVENTO_PRESENT_OVERLAY) return;
                fuente = F_DXGI;
            }
            else if (g == FpsCfg.PROVEEDOR_D3D9)
            {
                if (id != FpsCfg.EVENTO_D3D9_PRESENT) return;
                fuente = F_D3D9;
            }
            else if (g == FpsCfg.PROVEEDOR_KERNEL)
            {
                if (id != FpsCfg.EVENTO_KERNEL_PRESENT) return;
                fuente = F_KERNEL;
            }
            else return;

            int pid = e.ProcessID;
            if (pid <= 4) return;                       // sin proceso / System
            double ts = e.TimeStampRelativeMSec;
            long clave = Clave(pid, fuente);

            lock (_lk)
            {
                if (!_hist.TryGetValue(clave, out Hist h)) { h = new Hist(); _hist[clave] = h; }
                h.T.Add(ts);
                h.Llegada = Environment.TickCount64;

                // Descartar cuadros muy viejos para no acumular memoria
                double limite = ts - FpsCfg.VENTANA_MS * 2;
                int k = 0;
                while (k < h.T.Count && h.T[k] < limite) k++;
                if (k > 0) h.T.RemoveRange(0, k);
            }
        }

        // FPS de una sola fuente de un proceso; -1 si no hay datos (llamar con _lk tomado)
        static double CalcularHist(long clave)
        {
            if (!_hist.TryGetValue(clave, out Hist h)) return -1;
            if (Environment.TickCount64 - h.Llegada > FpsCfg.SIN_DATOS_MS) return -1;   // el juego dejó de dibujar
            int n = h.T.Count;
            if (n < 2) return -1;

            double ultimo = h.T[n - 1];
            int i = n - 1;
            while (i > 0 && h.T[i - 1] >= ultimo - FpsCfg.VENTANA_MS) i--;
            int cuadros = n - i;
            double ms = ultimo - h.T[i];
            if (cuadros < 2 || ms <= 0) return -1;
            return (cuadros - 1) * 1000.0 / ms;
        }

        // FPS reales del proceso: usa la primera fuente (DXGI > D3D9 > Kernel) que tenga datos; -1 si ninguna
        static double Calcular(int pid, out int fuente)
        {
            lock (_lk)
            {
                for (int f = 0; f < N_FUENTES; f++)
                {
                    double v = CalcularHist(Clave(pid, f));
                    if (v >= FpsCfg.MIN_FPS_VALIDO) { fuente = f; return v; }
                }
            }
            fuente = -1;
            return -1;
        }

        // ¿Es un programa del sistema que nunca debe contarse como juego?
        static bool EsDelSistema(int pid)
        {
            lock (_lk)
            {
                if (_ignorar.TryGetValue(pid, out bool r)) return r;
            }
            bool ignorar = false;
            try
            {
                string nombre = Process.GetProcessById(pid).ProcessName.ToLowerInvariant();
                foreach (string s in FpsCfg.IGNORAR) if (nombre == s) { ignorar = true; break; }
            }
            catch { ignorar = true; }     // el proceso ya no existe
            lock (_lk) _ignorar[pid] = ignorar;
            return ignorar;
        }

        // El programa en primer plano no tiene datos: busca el proceso que más está dibujando
        // (juegos con lanzador, proceso hijo, etc.). Devuelve su PID o -1.
        static int BuscarAlternativo(uint miPid, out double fps, out int fuente)
        {
            fps = -1; fuente = -1;
            int mejor = -1;

            var pids = new HashSet<int>();
            lock (_lk) foreach (long k in _hist.Keys) pids.Add((int)(k >> 2));

            foreach (int pid in pids)
            {
                if (pid == (int)miPid || EsDelSistema(pid)) continue;
                double v = Calcular(pid, out int f);
                if (v >= FpsCfg.FALLBACK_MIN_FPS && v > fps) { fps = v; fuente = f; mejor = pid; }
            }
            return mejor;
        }

        // ¿La ventana cubre todo su monitor? (pantalla completa o ventana sin bordes)
        static bool CubrePantalla(IntPtr hwnd)
        {
            try
            {
                if (!FpsApi.GetWindowRect(hwnd, out FpsApi.Rc r)) return false;
                IntPtr mon = FpsApi.MonitorFromWindow(hwnd, 2 /*MONITOR_DEFAULTTONEAREST*/);
                var mi = new FpsApi.MonInfo { cbSize = (uint)Marshal.SizeOf<FpsApi.MonInfo>() };
                if (mon == IntPtr.Zero || !FpsApi.GetMonitorInfoW(mon, ref mi)) return false;
                return r.Left <= mi.rcMonitor.Left && r.Top <= mi.rcMonitor.Top
                    && r.Right >= mi.rcMonitor.Right && r.Bottom >= mi.rcMonitor.Bottom;
            }
            catch { return false; }
        }

        static string NombreProceso(int pid)
        {
            try { return Process.GetProcessById(pid).ProcessName; } catch { return "?"; }
        }

        // ---------- bucle de cálculo ----------
        static void Run()
        {
            bool activa = false;
            uint miPid = N.GetCurrentProcessId();

            while (S.Salir == 0)
            {
                try
                {
                    bool medir = S.Activo != 0 && S.Mostrar[It.FPS];

                    if (!medir)
                    {
                        if (activa) { Parar(); activa = false; Log("Sesión ETW detenida"); }
                        S.Valor[It.FPS] = -1;
                        Thread.Sleep(500);
                        continue;
                    }

                    if (!activa)
                    {
                        activa = Arrancar();
                        if (!activa) { Thread.Sleep(3000); continue; }     // reintenta más tarde
                    }

                    Thread.Sleep(Cfg.INTERVALO_DATOS_MS);

                    // Limpiar procesos que ya no dibujan
                    lock (_lk)
                    {
                        var viejos = new List<long>();
                        long ahora = Environment.TickCount64;
                        foreach (var kv in _hist) if (ahora - kv.Value.Llegada > 10000) viejos.Add(kv.Key);
                        foreach (long k in viejos) _hist.Remove(k);
                    }

                    // Programa en primer plano (el widget no toma foco, así que no se confunde)
                    int pidPrimerPlano = -1;
                    bool cubre = false;
                    IntPtr h = N.GetForegroundWindow();
                    if (h != IntPtr.Zero && N.GetWindowThreadProcessId(h, out uint pid) != 0 && pid != miPid)
                    {
                        pidPrimerPlano = (int)pid;
                        cubre = CubrePantalla(h);
                    }

                    double bruto = -1;
                    int fuente = -1, pidUsado = -1;

                    if (pidPrimerPlano > 0)
                    {
                        bruto = Calcular(pidPrimerPlano, out fuente);
                        pidUsado = pidPrimerPlano;
                    }

                    // Sin datos en el primer plano, pero la ventana ocupa toda la pantalla: probablemente es un juego
                    // que dibuja desde otro proceso (lanzador, proceso hijo...)
                    if (bruto < FpsCfg.MIN_FPS_VALIDO && cubre)
                    {
                        int alt = BuscarAlternativo(miPid, out double fa, out int fu);
                        if (alt > 0) { bruto = fa; fuente = fu; pidUsado = alt; }
                    }

                    if (bruto < FpsCfg.MIN_FPS_VALIDO)
                    {
                        _suave = -1; _pidActual = -1; _fuenteActual = -1;
                        S.Valor[It.FPS] = -1;
                        continue;
                    }

                    // Si cambió el programa o la fuente medida, empezar el suavizado de cero y dejarlo anotado
                    if (pidUsado != _pidActual || fuente != _fuenteActual)
                    {
                        _pidActual = pidUsado; _fuenteActual = fuente; _suave = -1;
                        Log("Midiendo " + NombreProceso(pidUsado) + " (pid " + pidUsado + ") con " + NOMBRE_FUENTE[fuente]);
                    }

                    // Suavizado: media móvil exponencial (los saltos grandes se aceptan directo)
                    if (_suave < 0 || Math.Abs(bruto - _suave) > _suave * FpsCfg.SALTO_BRUSCO) _suave = bruto;
                    else _suave += FpsCfg.SUAVIZADO * (bruto - _suave);

                    S.Valor[It.FPS] = (int)(_suave + 0.5);
                }
                catch (Exception ex) { Log("Error en el bucle: " + ex.Message); Thread.Sleep(1000); }
            }
            Parar();
        }
    }
}