// =====================================================================
//  process_monitor.cs  -  MEDICIÓN DE CPU, RAM, GPU Y TEMPERATURAS
// =====================================================================
//  QUÉ HAY AQUÍ
//    Locales ... uso de CPU (diferencia entre dos lecturas de GetSystemTimes)
//                y de RAM (porcentaje en uso). Se actualiza desde el
//                temporizador de la ventana, cada segundo.
//                La CPU se estabiliza de dos formas: ignora lecturas
//                demasiado seguidas (MIN_MEDICION_MS) y las suaviza con una
//                media móvil (SUAVIZADO_CPU). Ambos ajustes están al inicio
//                de la clase.
//    Pdh ....... uso de GPU con el contador de Windows
//                "GPU Engine(*)\Utilization Percentage". Sirve para NVIDIA,
//                AMD e Intel; es el método de las GPU que no son NVIDIA
//                (y el respaldo cuando NVML no está).
//    Nvml ...... uso de GPU NVIDIA con nvml.dll (viene con el driver), el
//                mismo dato que muestra Afterburner. Solo funciona en NVIDIA
//                y NO lee temperatura.
//    GpuTemp ... temperatura de GPU NVIDIA, AMD e Intel con
//                LibreHardwareMonitorLib (único método para temperatura).
//                Si la GPU no expone sensor de temperatura (algunas
//                integradas) se muestra "--".
//    Gpu ....... hilo propio que mide uso y temperatura de la GPU sin frenar
//                la ventana. Solo mide lo que está activado en Ajustes y se
//                pausa cuando el widget hiberna (S.Activo = 0).
//    CpuTemp ... hilo propio que lee la temperatura de la CPU con
//                LibreHardwareMonitorLib y la guarda en S.Valor[It.CPUTEMP]
//                (-1 = no disponible). Solo abre el hardware mientras
//                "CPU (°C)" esté activado en Ajustes.
//
//  QUÉ HACE
//    Escribe los resultados en S.Valor[...]; el widget solo los lee.
//    Un valor -1 significa "no disponible" y se dibuja como "--".
//
//  REQUISITOS (CpuTemp y GpuTemp)
//    - Ejecutar como administrador (app.manifest).
//    - Paquete NuGet "LibreHardwareMonitorLib" en el .csproj
//      (conviene la última versión para que lea bien las GPU AMD recientes).
//    - CpuTemp.Iniciar() debe llamarse al crear la ventana.
//
//  NO ESTÁ AQUÍ
//    Lectura de FPS: está en read_fps.cs.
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
using LibreHardwareMonitor.Hardware;

namespace ClearSys_widget
{
    // #####################################################################
    //  PROCESOS: MEDICIÓN (CPU, RAM, GPU y TEMPERATURAS)
    // #####################################################################

    // =====================================================================
    //  CPU y RAM locales
    // =====================================================================
    static class Locales
    {
        // ---- Ajustes de estabilidad de la CPU ----
        const int MIN_MEDICION_MS = 400;     // se ignoran lecturas más seguidas que esto (muestras demasiado cortas = ruido)
        const double SUAVIZADO_CPU = 0.5;    // 0..1: peso de la lectura nueva (más bajo = más suave; 1 = sin suavizar)

        static ulong _antIdle, _antKernel, _antUser;
        static long _tAnt;
        static double _cpuSuave = -1;

        public static void ReiniciarCpu() { _antIdle = 0; _antKernel = 0; _antUser = 0; _tAnt = 0; _cpuSuave = -1; }

