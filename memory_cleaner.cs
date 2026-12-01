// Optimizar.cs - limpiador de temporales y liberación de RAM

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