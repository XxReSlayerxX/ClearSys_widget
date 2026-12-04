// =====================================================================
//  widget_config.cs  -  CONFIGURACIÓN DEL INTERFAZ Y VENTANA DE AJUSTES
// =====================================================================
//  QUÉ HAY AQUÍ
//    Cfg ............ medidas, colores y tiempos del widget principal.
//    AjCfg .......... medidas y colores de la ventana de ajustes.
//    Ventana (parte) . la ventana de ajustes completa: posiciones, dibujo
//                      de interruptores y barras, clics y su WndProc.
//
//  QUÉ HACE
//    Es el único sitio donde se cambia el aspecto "a mano": tamaño, colores,
//    redondeo, tiempos de ocultar, etc. Debajo de las clases de configuración
//    está el código que abre, dibuja y atiende la ventana de ajustes
//    (mostrar/ocultar datos, "Mantener encima", transparencia).
//
//  RELACIÓN CON OTROS ARCHIVOS
//    Cfg la usan todos los archivos del widget.
//    It y S (datos y estado) vienen de main.cs.
//    Las posiciones Y_* dependen unas de otras: se dejan juntas en este archivo.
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
    // #####################################################################
    //  CONFIGURACIÓN DEL INTERFAZ  (todas las medidas, colores y tiempos)
    //  Aquí cambias el aspecto: widget (Cfg) y ventana de ajustes (AjCfg).
    //  Medidas en píxeles.
    // #####################################################################

    // =====================================================================
    //  WIDGET PRINCIPAL (píxeles)
    // =====================================================================
    static class Cfg
    {
        public const int ANCHO_MINIMO = 290;
        public const int ALTO = 20;
        public const int RADIO_ESQUINAS = 44;

        public const int TRANSPARENCIA_INICIAL = 33;
        public const int TRANSPARENCIA_MAXIMA = 80;

        public const int MARGEN_PANTALLA_DERECHA = 20;
        public const int MARGEN_PANTALLA_ARRIBA = 20;

        public const int ICONO_X = 10;
        public const int ICONO_TAM = 20;

        public const int ENGRANAJE_TAM = 17;
        public const int ENGRANAJE_MARGEN_DERECHO = 12;

        // ---- Candado (va a la izquierda del engranaje) ----
        public const int CANDADO_TAM = 17;               // tamaño del candado (cuadrado)
        public const int ESPACIO_ENTRE_BOTONES = 8;      // espacio entre el candado y el engranaje

        // ---- Ocultar arriba (queda solo una flecha) ----
        public const int OCULTAR_DISTANCIA_BORDE = 12;   // si el widget queda a menos de estos píxeles del borde superior, se oculta solo
        public const int OCULTAR_RETARDO_MS = 200;       // tiempo con el ratón fuera del widget antes de ocultarse
        public const int FLECHA_ANCHO = 40;              // tamaño de la flecha cuando está oculto
        public const int FLECHA_ALTO = 10;
        public const int FLECHA_ZONA_EXTRA = 0;          // margen alrededor de la flecha que cuenta como "acercar el ratón"
        public const int INTERVALO_RATON_MS = 50;        // cada cuánto se mira el ratón (candado y flecha)

        public const int TEXTO_X_INICIO = 54;
        public const int ESPACIO_ENTRE_ITEMS = 16;
        public const int ESPACIO_ANTES_ENGRANAJE = 12;
        public const int TEXTO_AJUSTE_Y = 0;

        public const string FUENTE_NOMBRE = "Segoe UI Semibold";
        public const int FUENTE_TAM = 16;

        public static readonly int COLOR_FONDO = Rgb(0, 0, 0);
        public static readonly int COLOR_TEXTO = Rgb(255, 255, 255);
        public static readonly int COLOR_TEXTO_APAGADO = Rgb(150, 150, 150);
        public static readonly int COLOR_TEMP_ALTA = Rgb(255, 90, 90);
        public static readonly int COLOR_ICONO = Rgb(80, 170, 255);
        public static readonly int COLOR_ICONO_OCUPADO = Rgb(255, 180, 60);
        public static readonly int COLOR_RAYO = Rgb(0, 0, 0);
        public static readonly int COLOR_ENGRANAJE = Rgb(200, 200, 200);
        public static readonly int COLOR_CANDADO_ABIERTO = Rgb(200, 200, 200);
        public static readonly int COLOR_CANDADO_CERRADO = Rgb(255, 180, 60);

        public const int UMBRAL_TEMP_ALTA = 80;
        public const int INTERVALO_DATOS_MS = 1000;
        public const int MENSAJE_DURACION_MS = 5000;
        public const bool ENCIMA_INICIAL = true;
        public const int TECLA_WIN_SEGUNDOS = 8;

        public static int Rgb(int r, int g, int b) { return r | (g << 8) | (b << 16); }
    }

    // =====================================================================
    //  VENTANA DE AJUSTES (píxeles)
    //  >>> AQUÍ ajustas a mano el tamaño/aspecto de la ventana de ajustes <<<
    //  (el tamaño del widget principal está en la clase Cfg, justo arriba)
    // =====================================================================
    static class AjCfg
    {
        // ---- Ventana ----
        public const int ANCHO = 350;            // ancho total de la ventana de ajustes
        public const int ALTO_EXTRA = 0;         // píxeles extra (o negativos) al ALTO total de la ventana de ajustes
        public const int REDONDEO = 28;          // redondeo de esquinas (diámetro de la curva; más alto = más redondo)
        public const int MARGEN = 18;            // margen interior izquierdo/derecho

        // ---- Título "Ajustes" ----
        public const int TITULO_Y = 14;          // distancia desde arriba hasta el título
        public const int TITULO_ALTO = 30;       // alto de la zona del título (también es zona para arrastrar la ventana)

        // ---- Lista de interruptores ----
        public const int LISTA_Y = 54;           // dónde empieza la primera fila (desde arriba)
        public const int FILA_ALTO = 30;         // alto de cada fila (texto + interruptor)
        public const int SWITCH_ANCHO = 38;      // ancho del interruptor
        public const int SWITCH_ALTO = 20;       // alto del interruptor
        public const int SWITCH_MARGEN_TEXTO = 10; // espacio entre el texto y el interruptor

        // ---- Texto explicativo bajo "Mantener encima" ----
        public const int DESC_ALTO = 50;         // alto reservado para ese texto (3 líneas aprox.)

        // ---- Barra de transparencia ----
        public const int SLIDER_PISTA_ALTO = 6;  // grosor de la barra
        public const int SLIDER_BOLA = 18;       // diámetro de la bolita
        public const int SLIDER_ZONA_ALTO = 24;  // alto de la zona donde se puede hacer clic para mover la barra

        // ---- Zona de mensajes de estado (avisos) ----
        public const int ESTADO_ALTO = 0;       // alto reservado para los avisos (se recorta si es más largo)

        // ---- Fuentes (px de altura de carácter) ----
        public const int FUENTE_TITULO = 20;
        public const int FUENTE_TEXTO = 15;
        public const int FUENTE_PEQ = 12;

        // ---- Colores propios de la ventana de ajustes (los demás se reutilizan de Cfg) ----
        public static readonly int COLOR_BORDE = Cfg.Rgb(55, 55, 55);        // línea fina alrededor de la ventana
        public static readonly int COLOR_SWITCH_OFF = Cfg.Rgb(70, 70, 70);   // interruptor apagado
        public static readonly int COLOR_PISTA = Cfg.Rgb(60, 60, 60);        // barra de transparencia (parte vacía)
    }

    static partial class Ventana
    {
        // ---------- Posiciones verticales de la ventana de ajustes (calculadas desde AjCfg) ----------
        static readonly int Y_ENCIMA = AjCfg.LISTA_Y + It.N * AjCfg.FILA_ALTO + 8;     // fila "Mantener encima"
        static readonly int Y_DESC = Y_ENCIMA + AjCfg.FILA_ALTO + 2;                   // texto explicativo
        static readonly int Y_TRANSP = Y_DESC + AjCfg.DESC_ALTO + 8;                   // etiqueta "Transparencia: x%"
        static readonly int Y_SLIDER = Y_TRANSP + 24;                                  // zona de la barra
        static readonly int Y_ESTADO = Y_SLIDER + AjCfg.SLIDER_ZONA_ALTO + 8;          // avisos
        static readonly int ALTO_AJUSTES = Y_ESTADO + AjCfg.ESTADO_ALTO + AjCfg.MARGEN + AjCfg.ALTO_EXTRA; // alto total

        // estado de la ventana de ajustes
        static bool _arrastrando;     // arrastrando la barra de transparencia
        static long _cerradoEn;       // cuándo se cerró (evita reabrir en el mismo clic)

        // =====================================================================
        //  VENTANA DE AJUSTES (dibujada a mano, con el mismo estilo del widget)
        //  Medidas: clase AjCfg (arriba). Colores base: clase Cfg (arriba).
        // =====================================================================

        // ---------- zonas de clic ----------
        static RECT RectFila(int i)
        {
            return R(AjCfg.MARGEN, AjCfg.LISTA_Y + i * AjCfg.FILA_ALTO, AjCfg.ANCHO - AjCfg.MARGEN, AjCfg.LISTA_Y + (i + 1) * AjCfg.FILA_ALTO);
        }
        static RECT RectEncima() { return R(AjCfg.MARGEN, Y_ENCIMA, AjCfg.ANCHO - AjCfg.MARGEN, Y_ENCIMA + AjCfg.FILA_ALTO); }
        static RECT RectSlider()
        {
            int m = AjCfg.SLIDER_BOLA / 2;
            return R(AjCfg.MARGEN - m, Y_SLIDER, AjCfg.ANCHO - AjCfg.MARGEN + m, Y_SLIDER + AjCfg.SLIDER_ZONA_ALTO);
        }
        static bool EnZonaClic(int x, int y)
        {
            for (int i = 0; i < It.N; i++) if (En(RectFila(i), x, y)) return true;
            return En(RectEncima(), x, y) || En(RectSlider(), x, y);
        }

        // ---------- dibujo de piezas ----------
        static void Texto(IntPtr hdc, IntPtr fuente, int color, string s, RECT r, uint fmt)
        {
            W.SelectObject(hdc, fuente);
            W.SetTextColor(hdc, color);
            W.DrawTextW(hdc, s, -1, ref r, fmt);
        }

        // Interruptor tipo "píldora" alineado a la derecha de la fila
        static void DibujarSwitch(IntPtr hdc, RECT fila, bool on)
        {
            int w = AjCfg.SWITCH_ANCHO, h = AjCfg.SWITCH_ALTO;
            int l = fila.Right - w, t = fila.Top + (AjCfg.FILA_ALTO - h) / 2;

            IntPtr bFondo = W.CreateSolidBrush(on ? Cfg.COLOR_ICONO : AjCfg.COLOR_SWITCH_OFF);
            IntPtr bBola = W.CreateSolidBrush(Cfg.COLOR_TEXTO);
            IntPtr sinBorde = W.GetStockObject(8);
            IntPtr viejoB = W.SelectObject(hdc, bFondo);
            IntPtr viejoP = W.SelectObject(hdc, sinBorde);

            W.RoundRect(hdc, l, t, l + w + 1, t + h + 1, h, h);

            int d = h - 6;                                   // diámetro de la bolita
            int kx = on ? l + w - d - 3 : l + 3;
            W.SelectObject(hdc, bBola);
            W.Ellipse(hdc, kx, t + 3, kx + d + 1, t + 3 + d + 1);

            W.SelectObject(hdc, viejoB);
            W.SelectObject(hdc, viejoP);
            W.DeleteObject(bFondo);
            W.DeleteObject(bBola);
        }

        // Barra de transparencia
        static void DibujarSlider(IntPtr hdc)
        {
            int l = AjCfg.MARGEN, r = AjCfg.ANCHO - AjCfg.MARGEN;
            int cy = Y_SLIDER + AjCfg.SLIDER_ZONA_ALTO / 2;
            int ph = AjCfg.SLIDER_PISTA_ALTO;
            int px = l + (int)((r - l) * (S.TranspPct / (double)Cfg.TRANSPARENCIA_MAXIMA) + 0.5);

            IntPtr bPista = W.CreateSolidBrush(AjCfg.COLOR_PISTA);
            IntPtr bLleno = W.CreateSolidBrush(Cfg.COLOR_ICONO);
            IntPtr bBola = W.CreateSolidBrush(Cfg.COLOR_TEXTO);
            IntPtr sinBorde = W.GetStockObject(8);
            IntPtr viejoB = W.SelectObject(hdc, bPista);
            IntPtr viejoP = W.SelectObject(hdc, sinBorde);

            W.RoundRect(hdc, l, cy - ph / 2, r + 1, cy + ph / 2 + 1, ph, ph);                       // pista
            if (px > l + ph)
            {
                W.SelectObject(hdc, bLleno);
                W.RoundRect(hdc, l, cy - ph / 2, px + 1, cy + ph / 2 + 1, ph, ph);                  // parte llena
            }
            W.SelectObject(hdc, bBola);
            int m = AjCfg.SLIDER_BOLA / 2;
            W.Ellipse(hdc, px - m, cy - m, px + m + 1, cy + m + 1);                                 // bolita

            W.SelectObject(hdc, viejoB);
            W.SelectObject(hdc, viejoP);
            W.DeleteObject(bPista);
            W.DeleteObject(bLleno);
            W.DeleteObject(bBola);
        }

        static void DibujarAjustes(IntPtr hdcPantalla)
        {
            const uint IZQ = 0x0 | 0x4 | 0x20 | 0x8000;   // DT_VCENTER | DT_SINGLELINE | DT_END_ELLIPSIS
            const uint PARRAFO = 0x10 | 0x800;            // DT_WORDBREAK | DT_NOPREFIX
            int w = AjCfg.ANCHO, h = ALTO_AJUSTES;

            IntPtr hdc = W.CreateCompatibleDC(hdcPantalla);
            IntPtr bmp = W.CreateCompatibleBitmap(hdcPantalla, w, h);
            IntPtr bmpViejo = W.SelectObject(hdc, bmp);

            // Fondo (mismo color que el widget)
            RECT todo = R(0, 0, w, h);
            IntPtr fondo = W.CreateSolidBrush(Cfg.COLOR_FONDO);
            W.FillRect(hdc, ref todo, fondo);
            W.DeleteObject(fondo);

            // Borde fino redondeado
            IntPtr lapiz = W.CreatePen(0, 1, AjCfg.COLOR_BORDE);
            IntPtr sinRelleno = W.GetStockObject(5);   // NULL_BRUSH
            IntPtr vP = W.SelectObject(hdc, lapiz);
            IntPtr vB = W.SelectObject(hdc, sinRelleno);
            W.RoundRect(hdc, 0, 0, w, h, AjCfg.REDONDEO, AjCfg.REDONDEO);
            W.SelectObject(hdc, vP);
            W.SelectObject(hdc, vB);
            W.DeleteObject(lapiz);

            W.SetBkMode(hdc, 1);

            // Título
            Texto(hdc, _fTitulo, Cfg.COLOR_TEXTO, "Ajustes",
                R(AjCfg.MARGEN, AjCfg.TITULO_Y, w - AjCfg.MARGEN, AjCfg.TITULO_Y + AjCfg.TITULO_ALTO), IZQ);

            // Filas de datos con interruptor
            for (int i = 0; i < It.N; i++)
            {
                RECT f = RectFila(i);
                Texto(hdc, _fTexto, Cfg.COLOR_TEXTO, It.NombreCasilla[i],
                    R(f.Left, f.Top, f.Right - AjCfg.SWITCH_ANCHO - AjCfg.SWITCH_MARGEN_TEXTO, f.Bottom), IZQ);
                DibujarSwitch(hdc, f, S.Mostrar[i]);
            }

            // "Mantener encima" + explicación
            RECT fe = RectEncima();
            Texto(hdc, _fTexto, Cfg.COLOR_TEXTO, "Mantener encima",
                R(fe.Left, fe.Top, fe.Right - AjCfg.SWITCH_ANCHO - AjCfg.SWITCH_MARGEN_TEXTO, fe.Bottom), IZQ);
            DibujarSwitch(hdc, fe, S.Encima);
            Texto(hdc, _fPeq, Cfg.COLOR_TEXTO_APAGADO,
                "Desmarcado: si otra ventana tapa el widget, se hiberna. Se reactiva al volver al escritorio o al pulsar la tecla Windows.",
                R(AjCfg.MARGEN, Y_DESC, w - AjCfg.MARGEN, Y_DESC + AjCfg.DESC_ALTO), PARRAFO);

            // Transparencia
            Texto(hdc, _fTexto, Cfg.COLOR_TEXTO, "Transparencia: " + S.TranspPct + "%",
                R(AjCfg.MARGEN, Y_TRANSP+5, w - AjCfg.MARGEN, Y_TRANSP + 22), IZQ);
            DibujarSlider(hdc);

            // Version
            Texto(hdc, _fPeq, Cfg.COLOR_TEXTO_APAGADO,
                "Versión V" + Info.Version,
                R(AjCfg.MARGEN, Y_DESC + 36, w - AjCfg.MARGEN, Y_DESC + AjCfg.DESC_ALTO ), PARRAFO);

            W.BitBlt(hdcPantalla, 0, 0, w, h, hdc, 0, 0, 0x00CC0020);
            W.SelectObject(hdc, bmpViejo);
            W.DeleteObject(bmp);
            W.DeleteDC(hdc);
        }

        // ---------- acciones ----------
        static void AlternarDato(int i)
        {
            S.Mostrar[i] = !S.Mostrar[i];
            Ini.GuardarAjustes();
            W.PostMessageW(_hwnd, WM_LAYOUT_CAMBIO, IntPtr.Zero, IntPtr.Zero);
        }

        static void AlternarEncima()
        {
            S.Encima = !S.Encima;
            Ini.GuardarAjustes();
            W.PostMessageW(_hwnd, WM_ENCIMA_CAMBIO, IntPtr.Zero, IntPtr.Zero);
        }

        static void MoverSlider(int x)
        {
            int l = AjCfg.MARGEN, r = AjCfg.ANCHO - AjCfg.MARGEN;
            double t = (x - l) / (double)(r - l);
            if (t < 0) t = 0;
            if (t > 1) t = 1;
            S.TranspPct = (int)(t * Cfg.TRANSPARENCIA_MAXIMA + 0.5);
            AplicarTransparencia(_hwnd);
            W.InvalidateRect(_hAjustes, IntPtr.Zero, false);
        }

        // ---------- WndProc de ajustes ----------
        static IntPtr WndProcAjustes(IntPtr hwnd, uint msg, IntPtr wp, IntPtr lp)
        {
            switch (msg)
            {
                case WM_CREATE:
                    W.SetTimer(hwnd, (UIntPtr)1, 1000, IntPtr.Zero);   // refresca los avisos cada segundo
                    return IntPtr.Zero;

                case WM_ACTIVATE:
                    // Al perder el foco (clic fuera de la ventana) se cierra
                    if (LO(wp) == 0) W.PostMessageW(hwnd, WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
                    return IntPtr.Zero;

                case WM_PAINT:
                    {
                        IntPtr hdc = W.BeginPaint(hwnd, out PAINTSTRUCT ps);
                        DibujarAjustes(hdc);
                        W.EndPaint(hwnd, ref ps);
                        return IntPtr.Zero;
                    }

                case WM_ERASEBKGND:
                    return (IntPtr)1;

                case WM_NCHITTEST:
                    {
                        // La zona del título arrastra la ventana; el resto es área de clic normal
                        var p = new POINT((short)LO(lp), (short)HI(lp));
                        W.ScreenToClient(hwnd, ref p);
                        if (p.Y >= 0 && p.Y < AjCfg.LISTA_Y - 4) return (IntPtr)HTCAPTION;
                        return (IntPtr)HTCLIENT;
                    }

                case WM_SETCURSOR:
                    if (LO(lp) == HTCLIENT)
                    {
                        W.GetCursorPos(out POINT pc);
                        W.ScreenToClient(hwnd, ref pc);
                        if (_arrastrando || EnZonaClic(pc.X, pc.Y))
                        {
                            W.SetCursor(W.LoadCursorW(IntPtr.Zero, (IntPtr)32649));   // IDC_HAND
                            return (IntPtr)1;
                        }
                    }
                    break;

                case WM_LBUTTONDOWN:
                    {
                        int x = (short)LO(lp), y = (short)HI(lp);
                        if (En(RectSlider(), x, y))
                        {
                            _arrastrando = true;
                            W.SetCapture(hwnd);
                            MoverSlider(x);
                        }
                        else if (En(RectEncima(), x, y)) AlternarEncima();
                        else
                        {
                            for (int i = 0; i < It.N; i++)
                                if (En(RectFila(i), x, y)) { AlternarDato(i); break; }
                        }
                        W.InvalidateRect(hwnd, IntPtr.Zero, false);
                        return IntPtr.Zero;
                    }

                case WM_MOUSEMOVE:
                    if (_arrastrando) MoverSlider((short)LO(lp));
                    return IntPtr.Zero;

                case WM_LBUTTONUP:
                    if (_arrastrando)
                    {
                        _arrastrando = false;
                        W.ReleaseCapture();
                        Ini.GuardarAjustes();
                    }
                    return IntPtr.Zero;

                case WM_TIMER:
                    W.InvalidateRect(hwnd, IntPtr.Zero, false);
                    return IntPtr.Zero;

                case WM_CLOSE:
                    W.DestroyWindow(hwnd);
                    return IntPtr.Zero;

                case WM_DESTROY:
                    W.KillTimer(hwnd, (UIntPtr)1);
                    Ini.GuardarAjustes();
                    _arrastrando = false;
                    _hAjustes = IntPtr.Zero;
                    _cerradoEn = Environment.TickCount64;
                    return IntPtr.Zero;
            }
            return W.DefWindowProcW(hwnd, msg, wp, lp);
        }

        static void CrearAjustes(IntPtr dueno)
        {
            int w = AjCfg.ANCHO, h = ALTO_AJUSTES;
            uint exEstilo = WS_EX_TOOLWINDOW | WS_EX_TOPMOST;   // TOOLWINDOW: no aparece en la barra de tareas

            // Posición: justo debajo del widget (o encima si no cabe)
            W.GetWindowRect(dueno, out RECT rw);
            int x = rw.Left, y = rw.Bottom + 8;
            IntPtr mon = W.MonitorFromWindow(dueno, 2);
            var mi = new MONITORINFO { cbSize = (uint)Marshal.SizeOf<MONITORINFO>() };
            if (W.GetMonitorInfoW(mon, ref mi))
            {
                if (y + h > mi.rcWork.Bottom) y = rw.Top - h - 8;
                if (x + w > mi.rcWork.Right) x = mi.rcWork.Right - w;
                if (x < mi.rcWork.Left) x = mi.rcWork.Left;
                if (y < mi.rcWork.Top) y = mi.rcWork.Top;
            }

            _hAjustes = W.CreateWindowExW(exEstilo, "MiWidgetAjustes", "Ajustes", WS_POPUP, x, y, w, h, dueno, IntPtr.Zero, Inst, IntPtr.Zero);
            if (_hAjustes != IntPtr.Zero)
            {
                // Esquinas redondeadas
                N.SetWindowRgn(_hAjustes, N.CreateRoundRectRgn(0, 0, w + 1, h + 1, AjCfg.REDONDEO, AjCfg.REDONDEO), true);
                W.ShowWindow(_hAjustes, 5);
                N.SetForegroundWindow(_hAjustes);   // necesita foco para detectar el clic fuera
            }
        }

        static void AlternarAjustes(IntPtr dueno)
        {
            if (_bloqueado) return;                                    // con candado cerrado no se puede configurar
            if (_hAjustes != IntPtr.Zero) { W.DestroyWindow(_hAjustes); return; }
            if (_oculto) Revelar(dueno);                               // si estaba plegado, primero se muestra
            if (Environment.TickCount64 - _cerradoEn < 250) return;   // se acaba de cerrar por perder el foco: no reabrir
            CrearAjustes(dueno);
        }
    }
}