        public static void Actualizar()
        {
            if (S.Mostrar[It.CPU])
            {
                long ahora = Environment.TickCount64;
                bool muestraCorta = _antIdle != 0 && ahora - _tAnt < MIN_MEDICION_MS;

                if (!muestraCorta && N.GetSystemTimes(out ulong i, out ulong k, out ulong u))
                {
                    if (_antIdle != 0)
                    {
                        ulong dIdle = i - _antIdle;
                        ulong dTotal = (k - _antKernel) + (u - _antUser);
                        if (dTotal > 0)
                        {
                            double cpu = 100.0 * (double)(dTotal - dIdle) / (double)dTotal;
                            if (_cpuSuave < 0) _cpuSuave = cpu;
                            else _cpuSuave += SUAVIZADO_CPU * (cpu - _cpuSuave);
                            S.Valor[It.CPU] = (int)(_cpuSuave + 0.5);
                        }
                    }
                    _antIdle = i; _antKernel = k; _antUser = u;
                    _tAnt = ahora;
                }
            }
            else
            {
                ReiniciarCpu();
                S.Valor[It.CPU] = -1;
            }

            if (S.Mostrar[It.RAM]) S.Valor[It.RAM] = (int)N.MemoriaActual().dwMemoryLoad;
            else S.Valor[It.RAM] = -1;
        }
    }

    // =====================================================================
    //  PDH (contadores de Windows): uso de GPU
    // =====================================================================
    static class Pdh
    {
        const uint PDH_MORE_DATA = 0x800007D2;
        const uint PDH_FMT_DOUBLE = 0x200;

        // Estructura PDH_FMT_COUNTERVALUE_ITEM_W en x64: szName(8) + CStatus(4) + pad(4) + double(8) = 24 bytes
        public static List<KeyValuePair<string, double>> LeerArray(IntPtr c)
        {
            uint size = 0, count = 0;
            uint s = N.PdhGetFormattedCounterArrayW(c, PDH_FMT_DOUBLE, ref size, out count, IntPtr.Zero);
            if (s != PDH_MORE_DATA || size == 0) return null;

            IntPtr buf = Marshal.AllocHGlobal((int)size);
            try
            {
                s = N.PdhGetFormattedCounterArrayW(c, PDH_FMT_DOUBLE, ref size, out count, buf);
                if (s != 0) return null;

                var lista = new List<KeyValuePair<string, double>>();
                for (int i = 0; i < count; i++)
                {
                    IntPtr it = IntPtr.Add(buf, i * 24);
                    string nombre = Marshal.PtrToStringUni(Marshal.ReadIntPtr(it)) ?? "";
                    int st = Marshal.ReadInt32(it, 8);
                    if (st != 0 && st != 1) continue;     // VALID_DATA / NEW_DATA
                    double v = BitConverter.Int64BitsToDouble(Marshal.ReadInt64(it, 16));
                    lista.Add(new KeyValuePair<string, double>(nombre, v));
                }
                return lista;
            }
            finally { Marshal.FreeHGlobal(buf); }
        }

        public static int LeerGpu(IntPtr q, IntPtr c)
        {
            if (N.PdhCollectQueryData(q) != 0) return -1;
            var items = LeerArray(c);
            if (items == null) return -1;

            var grupos = new Dictionary<string, double>();
            foreach (var kv in items)
            {
                string n = kv.Key;
                int l = n.IndexOf("luid_", StringComparison.Ordinal);
                int e = n.IndexOf("_engtype_", StringComparison.Ordinal);
                if (l < 0 || e < 0) continue;
                string tipo = n.Substring(e + 9);
                int eng = n.IndexOf("_eng_", l, StringComparison.Ordinal);
                string gpu = n.Substring(l, ((eng < 0) ? e : eng) - l);
                string clave = gpu + "|" + tipo;
                grupos.TryGetValue(clave, out double acc);
                grupos[clave] = acc + kv.Value;
            }

            double mx = 0;
            foreach (var v in grupos.Values) if (v > mx) mx = v;
            if (mx > 100) mx = 100;
            return (int)(mx + 0.5);
        }
    }

    // =====================================================================
    //  NVML (solo uso de GPU NVIDIA)
    //  La temperatura ya NO se lee aquí: va por LibreHardwareMonitor (GpuTemp).
    // =====================================================================
    static class Nvml
    {
        delegate int FnInit();
        delegate int FnHandle(uint index, out IntPtr dev);

