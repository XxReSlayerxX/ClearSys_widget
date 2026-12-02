// cpu_temp_lhm.cs - temperatura de CPU con LibreHardwareMonitorLib (usa PawnIO por dentro)
// Reemplaza a cpu_temp.cs: usa SOLO uno de los dos (ambos definen la clase CpuTemp).

using System;
using System.IO;
using System.Threading;
using LibreHardwareMonitor.Hardware;

namespace ClearSys_widget
{
    static class CpuTemp
    {
        static bool _iniciado;

        // Sensores de CPU en orden de preferencia (el primero que exista gana)
        static readonly string[] PREFERIDOS =
            { "CPU Package", "Core (Tctl/Tdie)", "Core (Tdie)", "Core (Tctl)", "Tctl/Tdie", "Core Max", "CPU Total" };

        // Registro: %APPDATA%\ClearSys_widget\cpu_temp.log
        static int _nLog;
        static void Log(string m)
        {
            try
            {
                if (_nLog++ > 60) return;
                string dir = string.IsNullOrEmpty(S.RutaIni) ? "." : Path.GetDirectoryName(S.RutaIni);
                File.AppendAllText(Path.Combine(dir, "cpu_temp.log"), DateTime.Now.ToString("HH:mm:ss ") + m + "\r\n");
            }
            catch { }
        }

        public static void Iniciar()
        {
            if (_iniciado) return;
            _iniciado = true;
            new Thread(Run) { IsBackground = true, Name = "CPUTEMP" }.Start();
        }

        static int Leer(Computer pc)
        {
            double maximo = -1;
            var pref = new double[PREFERIDOS.Length];
            for (int i = 0; i < pref.Length; i++) pref[i] = -1;

            foreach (var hw in pc.Hardware)
            {
                if (hw.HardwareType != HardwareType.Cpu) continue;
                hw.Update();
                foreach (var s in hw.Sensors)
                {
                    if (s.SensorType == SensorType.Temperature)
                        Log("Sensor: " + s.Name + " = " + (s.Value.HasValue ? s.Value.Value.ToString("0.0") : "sin valor") + " (" + hw.Name + ")");
                    if (s.SensorType != SensorType.Temperature || !s.Value.HasValue) continue;
                    string n = s.Name ?? "";
                    if (n.Contains("Distance")) continue;
                    double v = s.Value.Value;
                    if (v <= 0 || v >= 150) continue;
                    if (v > maximo) maximo = v;
                    for (int i = 0; i < PREFERIDOS.Length; i++)
                        if (pref[i] < 0 && n.Equals(PREFERIDOS[i], StringComparison.OrdinalIgnoreCase)) pref[i] = v;
                }
            }
            for (int i = 0; i < pref.Length; i++) if (pref[i] > 0) return (int)(pref[i] + 0.5);
            return maximo > 0 ? (int)(maximo + 0.5) : -1;
        }

        static void Run()
        {
            Computer pc = null;
            bool intentado = false;

            while (S.Salir == 0)
            {
                try
                {
                    if (S.Activo == 0) { Thread.Sleep(500); continue; }
                    if (!intentado && S.Mostrar[It.CPUTEMP])
                        Log("Inicio. Admin=" + S.EsAdministrador() + ", 64bits=" + Environment.Is64BitProcess);          // hibernado: no se mide

                    if (S.Mostrar[It.CPUTEMP])
                    {
                        if (!intentado)
                        {
                            intentado = true;
                            try
                            {
                                pc = new Computer { IsCpuEnabled = true };        // solo CPU: abre menos drivers
                                pc.Open();
                                S.Estado[It.CPUTEMP] = Est.OK;
                                int nCpu = 0; foreach (var h in pc.Hardware) if (h.HardwareType == HardwareType.Cpu) nCpu++;
                                Log("Computer abierto. CPUs detectadas: " + nCpu);
                            }
                            catch (Exception ex) { Log("Error al abrir: " + ex); pc = null; S.Estado[It.CPUTEMP] = Est.NO_DISP; }
                        }
                        S.Valor[It.CPUTEMP] = pc != null ? Leer(pc) : -1;
                    }
                    else
                    {
                        // Desmarcado: se cierra para liberar el driver
                        if (pc != null) { try { pc.Close(); } catch { } pc = null; }
                        intentado = false;
                        S.Valor[It.CPUTEMP] = -1;
                    }
                }
                catch (Exception ex) { Log("Error en el hilo: " + ex.Message); }

                Thread.Sleep(Cfg.INTERVALO_DATOS_MS);
            }
            if (pc != null) { try { pc.Close(); } catch { } }
        }
    }
}