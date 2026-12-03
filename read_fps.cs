// =====================================================================
//  read_fps.cs  -  FPS DEL JUEGO EN PRIMER PLANO (ETW, SIN RIVATUNER)
// =====================================================================
//  QUÉ HAY AQUÍ
//    FpsCfg ... ajustes de esta función: nombre de la sesión ETW, eventos
//               de DXGI que se cuentan, y la estabilidad de la lectura
//               (VENTANA_MS, SUAVIZADO, SALTO_BRUSCO, SIN_DATOS_MS).
//    Fps ...... Iniciar (arranca el hilo), Arrancar/Parar (sesión ETW),
//               OnEvento (anota la hora de cada cuadro), Calcular (FPS de
//               un proceso) y Run (bucle que elige el programa en primer
//               plano, suaviza y escribe S.Valor[It.FPS]).
//
//  QUÉ HACE
//    Cada vez que un juego dibuja un cuadro, Windows emite un evento del
//    proveedor "Microsoft-Windows-DXGI". Se guarda la hora de cada cuadro y
//    los FPS se calculan con los de los últimos instantes, suavizados.
//    Solo mide el programa en primer plano (nunca el propio widget).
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
// =====================================================================

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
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
        public const int EVENTO_PRESENT = 42;                             // DXGI: Present_Start
        public const int EVENTO_PRESENT_OVERLAY = 45;                     // DXGI: PresentMultiplaneOverlay_Start
        public const int MIN_FPS_VALIDO = 1;                              // por debajo de esto se muestra "--"
        public static readonly Guid PROVEEDOR_DXGI = new Guid("CA11C036-0102-4A2D-A6AD-F03CFED5D3C9");

        // ---- Estabilidad de la lectura ----
        public const double VENTANA_MS = 1500;     // cuadros de los últimos X ms que entran en el cálculo (más alto = más estable, más lento)
        public const double SUAVIZADO = 0.35;      // 0..1: cuánto pesa la lectura nueva (más bajo = más suave)
        public const double SALTO_BRUSCO = 0.5;    // si el valor cambia más de este % de golpe, se toma directo sin suavizar
        public const int SIN_DATOS_MS = 2500;      // sin cuadros durante este tiempo = se muestra "--"
    }

    static class Fps
    {
        // Cuadros de un proceso: horas (ms, relativas a la sesión) y cuándo llegó el último evento
        sealed class Hist
        {
            public readonly List<double> T = new List<double>();
            public long Llegada;
        }

        static bool _iniciado;
        static TraceEventSession _sesion;
        static Thread _hiloEtw;

        static readonly object _lk = new object();
        static readonly Dictionary<int, Hist> _hist = new Dictionary<int, Hist>();
        static double _suave = -1;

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
                _sesion.Source.AllEvents += OnEvento;

                var src = _sesion.Source;
                _hiloEtw = new Thread(() => { try { src.Process(); } catch (Exception ex) { Log("Process terminó: " + ex.Message); } })
                { IsBackground = true, Name = "FPS-ETW" };
                _hiloEtw.Start();

                S.Estado[It.FPS] = Est.OK;
                Log("Sesión ETW iniciada");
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
            lock (_lk) _hist.Clear();
            _suave = -1;
        }

        // Se ejecuta en el hilo de ETW por cada evento: solo anota la hora del cuadro.
        static void OnEvento(TraceEvent e)
        {
            if (e.ProviderGuid != FpsCfg.PROVEEDOR_DXGI) return;
            int id = (int)e.ID;
            if (id != FpsCfg.EVENTO_PRESENT && id != FpsCfg.EVENTO_PRESENT_OVERLAY) return;

            int pid = e.ProcessID;
            double ts = e.TimeStampRelativeMSec;
            lock (_lk)
            {
                if (!_hist.TryGetValue(pid, out Hist h)) { h = new Hist(); _hist[pid] = h; }
                h.T.Add(ts);
                h.Llegada = Environment.TickCount64;

                // Descartar cuadros muy viejos para no acumular memoria
                double limite = ts - FpsCfg.VENTANA_MS * 2;
                int k = 0;
                while (k < h.T.Count && h.T[k] < limite) k++;
                if (k > 0) h.T.RemoveRange(0, k);
            }
        }

        // FPS reales del proceso con las horas de sus cuadros; -1 si no hay datos
        static double Calcular(int pid)
        {
            lock (_lk)
            {
                if (!_hist.TryGetValue(pid, out Hist h)) return -1;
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
                        var viejos = new List<int>();
                        long ahora = Environment.TickCount64;
                        foreach (var kv in _hist) if (ahora - kv.Value.Llegada > 10000) viejos.Add(kv.Key);
                        foreach (int p in viejos) _hist.Remove(p);
                    }

                    // Programa en primer plano (el widget no toma foco, así que no se confunde)
                    int pidPrimerPlano = -1;
                    IntPtr h = N.GetForegroundWindow();
                    if (h != IntPtr.Zero && N.GetWindowThreadProcessId(h, out uint pid) != 0 && pid != miPid)
                        pidPrimerPlano = (int)pid;

                    double bruto = pidPrimerPlano > 0 ? Calcular(pidPrimerPlano) : -1;

                    if (bruto < FpsCfg.MIN_FPS_VALIDO) { _suave = -1; S.Valor[It.FPS] = -1; continue; }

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