        [StructLayout(LayoutKind.Sequential)] struct Uso { public uint gpu, memoria; }
        delegate int FnUso(IntPtr dev, out Uso uso);

        static FnUso _uso;
        static IntPtr _dev;

        public static bool Iniciar()
        {
            try
            {
                IntPtr m;
                if (!NativeLibrary.TryLoad("nvml.dll", out m) &&
                    !NativeLibrary.TryLoad(@"C:\Program Files\NVIDIA Corporation\NVSMI\nvml.dll", out m))
                    return false;

                if (!NativeLibrary.TryGetExport(m, "nvmlInit_v2", out IntPtr pInit)) return false;
                if (!NativeLibrary.TryGetExport(m, "nvmlDeviceGetHandleByIndex_v2", out IntPtr pHandle)) return false;
                if (!NativeLibrary.TryGetExport(m, "nvmlDeviceGetUtilizationRates", out IntPtr pUso)) return false;

                var init = Marshal.GetDelegateForFunctionPointer<FnInit>(pInit);
                var handle = Marshal.GetDelegateForFunctionPointer<FnHandle>(pHandle);
                _uso = Marshal.GetDelegateForFunctionPointer<FnUso>(pUso);

                if (init() != 0) return false;
                if (handle(0, out _dev) != 0) return false;
                return true;
            }
            catch { return false; }
        }

        public static bool LeerUso(out uint u)
        {
            u = 0;
            try
            {
                if (_uso == null || _uso(_dev, out Uso x) != 0) return false;
                u = x.gpu;
                return true;
            }
            catch { return false; }
        }
    }

    // =====================================================================
    //  TEMPERATURA DE GPU (LibreHardwareMonitorLib) - NVIDIA, AMD e Intel
    //  Único método para la temperatura de la GPU.
    //  Lo llama el hilo Gpu, así que no necesita hilo propio.
    //  Tiene su propio objeto Computer, aparte del de CpuTemp.
    // =====================================================================
    static class GpuTemp
    {
        const int REINTENTO_MS = 10000;   // tras un error, se vuelve a intentar abrir el hardware cada 10 s

        static Computer _pc;
        static long _proximoIntento;      // TickCount64 a partir del cual se puede reintentar

        sealed class UpdateVisitor : IVisitor
        {
            public void VisitComputer(IComputer computer) => computer.Traverse(this);

            public void VisitHardware(IHardware hardware)
            {
                hardware.Update();
                foreach (IHardware sub in hardware.SubHardware)
                    sub.Accept(this);
            }

            public void VisitSensor(ISensor sensor) { }
            public void VisitParameter(IParameter parameter) { }
        }

        static readonly UpdateVisitor _visitor = new UpdateVisitor();

        static bool EsGpu(HardwareType t) =>
            t == HardwareType.GpuNvidia || t == HardwareType.GpuAmd || t == HardwareType.GpuIntel;

        // Temperatura de un hardware: "GPU Core" si existe; si no, la mayor
        // (ignora sensores tipo "Distance to TjMax").
        static double TempDe(IHardware hw)
        {
            double mayor = -1;

            foreach (ISensor s in hw.Sensors)
            {
                if (s.SensorType != SensorType.Temperature || !s.Value.HasValue) continue;
                if (s.Name.Contains("Distance", StringComparison.OrdinalIgnoreCase)) continue;

                if (s.Name.Contains("Core", StringComparison.OrdinalIgnoreCase))
                    return s.Value.Value;

                if (s.Value.Value > mayor) mayor = s.Value.Value;
            }

            // Algunas GPU (AMD/APU) guardan sus sensores en SubHardware
            if (mayor < 0)
            {
                foreach (IHardware sub in hw.SubHardware)
                {
                    double t = TempDe(sub);
                    if (t > mayor) mayor = t;
                }
            }

            return mayor;
        }

