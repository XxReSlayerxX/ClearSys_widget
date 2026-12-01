// Procesos.cs - medición de CPU y RAM + limpiador de temporales y RAM

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using System.Threading;

namespace ClearSys_widget
{
    // #####################################################################
    //  PROCESOS: MEDICIÓN (CPU y RAM) Y LIMPIADOR
    // #####################################################################

    // =====================================================================
    //  CPU y RAM locales
    // =====================================================================
    static class Locales
    {
        static ulong _antIdle, _antKernel, _antUser;

        public static void ReiniciarCpu() { _antIdle = 0; _antKernel = 0; _antUser = 0; }

        public static void Actualizar()
        {
            if (S.Mostrar[It.CPU])
            {
                if (N.GetSystemTimes(out ulong i, out ulong k, out ulong u))
                {
                    if (_antIdle != 0)
                    {
                        ulong dIdle = i - _antIdle;
                        ulong dTotal = (k - _antKernel) + (u - _antUser);
                        if (dTotal > 0)
                        {
                            double cpu = 100.0 * (double)(dTotal - dIdle) / (double)dTotal;
                            S.Valor[It.CPU] = (int)(cpu + 0.5);
                        }
                    }
                    _antIdle = i; _antKernel = k; _antUser = u;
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
    //  OPTIMIZACIÓN
    // =====================================================================
    static class Optimizar
    {
        static void BorrarContenido(string ruta, ref ulong bytes)
        {
            DirectoryInfo di;
            try { di = new DirectoryInfo(ruta); if (!di.Exists) return; } catch { return; }

            IEnumerable<FileSystemInfo> entradas;
            try { entradas = di.GetFileSystemInfos(); } catch { return; }

            foreach (var e in entradas)
            {
                try
                {
                    if ((e.Attributes & FileAttributes.Directory) != 0)
                    {
                        if ((e.Attributes & FileAttributes.ReparsePoint) != 0) continue;
                        BorrarContenido(e.FullName, ref bytes);
                        try { Directory.Delete(e.FullName, false); } catch { }
                    }
                    else
                    {
                        long tam = ((FileInfo)e).Length;
                        File.SetAttributes(e.FullName, FileAttributes.Normal);
                        File.Delete(e.FullName);
                        bytes += (ulong)tam;
                    }
                }
                catch { }
            }
        }

        static void LiberarRam()
        {
            const uint PROCESS_SET_QUOTA = 0x0100, PROCESS_QUERY_INFORMATION = 0x0400;
            foreach (var p in Process.GetProcesses())
            {
                try
                {
                    IntPtr h = N.OpenProcess(PROCESS_SET_QUOTA | PROCESS_QUERY_INFORMATION, false, (uint)p.Id);
                    if (h != IntPtr.Zero)
                    {
                        N.EmptyWorkingSet(h);
                        N.CloseHandle(h);
                    }
                }
                catch { }
                finally { p.Dispose(); }
            }
        }

        public static void Ejecutar(out ulong basura, out ulong ramLiberada)
        {
            ulong bytes = 0;
            try { BorrarContenido(Path.GetTempPath(), ref bytes); } catch { }
            try { BorrarContenido(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Temp"), ref bytes); } catch { }

            ulong antes = N.MemoriaActual().ullAvailPhys;
            LiberarRam();
            Thread.Sleep(500);
            ulong despues = N.MemoriaActual().ullAvailPhys;

            basura = bytes;
            ramLiberada = (despues > antes) ? (despues - antes) : 0;
        }
    }
}
