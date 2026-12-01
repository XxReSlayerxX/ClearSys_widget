// Procesos.cs - medición de CPU y RAM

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
    //  PROCESOS: MEDICIÓN (CPU y RAM)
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
}