        public static int Leer()
        {
            if (_pc == null && Environment.TickCount64 < _proximoIntento) return -1;

            try
            {
                if (_pc == null)
                {
                    _pc = new Computer { IsGpuEnabled = true };
                    _pc.Open();
                }

                _pc.Accept(_visitor);    // actualiza todas las GPU y sus subhardware

                // Se prefiere la GPU dedicada sobre la integrada de Intel.
                // Entre GPU del mismo nivel (p. ej. iGPU AMD + NVIDIA) gana la más caliente,
                // que normalmente es la que está trabajando.
                double mejor = -1;
                int prioridadMejor = -1;

                foreach (IHardware hw in _pc.Hardware)
                {
                    if (!EsGpu(hw.HardwareType)) continue;

                    double t = TempDe(hw);
                    if (t < 0) continue;

                    int prioridad = hw.HardwareType == HardwareType.GpuIntel ? 0 : 1;
                    if (prioridad > prioridadMejor || (prioridad == prioridadMejor && t > mejor))
                    {
                        prioridadMejor = prioridad;
                        mejor = t;
                    }
                }

                return mejor >= 0 ? (int)Math.Round(mejor) : -1;
            }
            catch
            {
                Cerrar();
                _proximoIntento = Environment.TickCount64 + REINTENTO_MS;
                return -1;
            }
        }

        public static void Cerrar()
        {
            if (_pc == null) return;
            try { _pc.Close(); } catch { }
            _pc = null;
        }
    }

    // =====================================================================
    //  GPU: hilo propio que mide uso (NVML / contadores de Windows) y
    //  temperatura (LibreHardwareMonitor).
    //  Va aparte para que la lectura no frene la ventana. Solo mide lo que está
    //  marcado en Ajustes, y se duerme cuando el widget está hibernado.
    // =====================================================================
    static class Gpu
    {
        static bool _iniciado;

        public static void Iniciar()
        {
            if (_iniciado) return;
            _iniciado = true;
            new Thread(Run) { IsBackground = true, Name = "GPU" }.Start();
        }

        static void Run()
        {
            IntPtr q = IntPtr.Zero, c = IntPtr.Zero;
            bool pdhIntentado = false, pdhListo = false;
            bool nvmlIntentado = false, nvmlOk = false;
            bool dormido = false;

            while (S.Salir == 0)
            {
                try
                {
                    // Hibernado: no se mide nada y se libera el hardware
                    if (S.Activo == 0)
                    {
                        dormido = true;
                        GpuTemp.Cerrar();
                        Thread.Sleep(500);
                        continue;
                    }
                    if (dormido)
                    {
                        dormido = false;
                        if (pdhListo) N.PdhCollectQueryData(q);   // nueva muestra de referencia
                        Thread.Sleep(1000);
                        continue;
                    }

                    // NVML se inicia solo si hace falta para el uso de GPU
                    if (!nvmlIntentado && S.Mostrar[It.GPU]) { nvmlIntentado = true; nvmlOk = Nvml.Iniciar(); }

                    // ---- Uso de GPU ----
                    // NVIDIA: NVML (coincide con RTSS/Afterburner).
                    // AMD / Intel (o si NVML no está): contadores de Windows (PDH).
                    if (S.Mostrar[It.GPU])
                    {
                        if (nvmlOk && Nvml.LeerUso(out uint uso)) S.Valor[It.GPU] = (int)uso;
                        else
                        {
                            if (!pdhIntentado)
                            {
                                pdhIntentado = true;
                                if (N.PdhOpenQueryW(null, IntPtr.Zero, out q) == 0 &&
                                    N.PdhAddEnglishCounterW(q, "\\GPU Engine(*)\\Utilization Percentage", IntPtr.Zero, out c) == 0)
                                {
                                    N.PdhCollectQueryData(q);
                                    pdhListo = true;
                                }
                            }
                            S.Valor[It.GPU] = pdhListo ? Pdh.LeerGpu(q, c) : -1;
                        }
                    }
                    else S.Valor[It.GPU] = -1;

                    // ---- Temperatura de GPU ----
                    // Solo LibreHardwareMonitorLib (NVIDIA, AMD e Intel).
                    if (S.Mostrar[It.GPUTEMP])
                        S.Valor[It.GPUTEMP] = GpuTemp.Leer();
                    else
                    {
                        GpuTemp.Cerrar();     // libera el hardware si el usuario lo desmarca
                        S.Valor[It.GPUTEMP] = -1;
                    }
                }
                catch { /* un fallo puntual no debe tumbar el hilo */ }

                Thread.Sleep(Cfg.INTERVALO_DATOS_MS);
            }

            GpuTemp.Cerrar();
        }
    }

