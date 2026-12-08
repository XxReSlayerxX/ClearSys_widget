// =====================================================================
//  widget_draw.cs  -  DIBUJO DEL WIDGET
// =====================================================================
//  QUÉ HAY AQUÍ  (parte de la clase Ventana)
//    DibujarIcono ...... círculo con rayo (azul; ámbar mientras optimiza).
//    DibujarEngranaje .. engranaje de ajustes (más apagado con candado cerrado).
//    DibujarCandado .... candado abierto o cerrado (siempre del color de iconos elegido).
//    DibujarFlecha ..... flecha que queda visible cuando el widget se oculta.
//    FormatearItem ..... convierte un dato en texto ("CPU 35%", "GPU 62°C")
//                        y decide su color (rojo si la temperatura es alta).
//    Dibujar ........... pinta todo el widget en memoria y lo envía a la
//                        pantalla con transparencia por píxel (clase Capa, al
//                        final): una transparencia para el fondo/contorno y otra
//                        para el texto y los iconos.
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
        // Iconos: con "Ocultar iconos" solo se dibujan si el ratón está cerca (bit en _iconosCerca, lo actualiza TickRaton)
        const int IC_OPT = 1, IC_ENG = 2, IC_CAN = 4;
        static int _iconosCerca;

        static bool VerIcono(int bit)
        {
            if (!Tema.OcultarIconos) return true;
            if (bit == IC_OPT && _optimizando) return true;              // optimizando: el icono ámbar se queda visible
            if (bit == IC_ENG && _hAjustes != IntPtr.Zero) return true;  // con Ajustes abiertos se ve el engranaje
            return (_iconosCerca & bit) != 0;
        }

        // true mientras se dibuja la máscara del contorno: todo en blanco y sin huecos (rayo, agujero del engranaje, ranura del candado)
        static bool _modoMascara;

        const int BLANCO = 0xFFFFFF;

        // Puntos del rayo (diseñado para tam = 28; se escala solo)
        static POINT[] PuntosRayo()
        {
            int tam = Tema.IconoTam, top = (Tema.Alto - tam) / 2, left = Tema.IconoX;
            int[,] rel = { { 3, -12 }, { -6, 1 }, { -1, 1 }, { -4, 12 }, { 6, -3 }, { 1, -3 } };
            double escala = tam / 28.0;
            int cx = left + tam / 2, cy = top + tam / 2;
            var rayo = new POINT[6];
            for (int i = 0; i < 6; i++)
                rayo[i] = new POINT(cx + (int)(rel[i, 0] * escala), cy + (int)(rel[i, 1] * escala));
            return rayo;
        }

        // Icono circular con rayo (posición/tamaño: Cfg.ICONO_X y Cfg.ICONO_TAM)
        static void DibujarIcono(IntPtr hdc, bool ocupado)
        {
            IntPtr bCirculo = W.CreateSolidBrush(_modoMascara ? BLANCO : (ocupado ? Cfg.COLOR_ICONO_OCUPADO : Tema.ColorIconos));
            IntPtr sinBorde = W.GetStockObject(8);   // NULL_PEN
            IntPtr viejoB = W.SelectObject(hdc, bCirculo);
            IntPtr viejoP = W.SelectObject(hdc, sinBorde);

            int tam = Tema.IconoTam, top = (Tema.Alto - tam) / 2, left = Tema.IconoX;
            W.Ellipse(hdc, left, top, left + tam + 1, top + tam + 1);

            IntPtr bRayo = IntPtr.Zero;
            if (!_modoMascara)
            {
                bRayo = W.CreateSolidBrush(Cfg.COLOR_RAYO);
                W.SelectObject(hdc, bRayo);
                W.Polygon(hdc, PuntosRayo(), 6);
            }

            W.SelectObject(hdc, viejoB);
            W.SelectObject(hdc, viejoP);
            W.DeleteObject(bCirculo);
            if (bRayo != IntPtr.Zero) W.DeleteObject(bRayo);
        }

        // Máscara del rayo (en blanco): Capa lo rellena de negro sólido, para que no se vea el texto ni el escritorio a través de él
        static void DibujarRayoMascara(IntPtr hdc)
        {
            if (_oculto || !VerIcono(IC_OPT)) return;
            IntPtr b = W.CreateSolidBrush(BLANCO);
            IntPtr sinBorde = W.GetStockObject(8);
            IntPtr viejoB = W.SelectObject(hdc, b);
            IntPtr viejoP = W.SelectObject(hdc, sinBorde);
            W.Polygon(hdc, PuntosRayo(), 6);
            W.SelectObject(hdc, viejoB);
            W.SelectObject(hdc, viejoP);
            W.DeleteObject(b);
        }

        // Engranaje (tamaño: Cfg.ENGRANAJE_TAM)
        static void DibujarEngranaje(IntPtr hdc)
        {
            const int dientes = 8;
            double cx = (_zonaEngranaje.Left + _zonaEngranaje.Right) / 2.0;
            double cy = (_zonaEngranaje.Top + _zonaEngranaje.Bottom) / 2.0;
            double Rr = Tema.EngranajeTam / 2.0;   // radio exterior (puntas de los dientes)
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

            IntPtr bGear = W.CreateSolidBrush(_modoMascara ? BLANCO : _bloqueado ? Tema.Mezclar(Tema.ColorIconos, Cfg.COLOR_FONDO, 55) : Tema.ColorIconos);   // apagado con el candado cerrado
            IntPtr bHueco = W.CreateSolidBrush(Cfg.COLOR_FONDO);
            IntPtr sinBorde = W.GetStockObject(8);
            IntPtr viejoB = W.SelectObject(hdc, bGear);
            IntPtr viejoP = W.SelectObject(hdc, sinBorde);
            W.Polygon(hdc, pts, dientes * 4);

            if (!_modoMascara)
            {
                W.SelectObject(hdc, bHueco);
                int hr = (int)(Rr * 0.32);             // radio del agujero central
                W.Ellipse(hdc, (int)cx - hr, (int)cy - hr, (int)cx + hr + 1, (int)cy + hr + 1);
            }

            W.SelectObject(hdc, viejoB);
            W.SelectObject(hdc, viejoP);
            W.DeleteObject(bGear);
            W.DeleteObject(bHueco);
        }

        static POINT Pt(double x, double y) { return new POINT((int)Math.Floor(x + 0.5), (int)Math.Floor(y + 0.5)); }

        // Candado: dos formas (abierto / cerrado), siempre del color de iconos que eligió el usuario. Posición/tamaño: Cfg.CANDADO_TAM
        // Se dibuja como figura rellena y simétrica (argolla + cuerpo) para que no se deforme en tamaños pequeños.
        static void DibujarCandado(IntPtr hdc)
        {
            RECT z = _zonaCandado;
            int s = z.Right - z.Left;
            int color = _modoMascara ? BLANCO : Tema.ColorIconos;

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
            W.RoundRect(hdc, cx - medioCuerpo, cuerpoTop, cx + medioCuerpo + 1, cuerpoBajo + 1, Tema.Px(4), Tema.Px(4));   // cuerpo

            int oy = cuerpoTop + (cuerpoBajo - cuerpoTop) / 2;      // ranura de la cerradura
            RECT ranura = R(cx, oy - 1, cx + 1, oy + 3);
            if (!_modoMascara) W.FillRect(hdc, ref ranura, bOjo);

            W.SelectObject(hdc, viejoB);
            W.SelectObject(hdc, viejoP);
            W.DeleteObject(bCuerpo);
            W.DeleteObject(bOjo);
        }

        // Flecha que queda visible cuando el widget está oculto arriba
        static void DibujarFlecha(IntPtr hdc)
        {
            int w = Tema.FlechaAncho, h = Tema.FlechaAlto;
            if (!_modoMascara)
            {
                RECT r = R(0, 0, w, h);
                IntPtr fondo = W.CreateSolidBrush(Cfg.COLOR_FONDO);
                W.FillRect(hdc, ref r, fondo);
                W.DeleteObject(fondo);
            }

            IntPtr brocha = W.CreateSolidBrush(_modoMascara ? BLANCO : Tema.ColorIconos);
            IntPtr sinBorde = W.GetStockObject(8);
            IntPtr viejoB = W.SelectObject(hdc, brocha);
            IntPtr viejoP = W.SelectObject(hdc, sinBorde);
            int cx = w / 2, cy = h / 2;
            int t6 = Tema.Px(6), t3 = Tema.Px(3), t4 = Tema.Px(4);   // la flecha crece con la escala de pantalla
            var triangulo = new[] { new POINT(cx - t6, cy - t3), new POINT(cx + t6, cy - t3), new POINT(cx, cy + t4) };
            W.Polygon(hdc, triangulo, 3);
            W.SelectObject(hdc, viejoB);
            W.SelectObject(hdc, viejoP);
            W.DeleteObject(brocha);
        }

        static string FormatearItem(int i, out int color)
        {
            int v = S.Valor[i];
            color = Tema.ColorTexto;
            if (i == It.GPUTEMP || i == It.CPUTEMP)
            {
                if (v < 0) return It.Etiqueta[i] + " --\u00B0C";
                if (v >= Cfg.UMBRAL_TEMP_ALTA) color = Cfg.COLOR_TEMP_ALTA;   // rojo si pasa el umbral
                return It.Etiqueta[i] + " " + v + "\u00B0C";
            }
            if (i == It.FPS) return v < 0 ? "FPS --" : "FPS " + v;
            return v < 0 ? It.Etiqueta[i] + " --%" : It.Etiqueta[i] + " " + v + "%";
        }

        // Opacidad 0..255 a partir de un porcentaje de transparencia (0 % = opaco)
        static int Opacidad(int pctTransparencia)
        {
            if (pctTransparencia < 0) pctTransparencia = 0;
            if (pctTransparencia > 100) pctTransparencia = 100;
            return 255 * (100 - pctTransparencia) / 100;
        }

        // Pinta el widget (o la flecha si está oculto) y lo envía a la pantalla con transparencia por píxel:
        //   fondo / contorno ........ S.TranspPct
        //   texto e iconos .......... Tema.TranspTexto
        static void Dibujar(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero) return;
            // Mínimo 1/255 (invisible a simple vista): con alfa 0 Windows deja pasar los clics a través de la ventana,
            // y al 100 % de transparencia ya no se podría arrastrar el widget ni acercar el ratón al candado/engranaje.
            int aFondo = Math.Max(1, Opacidad(S.TranspPct));
            int aContenido = Opacidad(Tema.TranspTexto);

            int aContorno = aContenido * Cfg.CONTORNO_FUERZA / 100;

            if (_oculto)
                Capa.Presentar(hwnd, Tema.FlechaAncho, Tema.FlechaAlto, Cfg.COLOR_FONDO, aFondo, aContenido, DibujarFlecha,
                               Tema.ContornoTexto > 0 ? (Action<IntPtr>)DibujarContornoMascara : null, Cfg.COLOR_CONTORNO_TEXTO, aContorno, null);
            else
                Capa.Presentar(hwnd, _ancho, Tema.Alto, Cfg.COLOR_FONDO, aFondo, aContenido, DibujarContenido,
                               Tema.ContornoTexto > 0 ? (Action<IntPtr>)DibujarContornoMascara : null, Cfg.COLOR_CONTORNO_TEXTO, aContorno,
                               DibujarRayoMascara);
        }

        // Recorre los textos que se ven ahora (datos, "Optimizando..." o mensaje) con su rectángulo y color
        static void RecorrerTextos(Action<string, RECT, int> f)
        {
            int y0 = Tema.TextoAjusteY, y1 = Tema.Alto + Tema.TextoAjusteY;   // subir/bajar el texto: Cfg.TEXTO_AJUSTE_Y
            int xFin = _zonaCandado.Left - 8;

            if (_optimizando)
                f("Optimizando...", R(Tema.TextoXInicio, y0, xFin, y1), Tema.ColorTexto);
            else if (Environment.TickCount64 < _mensajeHasta)
                f(_mensaje, R(Tema.TextoXInicio, y0, xFin, y1), Tema.ColorTexto);
            else
            {
                for (int i = 0; i < It.N; i++)
                {
                    if (!ItemActivo(i)) continue;
                    string texto = FormatearItem(i, out int color);
                    f(texto, R(_xItem[i], y0, _xItem[i] + _wItem[i] + Tema.EspacioItems - 2, y1), color);
                }
            }
        }

        const uint FMT_TEXTO = 4 | 0x20 | 0x8000;   // DT_VCENTER | DT_SINGLELINE | DT_END_ELLIPSIS

        // Texto e iconos del widget (el fondo ya viene pintado por Capa)
        static void DibujarContenido(IntPtr hdc)
        {
            if (VerIcono(IC_OPT)) DibujarIcono(hdc, _optimizando);
            if (VerIcono(IC_ENG)) DibujarEngranaje(hdc);
            if (VerIcono(IC_CAN)) DibujarCandado(hdc);

            W.SetBkMode(hdc, 1);
            W.SelectObject(hdc, _fuente);
            RecorrerTextos((texto, t, color) =>
            {
                W.SetTextColor(hdc, color);
                W.DrawTextW(hdc, texto, -1, ref t, FMT_TEXTO);
            });
        }

        [DllImport("gdi32.dll")]
        static extern bool SetViewportOrgEx(IntPtr hdc, int x, int y, IntPtr lpPoint);

        // Máscara del contorno: textos e iconos en blanco sobre negro, desplazados en cruz (izquierda, derecha, arriba, abajo).
        // Capa la convierte en el contorno (color Cfg.COLOR_CONTORNO_TEXTO). Grosor: Cfg.CONTORNO_TEXTO.
        static void DibujarContornoMascara(IntPtr hdc)
        {
            int g = Tema.ContornoTexto;
            if (g <= 0) return;
            int[,] desp = { { -1, 0 }, { 1, 0 }, { 0, -1 }, { 0, 1 } };

            _modoMascara = true;
            try
            {
                for (int k = 0; k < 4; k++)
                {
                    SetViewportOrgEx(hdc, desp[k, 0] * g, desp[k, 1] * g, IntPtr.Zero);   // desplaza todo lo que se dibuje
                    if (_oculto) { DibujarFlecha(hdc); continue; }

                    if (VerIcono(IC_OPT)) DibujarIcono(hdc, _optimizando);
                    if (VerIcono(IC_ENG)) DibujarEngranaje(hdc);
                    if (VerIcono(IC_CAN)) DibujarCandado(hdc);

                    W.SetBkMode(hdc, 1);
                    W.SelectObject(hdc, _fuente);
                    W.SetTextColor(hdc, BLANCO);
                    RecorrerTextos((texto, t, color) => W.DrawTextW(hdc, texto, -1, ref t, FMT_TEXTO));
                }
            }
            finally
            {
                SetViewportOrgEx(hdc, 0, 0, IntPtr.Zero);
                _modoMascara = false;
            }
        }
    }

    // #####################################################################
    //  CAPA: dibujo con transparencia por píxel (UpdateLayeredWindow)
    //  Dibuja con GDI en un bitmap de 32 bits y después le pone el canal alfa:
    //    - los píxeles del color de fondo reciben la opacidad del fondo/contorno,
    //    - el resto (texto e iconos) recibe la opacidad de texto e iconos.
    //  Los bordes suavizados del texto reciben una opacidad intermedia.
    // #####################################################################
    static class Capa
    {
        [StructLayout(LayoutKind.Sequential)]
        struct BITMAPINFOHEADER
        {
            public uint biSize;
            public int biWidth, biHeight;
            public ushort biPlanes, biBitCount;
            public uint biCompression, biSizeImage;
            public int biXPelsPerMeter, biYPelsPerMeter;
            public uint biClrUsed, biClrImportant;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct BITMAPINFO { public BITMAPINFOHEADER bmiHeader; public uint bmiColors; }

        [StructLayout(LayoutKind.Sequential)]
        struct BLENDFUNCTION { public byte BlendOp, BlendFlags, SourceConstantAlpha, AlphaFormat; }

        [StructLayout(LayoutKind.Sequential)] struct PT { public int x, y; }
        [StructLayout(LayoutKind.Sequential)] struct SZ { public int cx, cy; }

        [DllImport("gdi32.dll")]
        static extern IntPtr CreateDIBSection(IntPtr hdc, ref BITMAPINFO pbmi, uint usage, out IntPtr bits, IntPtr section, uint offset);

        [DllImport("gdi32.dll")]
        static extern bool GdiFlush();

        [DllImport("user32.dll", SetLastError = true)]
        static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr hdcDst, IntPtr pptDst, ref SZ psize,
                                               IntPtr hdcSrc, ref PT pptSrc, uint crKey, ref BLENDFUNCTION pblend, uint dwFlags);

        // Distancia de color (0..64) a partir de la cual un píxel cuenta como "contenido" al 100 %
        const int RANGO_BORDE = 64;

        // Dibuja una máscara (blanco sobre negro) y devuelve su cobertura 0..255 por píxel
        static int[] Mascara(IntPtr hdc, IntPtr bits, int w, int h, Action<IntPtr> pintar)
        {
            RECT todo = new RECT { Left = 0, Top = 0, Right = w, Bottom = h };
            IntPtr negro = W.CreateSolidBrush(0);
            W.FillRect(hdc, ref todo, negro);
            W.DeleteObject(negro);
            pintar(hdc);
            GdiFlush();

            int[] m = new int[w * h];
            Marshal.Copy(bits, m, 0, m.Length);
            for (int i = 0; i < m.Length; i++) m[i] &= 255;
            return m;
        }

        // pintarContorno (opcional): máscara del contorno; se coloca DETRÁS de lo dibujado, con color colorContorno y opacidad alfaContorno (0..255).
        // pintarNegro (opcional): máscara de zonas que deben quedar en negro sólido (con la opacidad del contenido), p. ej. el rayo del icono.
        public static void Presentar(IntPtr hwnd, int w, int h, int colorFondo, int alfaFondo, int alfaContenido, Action<IntPtr> pintar,
                                     Action<IntPtr> pintarContorno, int colorContorno, int alfaContorno, Action<IntPtr> pintarNegro)
        {
            if (hwnd == IntPtr.Zero || w <= 0 || h <= 0) return;

            IntPtr pantalla = W.GetDC(IntPtr.Zero);
            IntPtr hdc = W.CreateCompatibleDC(pantalla);

            var bi = new BITMAPINFO();
            bi.bmiHeader.biSize = (uint)Marshal.SizeOf<BITMAPINFOHEADER>();
            bi.bmiHeader.biWidth = w;
            bi.bmiHeader.biHeight = -h;            // negativo = filas de arriba hacia abajo
            bi.bmiHeader.biPlanes = 1;
            bi.bmiHeader.biBitCount = 32;
            bi.bmiHeader.biCompression = 0;        // BI_RGB

            IntPtr bits;
            IntPtr bmp = CreateDIBSection(pantalla, ref bi, 0, out bits, IntPtr.Zero, 0);
            if (bmp == IntPtr.Zero || bits == IntPtr.Zero)
            {
                W.DeleteDC(hdc);
                W.ReleaseDC(IntPtr.Zero, pantalla);
                return;
            }

            IntPtr viejo = W.SelectObject(hdc, bmp);
            try
            {
                // 1) Fondo + contenido con GDI
                RECT todo = new RECT { Left = 0, Top = 0, Right = w, Bottom = h };
                IntPtr fondo = W.CreateSolidBrush(colorFondo);
                W.FillRect(hdc, ref todo, fondo);
                W.DeleteObject(fondo);

                pintar(hdc);
                GdiFlush();

                // 2) Canal alfa por píxel (premultiplicado, como pide UpdateLayeredWindow)
                int n = w * h;
                int[] px = new int[n];
                Marshal.Copy(bits, px, 0, n);

                int fr = colorFondo & 255, fg = (colorFondo >> 8) & 255, fb = (colorFondo >> 16) & 255;

                for (int i = 0; i < n; i++)
                {
                    uint p = (uint)px[i];
                    int r = (int)((p >> 16) & 255), g = (int)((p >> 8) & 255), b = (int)(p & 255);

                    int d = Math.Max(Math.Abs(r - fr), Math.Max(Math.Abs(g - fg), Math.Abs(b - fb)));
                    int a = alfaFondo;
                    if (d > 0)
                    {
                        int t = Math.Min(d, RANGO_BORDE);
                        a = alfaFondo + (alfaContenido - alfaFondo) * t / RANGO_BORDE;
                    }

                    r = r * a / 255; g = g * a / 255; b = b * a / 255;
                    px[i] = unchecked((a << 24) | (r << 16) | (g << 8) | b);
                }

                // 2b) Contorno: máscara aparte, colocada DETRÁS de lo ya dibujado (negro real, no depende del fondo)
                if (pintarContorno != null && alfaContorno > 0)
                {
                    int[] mask = Mascara(hdc, bits, w, h, pintarContorno);
                    int cr = colorContorno & 255, cg = (colorContorno >> 8) & 255, cb = (colorContorno >> 16) & 255;

                    for (int i = 0; i < n; i++)
                    {
                        int ao = alfaContorno * mask[i] / 255;       // opacidad del contorno en este píxel
                        if (ao == 0) continue;

                        uint p = (uint)px[i];
                        int a = (int)(p >> 24), r = (int)((p >> 16) & 255), g = (int)((p >> 8) & 255), b = (int)(p & 255);

                        int libre = ao * (255 - a) / 255;            // parte del píxel que el contorno aporta por detrás
                        a += libre;
                        r += cr * libre / 255; g += cg * libre / 255; b += cb * libre / 255;
                        px[i] = unchecked((a << 24) | (r << 16) | (g << 8) | b);
                    }
                }

                // 2c) Zonas de negro sólido (rayo): negro con la opacidad del contenido, por encima de todo
                if (pintarNegro != null)
                {
                    int[] mask = Mascara(hdc, bits, w, h, pintarNegro);
                    for (int i = 0; i < n; i++)
                    {
                        int m = mask[i];
                        if (m == 0) continue;

                        uint p = (uint)px[i];
                        int a = (int)(p >> 24), r = (int)((p >> 16) & 255), g = (int)((p >> 8) & 255), b = (int)(p & 255);

                        a = (a * (255 - m) + alfaContenido * m) / 255;
                        r = r * (255 - m) / 255; g = g * (255 - m) / 255; b = b * (255 - m) / 255;
                        px[i] = unchecked((a << 24) | (r << 16) | (g << 8) | b);
                    }
                }
                Marshal.Copy(px, 0, bits, n);

                // 3) Enviar a la ventana
                var tam = new SZ { cx = w, cy = h };
                var origen = new PT { x = 0, y = 0 };
                var mezcla = new BLENDFUNCTION { BlendOp = 0, BlendFlags = 0, SourceConstantAlpha = 255, AlphaFormat = 1 };   // AC_SRC_OVER + AC_SRC_ALPHA
                UpdateLayeredWindow(hwnd, pantalla, IntPtr.Zero, ref tam, hdc, ref origen, 0, ref mezcla, 2);                  // ULW_ALPHA
            }
            finally
            {
                W.SelectObject(hdc, viejo);
                W.DeleteObject(bmp);
                W.DeleteDC(hdc);
                W.ReleaseDC(IntPtr.Zero, pantalla);
            }
        }
    }
}