// =====================================================================
//  widget_draw.cs  -  DIBUJO DEL WIDGET
// =====================================================================
//  QUÉ HAY AQUÍ  (parte de la clase Ventana)
//    DibujarIcono ...... círculo con rayo (azul; ámbar mientras optimiza).
//    DibujarEngranaje .. engranaje de ajustes (más oscuro con candado cerrado).
//    DibujarCandado .... candado abierto (gris) o cerrado (ámbar).
//    DibujarFlecha ..... flecha que queda visible cuando el widget se oculta.
//    FormatearItem ..... convierte un dato en texto ("CPU 35%", "GPU 62°C")
//                        y decide su color (rojo si la temperatura es alta).
//    Dibujar ........... pinta todo el widget en memoria y lo copia a la
//                        pantalla de una vez, para evitar parpadeo.
//
//  QUÉ HACE
//    Solo dibuja; no decide nada. Lee el estado (S, Cfg y los campos de
//    la ventana) y lo convierte en píxeles. Se llama desde WM_PAINT
//    en widget_events.cs.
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

namespace ClearSys_widget
{
    static partial class Ventana
    {
        // =====================================================================
        //  DIBUJO DEL WIDGET
        // =====================================================================
        // Icono circular con rayo (posición/tamaño: Cfg.ICONO_X y Cfg.ICONO_TAM)
        static void DibujarIcono(IntPtr hdc, bool ocupado)
        {
            IntPtr bCirculo = W.CreateSolidBrush(ocupado ? Cfg.COLOR_ICONO_OCUPADO : Cfg.COLOR_ICONO);
            IntPtr sinBorde = W.GetStockObject(8);   // NULL_PEN
            IntPtr viejoB = W.SelectObject(hdc, bCirculo);
            IntPtr viejoP = W.SelectObject(hdc, sinBorde);

            int tam = Cfg.ICONO_TAM, top = (Cfg.ALTO - tam) / 2, left = Cfg.ICONO_X;
            W.Ellipse(hdc, left, top, left + tam + 1, top + tam + 1);

            // Puntos del rayo relativos al centro (diseñado para tam = 28; se escala solo)
            int[,] rel = { { 3, -12 }, { -6, 1 }, { -1, 1 }, { -4, 12 }, { 6, -3 }, { 1, -3 } };
            double escala = tam / 28.0;
            int cx = left + tam / 2, cy = top + tam / 2;
            var rayo = new POINT[6];
            for (int i = 0; i < 6; i++)
                rayo[i] = new POINT(cx + (int)(rel[i, 0] * escala), cy + (int)(rel[i, 1] * escala));
            IntPtr bRayo = W.CreateSolidBrush(Cfg.COLOR_RAYO);
            W.SelectObject(hdc, bRayo);
            W.Polygon(hdc, rayo, 6);

            W.SelectObject(hdc, viejoB);
            W.SelectObject(hdc, viejoP);
            W.DeleteObject(bCirculo);
            W.DeleteObject(bRayo);
        }

        // Engranaje (tamaño: Cfg.ENGRANAJE_TAM)
        static void DibujarEngranaje(IntPtr hdc)
        {
            const int dientes = 8;
            double cx = (_zonaEngranaje.Left + _zonaEngranaje.Right) / 2.0;
            double cy = (_zonaEngranaje.Top + _zonaEngranaje.Bottom) / 2.0;
            double Rr = Cfg.ENGRANAJE_TAM / 2.0;   // radio exterior (puntas de los dientes)
            double r = Rr * 0.72;                  // radio interior (cuerpo)
            double paso = 2.0 * Math.PI / dientes;

            var pts = new POINT[dientes * 4];
            for (int i = 0; i < dientes; i++)
            {
                double a = i * paso;
                double[] ang = { a - paso * 0.30, a - paso * 0.17, a + paso * 0.17, a + paso * 0.30 };
                double[] rad = { r, Rr, Rr, r };
                for (int k = 0; k < 4; k++)
                    pts[i * 4 + k] = new POINT((int)Math.Floor(cx + rad[k] * Math.Cos(ang[k]) + 0.5),
                                               (int)Math.Floor(cy + rad[k] * Math.Sin(ang[k]) + 0.5));
            }

            IntPtr bGear = W.CreateSolidBrush(_bloqueado ? Cfg.COLOR_TEXTO_APAGADO : Cfg.COLOR_ENGRANAJE);   // apagado con el candado cerrado
            IntPtr bHueco = W.CreateSolidBrush(Cfg.COLOR_FONDO);
            IntPtr sinBorde = W.GetStockObject(8);
            IntPtr viejoB = W.SelectObject(hdc, bGear);
            IntPtr viejoP = W.SelectObject(hdc, sinBorde);
            W.Polygon(hdc, pts, dientes * 4);

            W.SelectObject(hdc, bHueco);
            int hr = (int)(Rr * 0.32);             // radio del agujero central
            W.Ellipse(hdc, (int)cx - hr, (int)cy - hr, (int)cx + hr + 1, (int)cy + hr + 1);

            W.SelectObject(hdc, viejoB);
            W.SelectObject(hdc, viejoP);
            W.DeleteObject(bGear);
            W.DeleteObject(bHueco);
        }