    // =====================================================================
    //  TEMPERATURA DE CPU (LibreHardwareMonitorLib)
    //  Hilo propio. Solo abre el hardware mientras "CPU (°C)" esté activado.
    // =====================================================================
    static class CpuTemp
    {
        static bool _iniciado;

        sealed class UpdateVisitor : IVisitor
        {
            public void VisitComputer(IComputer computer) => computer.Traverse(this);

            public void VisitHardware(IHardware hardware)
            {
                hardware.Update();
                foreach (IHardware sub in hardware.SubHardware)
                    sub.Accept(this);
            }

            public void VisitSensor(ISensor sensor) { }
            public void VisitParameter(IParameter parameter) { }
        }

        static readonly UpdateVisitor _visitor = new UpdateVisitor();

        public static void Iniciar()
        {
            if (_iniciado) return;
            _iniciado = true;
            new Thread(Run) { IsBackground = true, Name = "CPUTEMP" }.Start();
        }

        static void Maxima(IEnumerable<ISensor> sensores, ref double max)
        {
            foreach (ISensor s in sensores)
            {
                if (s.SensorType != SensorType.Temperature || !s.Value.HasValue) continue;
                if (s.Name.Contains("Distance", StringComparison.OrdinalIgnoreCase)) continue;
                if (s.Value.Value > max) max = s.Value.Value;
            }
        }

        static int Leer(Computer pc)
        {
            double max = -1;
            pc.Accept(_visitor);

            foreach (IHardware hw in pc.Hardware)
            {
                if (hw.HardwareType != HardwareType.Cpu) continue;

                Maxima(hw.Sensors, ref max);

                foreach (IHardware sub in hw.SubHardware)
                {
                    sub.Update();
                    Maxima(sub.Sensors, ref max);
                }
            }

            return max >= 0 ? (int)Math.Round(max) : -1;
        }

        static void CerrarSeguro(ref Computer pc)
        {
            if (pc == null) return;
            try { pc.Close(); } catch { }
            pc = null;
        }

        static void Run()
        {
            Computer pc = null;

            while (S.Salir == 0)
            {
                try
                {
                    if (S.Activo == 0)
                    {
                        Thread.Sleep(500);
                        continue;
                    }

                    if (S.Mostrar[It.CPUTEMP])
                    {
                        if (pc == null)
                        {
                            pc = new Computer { IsCpuEnabled = true };
                            pc.Open();
                            pc.Accept(_visitor);
                        }

                        int temp = Leer(pc);
                        S.Valor[It.CPUTEMP] = temp;
                        S.Estado[It.CPUTEMP] = temp >= 0 ? Est.OK : Est.NO_DISP;
                    }
                    else
                    {
                        CerrarSeguro(ref pc);
                        S.Valor[It.CPUTEMP] = -1;
                        S.Estado[It.CPUTEMP] = Est.NO_DISP;
                    }
                }
                catch
                {
                    CerrarSeguro(ref pc);
                    S.Estado[It.CPUTEMP] = Est.NO_DISP;
                    S.Valor[It.CPUTEMP] = -1;
                }

                Thread.Sleep(Math.Max(200, Cfg.INTERVALO_DATOS_MS));
            }

            CerrarSeguro(ref pc);
        }
    }
}