        static POINT Pt(double x, double y) { return new POINT((int)Math.Floor(x + 0.5), (int)Math.Floor(y + 0.5)); }

        // Candado: dos formas (abierto = gris, cerrado = ámbar). Posición/tamaño: Cfg.CANDADO_TAM
        // Se dibuja como figura rellena y simétrica (argolla + cuerpo) para que no se deforme en tamaños pequeños.
        static void DibujarCandado(IntPtr hdc)
        {
            RECT z = _zonaCandado;
            int s = z.Right - z.Left;
            int color = _bloqueado ? Cfg.COLOR_CANDADO_CERRADO : Cfg.COLOR_CANDADO_ABIERTO;

            int cx = z.Left + s / 2;                                // columna central (todo se simetriza sobre ella)
            int medioCuerpo = (int)(s * 0.44);                      // medio ancho del cuerpo
            int cuerpoTop = z.Top + (int)Math.Round(s * 0.48);
            int cuerpoBajo = z.Top + s - 1;

            // Argolla: medio anillo grueso + dos patas, como un solo polígono
            int ro = (int)(s * 0.26);                               // radio exterior
            int grosor = Math.Max(2, (int)(s * 0.12));
            double Ro = ro + 0.5, Ri = Ro - grosor, xc = cx + 0.5;
            double yArco = (_bloqueado ? z.Top + 1 : z.Top) + Ro;   // abierto: la argolla sube un poco
            int pataIzq = cuerpoTop + 1;
            int pataDer = _bloqueado ? cuerpoTop + 1 : cuerpoTop - 3;   // abierto: la pata derecha queda en el aire

            const int PASOS = 12;
            var pts = new POINT[2 * (PASOS + 1) + 6];
            int n = 0;
            pts[n++] = Pt(xc - Ro, pataIzq);
            for (int k = 0; k <= PASOS; k++)
            {
                double a = Math.PI * (1.0 - (double)k / PASOS);
                pts[n++] = Pt(xc + Ro * Math.Cos(a), yArco - Ro * Math.Sin(a));
            }
            pts[n++] = Pt(xc + Ro, pataDer);
            pts[n++] = Pt(xc + Ri, pataDer);
            pts[n++] = Pt(xc + Ri, yArco);
            for (int k = 0; k <= PASOS; k++)
            {
                double a = Math.PI * ((double)k / PASOS);
                pts[n++] = Pt(xc + Ri * Math.Cos(a), yArco - Ri * Math.Sin(a));
            }
            pts[n++] = Pt(xc - Ri, yArco);
            pts[n++] = Pt(xc - Ri, pataIzq);

            IntPtr bCuerpo = W.CreateSolidBrush(color);
            IntPtr bOjo = W.CreateSolidBrush(Cfg.COLOR_FONDO);
            IntPtr sinBorde = W.GetStockObject(8);                  // NULL_PEN
            IntPtr viejoB = W.SelectObject(hdc, bCuerpo);
            IntPtr viejoP = W.SelectObject(hdc, sinBorde);

            W.Polygon(hdc, pts, n);                                 // argolla
            W.RoundRect(hdc, cx - medioCuerpo, cuerpoTop, cx + medioCuerpo + 1, cuerpoBajo + 1, 4, 4);   // cuerpo

            int oy = cuerpoTop + (cuerpoBajo - cuerpoTop) / 2;      // ranura de la cerradura
            RECT ranura = R(cx, oy - 1, cx + 1, oy + 3);
            W.FillRect(hdc, ref ranura, bOjo);

            W.SelectObject(hdc, viejoB);
            W.SelectObject(hdc, viejoP);
            W.DeleteObject(bCuerpo);
            W.DeleteObject(bOjo);
        }

        // Flecha que queda visible cuando el widget está oculto arriba
        static void DibujarFlecha(IntPtr hdc)
        {
            int w = Cfg.FLECHA_ANCHO, h = Cfg.FLECHA_ALTO;
            RECT r = R(0, 0, w, h);
            IntPtr fondo = W.CreateSolidBrush(Cfg.COLOR_FONDO);
            W.FillRect(hdc, ref r, fondo);
            W.DeleteObject(fondo);

            IntPtr brocha = W.CreateSolidBrush(Cfg.COLOR_TEXTO);
            IntPtr sinBorde = W.GetStockObject(8);
            IntPtr viejoB = W.SelectObject(hdc, brocha);
            IntPtr viejoP = W.SelectObject(hdc, sinBorde);
            int cx = w / 2, cy = h / 2;
            var triangulo = new[] { new POINT(cx - 6, cy - 3), new POINT(cx + 6, cy - 3), new POINT(cx, cy + 4) };
            W.Polygon(hdc, triangulo, 3);
            W.SelectObject(hdc, viejoB);
            W.SelectObject(hdc, viejoP);
            W.DeleteObject(brocha);
        }

        static string FormatearItem(int i, out int color)
        {
            int v = S.Valor[i];
            color = Cfg.COLOR_TEXTO;
            if (i == It.GPUTEMP || i == It.CPUTEMP)
            {
                if (v < 0) return It.Etiqueta[i] + " --\u00B0C";
                if (v >= Cfg.UMBRAL_TEMP_ALTA) color = Cfg.COLOR_TEMP_ALTA;   // rojo si pasa el umbral
                return It.Etiqueta[i] + " " + v + "\u00B0C";
            }
            if (i == It.FPS) return v < 0 ? "FPS --" : "FPS " + v;
            return v < 0 ? It.Etiqueta[i] + " --%" : It.Etiqueta[i] + " " + v + "%";
        }

        static void Dibujar(IntPtr hdcPantalla)
        {
            if (_oculto) { DibujarFlecha(hdcPantalla); return; }

            const uint DT_VCENTER = 4, DT_SINGLELINE = 0x20, DT_END_ELLIPSIS = 0x8000;
            const uint fmt = DT_VCENTER | DT_SINGLELINE | DT_END_ELLIPSIS;

            // Doble búfer: se dibuja en memoria y luego se copia, para evitar parpadeo
            IntPtr hdc = W.CreateCompatibleDC(hdcPantalla);
            IntPtr bmp = W.CreateCompatibleBitmap(hdcPantalla, _ancho, Cfg.ALTO);
            IntPtr bmpViejo = W.SelectObject(hdc, bmp);

            RECT r = R(0, 0, _ancho, Cfg.ALTO);
            IntPtr fondo = W.CreateSolidBrush(Cfg.COLOR_FONDO);
            W.FillRect(hdc, ref r, fondo);
            W.DeleteObject(fondo);

            DibujarIcono(hdc, _optimizando);
            DibujarEngranaje(hdc);
            DibujarCandado(hdc);

            W.SetBkMode(hdc, 1);
            W.SelectObject(hdc, _fuente);
            W.SetTextColor(hdc, Cfg.COLOR_TEXTO);
            int y0 = Cfg.TEXTO_AJUSTE_Y, y1 = Cfg.ALTO + Cfg.TEXTO_AJUSTE_Y;   // subir/bajar el texto: Cfg.TEXTO_AJUSTE_Y
            int xFin = _zonaCandado.Left - 8;

            if (_optimizando)
            {
                RECT t = R(Cfg.TEXTO_X_INICIO, y0, xFin, y1);
                W.DrawTextW(hdc, "Optimizando...", -1, ref t, fmt);
            }
            else if (Environment.TickCount64 < _mensajeHasta)
            {
                RECT t = R(Cfg.TEXTO_X_INICIO, y0, xFin, y1);
                W.DrawTextW(hdc, _mensaje, -1, ref t, fmt);
            }
            else
            {
                bool alguno = false;
                for (int i = 0; i < It.N; i++)
                {
                    if (!S.Mostrar[i]) continue;
                    alguno = true;
                    string texto = FormatearItem(i, out int color);
                    W.SetTextColor(hdc, color);
                    RECT t = R(_xItem[i], y0, _xItem[i] + _wItem[i] + Cfg.ESPACIO_ENTRE_ITEMS - 2, y1);
                    W.DrawTextW(hdc, texto, -1, ref t, fmt);
                }

            }

            W.BitBlt(hdcPantalla, 0, 0, _ancho, Cfg.ALTO, hdc, 0, 0, 0x00CC0020);
            W.SelectObject(hdc, bmpViejo);
            W.DeleteObject(bmp);
            W.DeleteDC(hdc);
        }
    }
}