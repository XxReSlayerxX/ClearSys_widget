// Visual.cs - diseño visual: widget, ventana de ajustes, bandeja y dibujo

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
    //  DISEÑO VISUAL
    // #####################################################################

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

    // =====================================================================
    //  ESTRUCTURAS DE WIN32 (no tocar)
    // =====================================================================
    [StructLayout(LayoutKind.Sequential)] struct POINT { public int X, Y; public POINT(int x, int y) { X = x; Y = y; } }
    [StructLayout(LayoutKind.Sequential)] struct RECT { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)] struct SIZE { public int cx, cy; }
    [StructLayout(LayoutKind.Sequential)]
    struct MSG { public IntPtr hwnd; public uint message; public IntPtr wParam, lParam; public uint time; public POINT pt; }
    [StructLayout(LayoutKind.Sequential)]
    struct PAINTSTRUCT
    {
        public IntPtr hdc; public bool fErase; public RECT rcPaint; public bool fRestore; public bool fIncUpdate;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)] public byte[] rgbReserved;
    }
    [StructLayout(LayoutKind.Sequential)]
    struct MONITORINFO { public uint cbSize; public RECT rcMonitor; public RECT rcWork; public uint dwFlags; }

    // Icono de la bandeja del sistema (área de notificación)
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct NOTIFYICONDATA
    {
        public uint cbSize; public IntPtr hWnd; public uint uID, uFlags, uCallbackMessage; public IntPtr hIcon;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string szTip;
        public uint dwState, dwStateMask;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string szInfo;
        public uint uTimeoutOrVersion;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] public string szInfoTitle;
        public uint dwInfoFlags; public Guid guidItem; public IntPtr hBalloonIcon;
    }

    delegate IntPtr WndProcDel(IntPtr hwnd, uint msg, IntPtr wp, IntPtr lp);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct WNDCLASS
    {
        public uint style; public WndProcDel lpfnWndProc; public int cbClsExtra, cbWndExtra;
        public IntPtr hInstance, hIcon, hCursor, hbrBackground;
        public string lpszMenuName, lpszClassName;
    }

    // =====================================================================
    //  FUNCIONES NATIVAS DE VENTANAS Y DIBUJO
    // =====================================================================
    static class W
    {
        const string U = "user32.dll", G = "gdi32.dll";

        [DllImport(U, CharSet = CharSet.Unicode)] public static extern ushort RegisterClassW(ref WNDCLASS wc);
        [DllImport(U, CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern IntPtr CreateWindowExW(uint ex, string cls, string name, uint style, int x, int y, int w, int h, IntPtr parent, IntPtr menu, IntPtr inst, IntPtr param);
        [DllImport(U)] public static extern IntPtr DefWindowProcW(IntPtr h, uint m, IntPtr w, IntPtr l);
        [DllImport(U)] public static extern bool DestroyWindow(IntPtr h);
        [DllImport(U)] public static extern bool ShowWindow(IntPtr h, int cmd);
        [DllImport(U)] public static extern bool UpdateWindow(IntPtr h);
        [DllImport(U)] public static extern int GetMessageW(out MSG m, IntPtr h, uint a, uint b);
        [DllImport(U)] public static extern bool TranslateMessage(ref MSG m);
        [DllImport(U)] public static extern IntPtr DispatchMessageW(ref MSG m);
        [DllImport(U)] public static extern void PostQuitMessage(int code);
        [DllImport(U)] public static extern bool PostMessageW(IntPtr h, uint m, IntPtr w, IntPtr l);
        [DllImport(U)] public static extern IntPtr SendMessageW(IntPtr h, uint m, IntPtr w, IntPtr l);
        [DllImport(U)] public static extern UIntPtr SetTimer(IntPtr h, UIntPtr id, uint ms, IntPtr proc);
        [DllImport(U)] public static extern bool KillTimer(IntPtr h, UIntPtr id);
        [DllImport(U)] public static extern bool InvalidateRect(IntPtr h, IntPtr rc, bool erase);
        [DllImport(U)] public static extern IntPtr BeginPaint(IntPtr h, out PAINTSTRUCT ps);
        [DllImport(U)] public static extern bool EndPaint(IntPtr h, ref PAINTSTRUCT ps);
        [DllImport(U)] public static extern bool GetWindowRect(IntPtr h, out RECT r);
        [DllImport(U)] public static extern bool ScreenToClient(IntPtr h, ref POINT p);
        [DllImport(U)] public static extern bool GetCursorPos(out POINT p);
        [DllImport(U)] public static extern IntPtr LoadCursorW(IntPtr inst, IntPtr name);
        [DllImport(U)] public static extern IntPtr LoadIconW(IntPtr inst, IntPtr name);
        [DllImport(U)] public static extern IntPtr SetCursor(IntPtr c);
        [DllImport(U)] public static extern IntPtr SetCapture(IntPtr h);
        [DllImport(U)] public static extern bool ReleaseCapture();
        [DllImport(U, CharSet = CharSet.Unicode)] public static extern uint RegisterWindowMessageW(string s);
        [DllImport(U)] public static extern IntPtr CreatePopupMenu();
        [DllImport(U, CharSet = CharSet.Unicode)] public static extern bool AppendMenuW(IntPtr m, uint flags, UIntPtr id, string text);
        [DllImport(U)] public static extern bool TrackPopupMenu(IntPtr m, uint flags, int x, int y, int res, IntPtr h, IntPtr rc);
        [DllImport(U)] public static extern bool DestroyMenu(IntPtr m);
        [DllImport(U)] public static extern IntPtr GetDC(IntPtr h);
        [DllImport(U)] public static extern int ReleaseDC(IntPtr h, IntPtr dc);
        [DllImport(U)] public static extern int FillRect(IntPtr dc, ref RECT r, IntPtr brush);
        [DllImport(U, CharSet = CharSet.Unicode)] public static extern int DrawTextW(IntPtr dc, string s, int n, ref RECT r, uint fmt);
        [DllImport(U)] public static extern int GetSystemMetrics(int i);
        [DllImport(U)] public static extern IntPtr MonitorFromWindow(IntPtr h, uint flags);
        [DllImport(U)] public static extern IntPtr MonitorFromPoint(POINT p, uint flags);
        [DllImport(U)] public static extern bool GetMonitorInfoW(IntPtr mon, ref MONITORINFO mi);
        [DllImport(U, CharSet = CharSet.Unicode)] public static extern IntPtr LoadImageW(IntPtr inst, string name, uint type, int cx, int cy, uint flags);

        [DllImport(U)] public static extern IntPtr GetWindowLongPtrW(IntPtr h, int index);
        [DllImport(U)] public static extern IntPtr SetWindowLongPtrW(IntPtr h, int index, IntPtr value);

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)] public static extern bool Shell_NotifyIconW(uint msg, ref NOTIFYICONDATA d);
        [DllImport("user32.dll")] public static extern bool ChangeWindowMessageFilterEx(IntPtr h, uint msg, uint accion, IntPtr info);
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)] public static extern uint ExtractIconExW(string archivo, int indice, IntPtr[] grande, IntPtr[] peq, uint cuantos);
        [DllImport("user32.dll")] public static extern bool DestroyIcon(IntPtr h);

        [DllImport(G)] public static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport(G)] public static extern IntPtr CreateCompatibleBitmap(IntPtr dc, int w, int h);
        [DllImport(G)] public static extern IntPtr SelectObject(IntPtr dc, IntPtr o);
        [DllImport(G)] public static extern bool DeleteObject(IntPtr o);
        [DllImport(G)] public static extern bool DeleteDC(IntPtr dc);
        [DllImport(G)] public static extern IntPtr CreateSolidBrush(int color);
        [DllImport(G)] public static extern IntPtr CreatePen(int style, int width, int color);
        [DllImport(G)] public static extern bool Ellipse(IntPtr dc, int l, int t, int r, int b);
        [DllImport(G)] public static extern bool RoundRect(IntPtr dc, int l, int t, int r, int b, int w, int h);
        [DllImport(G)] public static extern bool Polygon(IntPtr dc, POINT[] pts, int n);
        [DllImport(G)] public static extern IntPtr GetStockObject(int i);
        [DllImport(G)] public static extern int SetBkMode(IntPtr dc, int mode);
        [DllImport(G)] public static extern int SetTextColor(IntPtr dc, int color);
        [DllImport(G)] public static extern bool BitBlt(IntPtr dst, int x, int y, int w, int h, IntPtr src, int sx, int sy, uint rop);
        [DllImport(G, CharSet = CharSet.Unicode)]
        public static extern IntPtr CreateFontW(int h, int w, int esc, int ori, int weight, uint italic, uint underline, uint strike, uint charset, uint outPrec, uint clipPrec, uint quality, uint pitch, string face);
        [DllImport(G, CharSet = CharSet.Unicode)] public static extern bool GetTextExtentPoint32W(IntPtr dc, string s, int n, out SIZE sz);

        public static IntPtr Send(IntPtr h, uint m, long w = 0, long l = 0) { return SendMessageW(h, m, (IntPtr)w, (IntPtr)l); }
    }

    // =====================================================================
    //  VENTANA DEL WIDGET + AJUSTES
    // =====================================================================
    static class Ventana
    {
        // ---------- Mensajes de Windows ----------
        const uint WM_CREATE = 1, WM_DESTROY = 2, WM_ACTIVATE = 6, WM_PAINT = 0xF, WM_CLOSE = 0x10, WM_ERASEBKGND = 0x14,
            WM_SETCURSOR = 0x20, WM_SETICON = 0x80, WM_NCHITTEST = 0x84, WM_NCLBUTTONDOWN = 0xA1, WM_NCRBUTTONUP = 0xA5,
            WM_COMMAND = 0x111, WM_TIMER = 0x113, WM_MOUSEMOVE = 0x200, WM_LBUTTONDOWN = 0x201, WM_LBUTTONUP = 0x202,
            WM_RBUTTONUP = 0x205, WM_ENTERSIZEMOVE = 0x231, WM_EXITSIZEMOVE = 0x232, WM_APP = 0x8000;
        // Mensajes propios (de la ventana de ajustes hacia el widget)
        const uint WM_OPTIMIZACION_LISTA = WM_APP + 1, WM_LAYOUT_CAMBIO = WM_APP + 2, WM_ENCIMA_CAMBIO = WM_APP + 3, WM_TECLA_WIN = WM_APP + 4;
        // Mensaje del icono de la bandeja
        const uint WM_TRAY = WM_APP + 5;

        // ---------- Estilos de ventana ----------
        const uint WS_POPUP = 0x80000000;
        const uint WS_EX_TOPMOST = 0x8, WS_EX_TOOLWINDOW = 0x80, WS_EX_APPWINDOW = 0x40000,
            WS_EX_LAYERED = 0x80000, WS_EX_NOACTIVATE = 0x08000000;
        const int HTCLIENT = 1, HTCAPTION = 2, HTTRANSPARENT = -1;
        const uint WS_EX_TRANSPARENT = 0x20;     // la ventana deja pasar los clics

        const uint ID_MENU_SALIR = 1001, ID_MENU_AJUSTES = 1002;
        const int ID_TIMER = 1;
        const int ID_TIMER_RATON = 2;            // temporizador rápido: candado y flecha

        // ---------- Posiciones verticales de la ventana de ajustes (calculadas desde AjCfg) ----------
        static readonly int Y_ENCIMA = AjCfg.LISTA_Y + It.N * AjCfg.FILA_ALTO + 8;     // fila "Mantener encima"
        static readonly int Y_DESC = Y_ENCIMA + AjCfg.FILA_ALTO + 2;                   // texto explicativo
        static readonly int Y_TRANSP = Y_DESC + AjCfg.DESC_ALTO + 8;                   // etiqueta "Transparencia: x%"
        static readonly int Y_SLIDER = Y_TRANSP + 24;                                  // zona de la barra
        static readonly int Y_ESTADO = Y_SLIDER + AjCfg.SLIDER_ZONA_ALTO + 8;          // avisos
        static readonly int ALTO_AJUSTES = Y_ESTADO + AjCfg.ESTADO_ALTO + AjCfg.MARGEN + AjCfg.ALTO_EXTRA; // alto total

        // referencias para que el GC no recoja los delegados
        static readonly WndProcDel _procWidget = WndProcWidget;
        static readonly WndProcDel _procAjustes = WndProcAjustes;
        static N.HookProc _hookProc;

        static IntPtr _hwnd, _hAjustes;
        static IntPtr _fuente;                               // fuente del widget
        static IntPtr _fTitulo, _fTexto, _fPeq;              // fuentes de la ventana de ajustes

        static int _ancho = Cfg.ANCHO_MINIMO;                // ancho real del widget (se recalcula)
        static readonly int[] _xItem = new int[It.N];        // posición X de cada dato
        static readonly int[] _wItem = new int[It.N];        // ancho de cada dato
        static RECT _zonaEngranaje;
        static RECT _zonaCandado;

        // candado y ocultar arriba
        static bool _bloqueado;        // candado cerrado: widget fijo e "invisible" para los clics
        static bool _atravesar;        // la ventana deja pasar los clics (solo con candado cerrado)
        static bool _oculto;           // widget plegado arriba: solo se ve la flecha
        static bool _moviendo;         // el usuario está arrastrando el widget
        static int _xReal, _yReal;     // posición real del widget mientras está oculto
        static long _fueraDesde;       // desde cuándo el ratón está fuera del widget (para ocultarlo)

        static bool _optimizando;
        static ulong _basuraBytes, _ramBytes;
        static string _mensaje = "";
        static long _mensajeHasta;

        static IntPtr _hook = IntPtr.Zero;
        static long _despiertoHasta;
        static bool _sobreElevado;
        static long _ultimoTopmost;       // última vez que se reafirmó "siempre encima"

        // bandeja del sistema
        static uint _msgTaskbar;          // mensaje que Windows envía cuando el Explorador se reinicia
        static IntPtr _iconoTray;
        static bool _trayOk;              // ¿se pudo poner el icono en la bandeja?
        static int _reintentosTray;
        static long _ultimoTray;

        // estado de la ventana de ajustes
        static bool _arrastrando;     // arrastrando la barra de transparencia
        static long _cerradoEn;       // cuándo se cerró (evita reabrir en el mismo clic)

        // ---------- utilidades ----------
        static int LO(IntPtr p) { return (int)((long)p & 0xFFFF); }
        static int HI(IntPtr p) { return (int)(((long)p >> 16) & 0xFFFF); }
        static bool En(RECT r, int x, int y) { return x >= r.Left && x < r.Right && y >= r.Top && y < r.Bottom; }
        static RECT R(int l, int t, int r, int b) { return new RECT { Left = l, Top = t, Right = r, Bottom = b }; }
        static IntPtr Inst { get { return N.GetModuleHandle(null); } }

        static string FormatoTam(ulong bytes)
        {
            double mb = bytes / (1024.0 * 1024.0);
            return mb >= 1024.0 ? (mb / 1024.0).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " GB"
                                : mb.ToString("0", System.Globalization.CultureInfo.InvariantCulture) + " MB";
        }

        static void GuardarPosicion()
        {
            if (_hwnd == IntPtr.Zero || _oculto) return;   // oculto: no guardar la posición de la flecha
            W.GetWindowRect(_hwnd, out RECT r);
            Ini.GuardarInt("X", r.Left);
            Ini.GuardarInt("Y", r.Top);
        }

        // Plan B: el icono que lleva incrustado el propio .exe (el de ApplicationIcon)
        static IntPtr IconoDelExe(int tam)
        {
            string exe = Environment.ProcessPath ?? "";
            if (exe.Length == 0) return IntPtr.Zero;
            var g = new IntPtr[1]; var p = new IntPtr[1];
            if (W.ExtractIconExW(exe, 0, g, p, 1) == 0) return IntPtr.Zero;
            bool pequeno = tam <= 24;                       // 16x16 para la bandeja, 32x32 para el resto
            IntPtr usar = pequeno ? p[0] : g[0];
            IntPtr sobra = pequeno ? g[0] : p[0];
            if (sobra != IntPtr.Zero) W.DestroyIcon(sobra);
            return usar;
        }

        // Carga icono.ico (junto al .exe) al tamaño pedido. Devuelve 0 si no existe.
        static IntPtr CargarIcono(int tam)
        {
            string[] carpetas =
            {
        AppContext.BaseDirectory,
        Path.GetDirectoryName(Environment.ProcessPath ?? ""),
        Directory.GetCurrentDirectory()
    };
            foreach (var c in carpetas)
            {
                if (string.IsNullOrEmpty(c)) continue;
                string ruta = Path.Combine(c, "icono.ico");
                if (!File.Exists(ruta)) continue;
                IntPtr h = W.LoadImageW(IntPtr.Zero, ruta, 1 /*IMAGE_ICON*/, tam, tam, 0x10 /*LR_LOADFROMFILE*/);
                if (h == IntPtr.Zero)
                    h = W.LoadImageW(IntPtr.Zero, ruta, 1, 0, 0, 0x10 | 0x40 /*LR_DEFAULTSIZE*/);   // si el .ico no trae ese tamaño
                if (h != IntPtr.Zero) return h;
            }
            return IconoDelExe(tam);        // si no hay icono.ico suelto, se usa el del propio .exe
        }

        // ---------- icono en la bandeja del sistema (zona oculta "^") ----------
        static void AgregarTray(IntPtr hwnd)
        {
            if (_iconoTray == IntPtr.Zero)
            {
                _iconoTray = CargarIcono(W.GetSystemMetrics(49));                                   // icono.ico
                if (_iconoTray == IntPtr.Zero) _iconoTray = W.LoadIconW(IntPtr.Zero, (IntPtr)32512); // icono por defecto
            }
            var nid = new NOTIFYICONDATA
            {
                cbSize = (uint)Marshal.SizeOf<NOTIFYICONDATA>(),
                hWnd = hwnd,
                uID = 1,
                uFlags = 1 | 2 | 4,              // NIF_MESSAGE | NIF_ICON | NIF_TIP
                uCallbackMessage = WM_TRAY,
                hIcon = _iconoTray,
                szTip = "MiWidget"
            };
            _trayOk = W.Shell_NotifyIconW(0, ref nid);     // NIM_ADD (si falla se reintenta desde el temporizador del ratón)
        }

        static void QuitarTray(IntPtr hwnd)
        {
            var nid = new NOTIFYICONDATA { cbSize = (uint)Marshal.SizeOf<NOTIFYICONDATA>(), hWnd = hwnd, uID = 1 };
            W.Shell_NotifyIconW(2, ref nid);     // NIM_DELETE
        }

        // ---------- tecla Windows ----------
        static IntPtr HookTeclado(int code, IntPtr wp, IntPtr lp)
        {
            const int WM_KEYDOWN = 0x100, WM_SYSKEYDOWN = 0x104;
            if (code == 0 && (wp.ToInt64() == WM_KEYDOWN || wp.ToInt64() == WM_SYSKEYDOWN))
            {
                int vk = Marshal.ReadInt32(lp);
                if ((vk == 0x5B || vk == 0x5C) && _hwnd != IntPtr.Zero)
                    W.PostMessageW(_hwnd, WM_TECLA_WIN, IntPtr.Zero, IntPtr.Zero);
            }
            return N.CallNextHookEx(IntPtr.Zero, code, wp, lp);
        }

        static void ActualizarHook()
        {
            if (!S.Encima && _hook == IntPtr.Zero)
            {
                _hookProc = HookTeclado;
                _hook = N.SetWindowsHookEx(13, _hookProc, N.GetModuleHandle(null), 0);
            }
            else if (S.Encima && _hook != IntPtr.Zero)
            {
                N.UnhookWindowsHookEx(_hook);
                _hook = IntPtr.Zero;
            }
        }

        // =====================================================================
        //  TAMAÑO DEL WIDGET
        //  >>> El ancho se calcula solo: texto de cada dato + espacios + engranaje.
        //  >>> Para cambiar medidas edita la clase Cfg (arriba, en este mismo archivo):
        //      ALTO, TEXTO_X_INICIO, ESPACIO_ENTRE_ITEMS, ESPACIO_ANTES_ENGRANAJE,
        //      ENGRANAJE_TAM, ENGRANAJE_MARGEN_DERECHO, FUENTE_TAM, ANCHO_MINIMO.
        // =====================================================================


        static void CalcularLayout()
        {
            IntPtr dc = W.GetDC(IntPtr.Zero);
            IntPtr viejo = W.SelectObject(dc, _fuente);

            int x = Cfg.TEXTO_X_INICIO;
            bool alguno = false;

            // Calcular las posiciones y los anchos de los elementos visibles.
            for (int i = 0; i < It.N; i++)
            {
                if (!S.Mostrar[i]) continue;

                W.GetTextExtentPoint32W(
                    dc,
                    It.Plantilla[i],
                    It.Plantilla[i].Length,
                    out SIZE sz
                );

                _xItem[i] = x;
                _wItem[i] = sz.cx;

                x += sz.cx + Cfg.ESPACIO_ENTRE_ITEMS;
                alguno = true;
            }

            // Ancho ocupado por los elementos visibles.
            int finItems = alguno
                ? x - Cfg.ESPACIO_ENTRE_ITEMS
                : Cfg.TEXTO_X_INICIO;

            // Medir el mensaje temporal, si corresponde.
            int anchoMensaje = 0;

            string textoMedir = "";

            if (_optimizando)
            {
                textoMedir = "Optimizando...";
            }
            else if (!string.IsNullOrEmpty(_mensaje)
                     && Environment.TickCount64 < _mensajeHasta)
            {
                textoMedir = _mensaje;
            }

            if (!string.IsNullOrEmpty(textoMedir))
            {
                W.GetTextExtentPoint32W(
                    dc,
                    textoMedir,
                    textoMedir.Length,
                    out SIZE szMensaje
                );

                anchoMensaje = szMensaje.cx;
            }

            // Restaurar y liberar el contexto de dibujo.
            W.SelectObject(dc, viejo);
            W.ReleaseDC(IntPtr.Zero, dc);

            // El contenido puede ser la lista de datos o el mensaje temporal.
            int finContenido = Math.Max(
                finItems,
                Cfg.TEXTO_X_INICIO + anchoMensaje
            );

            // Añadir el espacio del engranaje y sus márgenes.
            _ancho = finContenido
                   + Cfg.ESPACIO_ANTES_ENGRANAJE
                   + Cfg.CANDADO_TAM
                   + Cfg.ESPACIO_ENTRE_BOTONES
                   + Cfg.ENGRANAJE_TAM
                   + Cfg.ENGRANAJE_MARGEN_DERECHO;

            // Posición del engranaje: pegado a la derecha y centrado verticalmente.
            int gx = _ancho
                   - Cfg.ENGRANAJE_MARGEN_DERECHO
                   - Cfg.ENGRANAJE_TAM;

            int gy = (Cfg.ALTO - Cfg.ENGRANAJE_TAM) / 2;

            _zonaEngranaje = R(
                gx,
                gy,
                gx + Cfg.ENGRANAJE_TAM,
                gy + Cfg.ENGRANAJE_TAM
            );

            // Candado: a la izquierda del engranaje
            int kx = gx - Cfg.ESPACIO_ENTRE_BOTONES - Cfg.CANDADO_TAM;
            int ky = (Cfg.ALTO - Cfg.CANDADO_TAM) / 2;
            _zonaCandado = R(kx, ky, kx + Cfg.CANDADO_TAM, ky + Cfg.CANDADO_TAM);
        }



        static void AplicarTransparencia(IntPtr hwnd)
        {
            byte alfa = (byte)(255 * (100 - S.TranspPct) / 100);
            N.SetLayeredWindowAttributes(hwnd, 0, alfa, 2);
        }

        // Redondeo del widget (Cfg.RADIO_ESQUINAS)
        static void AplicarRegion(IntPtr hwnd)
        {
            N.SetWindowRgn(hwnd, N.CreateRoundRectRgn(0, 0, _ancho + 1, Cfg.ALTO + 1, Cfg.RADIO_ESQUINAS, Cfg.RADIO_ESQUINAS), true);
        }

        static void AplicarTamano(IntPtr hwnd)
        {
            CalcularLayout();
            if (_oculto) return;   // oculto: el nuevo ancho se aplica al mostrarlo

            W.GetWindowRect(hwnd, out RECT r);
            int x = r.Left, y = r.Top;

            // Si el widget al crecer se sale de la pantalla, se mueve hacia la izquierda
            IntPtr mon = W.MonitorFromWindow(hwnd, 2);
            var mi = new MONITORINFO { cbSize = (uint)Marshal.SizeOf<MONITORINFO>() };
            if (W.GetMonitorInfoW(mon, ref mi))
            {
                if (x + _ancho > mi.rcWork.Right) x = mi.rcWork.Right - _ancho;
                if (x < mi.rcWork.Left) x = mi.rcWork.Left;
            }
            N.SetWindowPos(hwnd, IntPtr.Zero, x, y, _ancho, Cfg.ALTO, N.SWP_NOZORDER | N.SWP_NOACTIVATE);
            AplicarRegion(hwnd);
            W.InvalidateRect(hwnd, IntPtr.Zero, false);
            GuardarPosicion();
        }

        // =====================================================================
        //  CANDADO Y OCULTAR ARRIBA
        // =====================================================================
        static RECT Inflar(RECT r, int d) { return R(r.Left - d, r.Top - d, r.Right + d, r.Bottom + d); }

        // Una zona del widget (coordenadas de la ventana) pasada a coordenadas de pantalla
        static RECT APantalla(IntPtr hwnd, RECT z)
        {
            W.GetWindowRect(hwnd, out RECT w);
            return R(w.Left + z.Left, w.Top + z.Top, w.Left + z.Right, w.Top + z.Bottom);
        }

        static bool AreaTrabajo(IntPtr hwnd, out RECT area)
        {
            area = new RECT();
            var mi = new MONITORINFO { cbSize = (uint)Marshal.SizeOf<MONITORINFO>() };
            if (!W.GetMonitorInfoW(W.MonitorFromWindow(hwnd, 2), ref mi)) return false;
            area = mi.rcWork;
            return true;
        }

        // Pone o quita WS_EX_TRANSPARENT: con él, los clics atraviesan el widget como si no existiera
        static void AplicarAtravesar(IntPtr hwnd)
        {
            long ex = W.GetWindowLongPtrW(hwnd, -20).ToInt64();    // GWL_EXSTYLE
            ex = _atravesar ? (ex | WS_EX_TRANSPARENT) : (ex & ~(long)WS_EX_TRANSPARENT);
            W.SetWindowLongPtrW(hwnd, -20, (IntPtr)ex);
        }

        static bool CercaDelBordeSuperior(IntPtr hwnd)
        {
            if (!AreaTrabajo(hwnd, out RECT a)) return false;
            W.GetWindowRect(hwnd, out RECT r);
            return r.Top <= a.Top + Cfg.OCULTAR_DISTANCIA_BORDE;
        }

        // Al soltar el widget cerca del borde superior, se pega al borde
        static void AjustarAlBorde(IntPtr hwnd)
        {
            if (!AreaTrabajo(hwnd, out RECT a)) return;
            W.GetWindowRect(hwnd, out RECT r);
            if (r.Top <= a.Top + Cfg.OCULTAR_DISTANCIA_BORDE && r.Top != a.Top)
                N.SetWindowPos(hwnd, IntPtr.Zero, r.Left, a.Top, 0, 0, N.SWP_NOSIZE | N.SWP_NOZORDER | N.SWP_NOACTIVATE);
        }

        // Pliega el widget: la ventana se hace pequeña y queda solo la flecha en el borde superior
        static void Ocultar(IntPtr hwnd)
        {
            if (_oculto || _bloqueado) return;
            if (!AreaTrabajo(hwnd, out RECT a)) return;
            W.GetWindowRect(hwnd, out RECT r);
            _xReal = r.Left;
            _yReal = r.Top;

            int fw = Cfg.FLECHA_ANCHO, fh = Cfg.FLECHA_ALTO;
            int x = r.Left + _ancho / 2 - fw / 2;              // la flecha queda centrada sobre el widget
            if (x + fw > a.Right) x = a.Right - fw;
            if (x < a.Left) x = a.Left;

            _oculto = true;
            S.Activo = 0;                                      // oculto = hibernando
            W.KillTimer(hwnd, (UIntPtr)ID_TIMER);              // sin lecturas ni repintado mientras está oculto
            N.SetWindowPos(hwnd, IntPtr.Zero, x, a.Top, fw, fh, N.SWP_NOZORDER | N.SWP_NOACTIVATE);
            N.SetWindowRgn(hwnd, N.CreateRoundRectRgn(0, -fh, fw + 1, fh + 1, 14, 14), true);   // solo se redondean las esquinas de abajo
            W.InvalidateRect(hwnd, IntPtr.Zero, false);
        }

        // Despliega el widget en su posición real y reanuda las mediciones
        static void Revelar(IntPtr hwnd)
        {
            if (!_oculto) return;
            _oculto = false;
            _fueraDesde = 0;
            N.SetWindowPos(hwnd, IntPtr.Zero, _xReal, _yReal, _ancho, Cfg.ALTO, N.SWP_NOZORDER | N.SWP_NOACTIVATE);
            AplicarTamano(hwnd);                               // recalcula ancho, región y guarda la posición
            Locales.ReiniciarCpu();
            Locales.Actualizar();
            W.SetTimer(hwnd, (UIntPtr)ID_TIMER, (uint)Cfg.INTERVALO_DATOS_MS, IntPtr.Zero);   // se reanuda el temporizador de datos
            S.Activo = 1;
            W.InvalidateRect(hwnd, IntPtr.Zero, false);
        }

        static void AlternarCandado(IntPtr hwnd)
        {
            _bloqueado = !_bloqueado;
            Ini.GuardarInt("Candado", _bloqueado ? 1 : 0);
            if (_bloqueado && _hAjustes != IntPtr.Zero) W.DestroyWindow(_hAjustes);
            _fueraDesde = 0;
            W.InvalidateRect(hwnd, IntPtr.Zero, false);
        }

        // Temporizador rápido: con candado cerrado decide si los clics atraviesan o no;
        // con candado abierto oculta/muestra el widget según el ratón.
        static void TickRaton(IntPtr hwnd)
        {
            W.GetCursorPos(out POINT c);

            if (_bloqueado)
            {
                // Solo el candado recibe clics; el resto del widget los deja pasar
                bool sobreCandado = En(APantalla(hwnd, _zonaCandado), c.X, c.Y);
                if (sobreCandado == _atravesar)
                {
                    _atravesar = !sobreCandado;
                    AplicarAtravesar(hwnd);
                }
                return;
            }

            if (_atravesar) { _atravesar = false; AplicarAtravesar(hwnd); }   // candado abierto: la ventana vuelve a recibir clics

            if (_oculto)
            {
                // Acercar el ratón a la flecha despliega el widget
                W.GetWindowRect(hwnd, out RECT f);
                if (En(Inflar(f, Cfg.FLECHA_ZONA_EXTRA), c.X, c.Y)) Revelar(hwnd);
                return;
            }

            // Visible y desbloqueado: si está pegado arriba y el ratón se aleja, se oculta
            if (_moviendo || _optimizando || _hAjustes != IntPtr.Zero || !CercaDelBordeSuperior(hwnd))
            {
                _fueraDesde = 0;
                return;
            }
            W.GetWindowRect(hwnd, out RECT w);
            if (En(Inflar(w, 6), c.X, c.Y)) _fueraDesde = 0;
            else if (_fueraDesde == 0) _fueraDesde = Environment.TickCount64;
            else if (Environment.TickCount64 - _fueraDesde >= Cfg.OCULTAR_RETARDO_MS)
            {
                _fueraDesde = 0;
                Ocultar(hwnd);
            }
        }

        // ¿Se ve el widget o lo tapa otra ventana? (para hibernar)
        static bool WidgetVisible(IntPtr hwnd)
        {
            if (!N.IsWindowVisible(hwnd) || N.IsIconic(hwnd)) return false;
            W.GetWindowRect(hwnd, out RECT r);
            int ys = (r.Top + r.Bottom) / 2;
            POINT[] pts = { new POINT(r.Left + Cfg.ALTO / 2, ys), new POINT((r.Left + r.Right) / 2, ys), new POINT(r.Right - Cfg.ALTO / 2, ys) };
            foreach (var p in pts)
            {
                IntPtr h = N.WindowFromPoint(p);
                if (h != IntPtr.Zero && (h == hwnd || N.GetAncestor(h, 2) == hwnd)) return true;
            }
            return false;
        }

        // ---------- optimización ----------


        static void IniciarOptimizacion(IntPtr hwnd)
        {
            if (_optimizando) return;

            _optimizando = true;

            // Ampliar la ventana para mostrar "Optimizando...".
            AplicarTamano(hwnd);

            var t = new Thread(() =>
            {
                Optimizar.Ejecutar(out ulong b, out ulong r);

                _basuraBytes = b;
                _ramBytes = r;

                W.PostMessageW(
                    hwnd,
                    WM_OPTIMIZACION_LISTA,
                    IntPtr.Zero,
                    IntPtr.Zero
                );
            })
            {
                IsBackground = true
            };

            t.Start();
        }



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

        static void MostrarMenu(IntPtr hwnd)
        {
            IntPtr menu = W.CreatePopupMenu();
            if (!_bloqueado) W.AppendMenuW(menu, 0, (UIntPtr)ID_MENU_AJUSTES, "Ajustes");   // con candado cerrado no se configura
            W.AppendMenuW(menu, 0, (UIntPtr)ID_MENU_SALIR, "Salir");
            W.GetCursorPos(out POINT p);
            N.SetForegroundWindow(hwnd);
            W.TrackPopupMenu(menu, 2 /*TPM_RIGHTBUTTON*/, p.X, p.Y, 0, hwnd, IntPtr.Zero);
            W.DestroyMenu(menu);
        }

        // =====================================================================
        //  WNDPROC DEL WIDGET
        // =====================================================================
        static IntPtr WndProcWidget(IntPtr hwnd, uint msg, IntPtr wp, IntPtr lp)
        {
            // El Explorador se reinició: hay que volver a poner el icono de la bandeja
            if (_msgTaskbar != 0 && msg == _msgTaskbar)
            {
                AgregarTray(hwnd);
                return IntPtr.Zero;
            }

            switch (msg)
            {
                case WM_CREATE:
                    _msgTaskbar = W.RegisterWindowMessageW("TaskbarCreated");
                    W.ChangeWindowMessageFilterEx(hwnd, _msgTaskbar, 1, IntPtr.Zero);   // permite TaskbarCreated aunque seamos administrador
                    W.ChangeWindowMessageFilterEx(hwnd, WM_TRAY, 1, IntPtr.Zero);       // y los clics del icono de la bandeja
                    AgregarTray(hwnd);
                    Locales.Actualizar();
                    W.SetTimer(hwnd, (UIntPtr)ID_TIMER, (uint)Cfg.INTERVALO_DATOS_MS, IntPtr.Zero);
                    Gpu.Iniciar();     // hilo que mide uso y temperatura de la GPU
                    CpuTemp.Iniciar();  // hilo que mide la temperatura de la CPU
                    Fps.Iniciar();      // hilo que mide los FPS (ETW)
                    W.SetTimer(hwnd, (UIntPtr)ID_TIMER_RATON, (uint)Cfg.INTERVALO_RATON_MS, IntPtr.Zero);
                    return IntPtr.Zero;

                case WM_TRAY:
                    {
                        uint ev = (uint)LO(lp);
                        if (ev == WM_LBUTTONUP) AlternarAjustes(hwnd);       // clic izquierdo: ajustes
                        else if (ev == WM_RBUTTONUP) MostrarMenu(hwnd);      // clic derecho: menú
                        return IntPtr.Zero;
                    }


                case WM_TIMER:
                    {
                        if ((int)wp.ToInt64() == ID_TIMER_RATON)
                        {
                            TickRaton(hwnd);

                            // Siempre encima: otras ventanas "encima" pueden tapar al widget; se reafirma cada 0,5 s
                            if (S.Encima && !_moviendo && Environment.TickCount64 - _ultimoTopmost > 500)
                            {
                                _ultimoTopmost = Environment.TickCount64;
                                N.SetWindowPos(hwnd, N.HWND_TOPMOST, 0, 0, 0, 0, N.SWP_NOMOVE | N.SWP_NOSIZE | N.SWP_NOACTIVATE);
                            }

                            // Si el icono de la bandeja no se pudo poner, se reintenta cada segundo (máx. 30 veces)
                            if (!_trayOk && _reintentosTray < 30 && Environment.TickCount64 - _ultimoTray > 1000)
                            {
                                _ultimoTray = Environment.TickCount64;
                                _reintentosTray++;
                                AgregarTray(hwnd);
                            }
                            return IntPtr.Zero;
                        }
                        if (_oculto) { S.Activo = 0; return IntPtr.Zero; }   // oculto = hibernando

                        // Comprobar si el mensaje temporal ha expirado.
                        bool cambioTamano = false;

                        if (!_optimizando
                            && !string.IsNullOrEmpty(_mensaje)
                            && Environment.TickCount64 >= _mensajeHasta)
                        {
                            _mensaje = "";
                            cambioTamano = true;
                        }

                        if (!S.Encima)
                        {
                            bool despierto = Environment.TickCount64 < _despiertoHasta;

                            if (!despierto && _sobreElevado)
                            {
                                _sobreElevado = false;

                                N.SetWindowPos(
                                    hwnd,
                                    N.HWND_NOTOPMOST,
                                    0, 0, 0, 0,
                                    N.SWP_NOMOVE | N.SWP_NOSIZE | N.SWP_NOACTIVATE
                                );
                            }

                            if (!despierto && !WidgetVisible(hwnd))
                            {
                                S.Activo = 0;
                                return IntPtr.Zero;
                            }

                            if (S.Activo == 0)
                            {
                                Locales.ReiniciarCpu();
                                Locales.Actualizar();
                                S.Activo = 1;

                                if (cambioTamano)
                                    AplicarTamano(hwnd);
                                else
                                    W.InvalidateRect(hwnd, IntPtr.Zero, false);

                                return IntPtr.Zero;
                            }
                        }

                        Locales.Actualizar();

                        // Si desapareció el mensaje, recalcular y aplicar el ancho.
                        if (cambioTamano)
                            AplicarTamano(hwnd);
                        else
                            W.InvalidateRect(hwnd, IntPtr.Zero, false);

                        return IntPtr.Zero;
                    }


                case WM_TECLA_WIN:
                    if (!S.Encima && !_oculto)
                    {
                        _despiertoHasta = Environment.TickCount64 + (long)Cfg.TECLA_WIN_SEGUNDOS * 1000;
                        if (!_sobreElevado)
                        {
                            _sobreElevado = true;
                            N.SetWindowPos(hwnd, N.HWND_TOPMOST, 0, 0, 0, 0, N.SWP_NOMOVE | N.SWP_NOSIZE | N.SWP_NOACTIVATE);
                        }
                        if (S.Activo == 0)
                        {
                            Locales.ReiniciarCpu();
                            Locales.Actualizar();
                            S.Activo = 1;
                        }
                        W.InvalidateRect(hwnd, IntPtr.Zero, false);
                    }
                    return IntPtr.Zero;

                case WM_PAINT:
                    {
                        IntPtr hdc = W.BeginPaint(hwnd, out PAINTSTRUCT ps);
                        Dibujar(hdc);
                        W.EndPaint(hwnd, ref ps);
                        return IntPtr.Zero;
                    }

                case WM_ERASEBKGND:
                    return (IntPtr)1;

                case WM_NCHITTEST:
                    {
                        // Oculto: toda la flecha es "clic".
                        // Candado: siempre es "clic". Con candado cerrado el resto del widget no existe para el ratón.
                        // Candado abierto: icono y engranaje son "clic"; el resto sirve para arrastrar.
                        if (_oculto) return (IntPtr)HTCLIENT;
                        var p = new POINT((short)LO(lp), (short)HI(lp));
                        W.ScreenToClient(hwnd, ref p);
                        if (En(_zonaCandado, p.X, p.Y)) return (IntPtr)HTCLIENT;
                        if (_bloqueado) return (IntPtr)HTTRANSPARENT;
                        if (En(R(Cfg.ICONO_X, (Cfg.ALTO - Cfg.ICONO_TAM) / 2, Cfg.ICONO_X + Cfg.ICONO_TAM, (Cfg.ALTO - Cfg.ICONO_TAM) / 2 + Cfg.ICONO_TAM), p.X, p.Y)
                            || En(_zonaEngranaje, p.X, p.Y))
                            return (IntPtr)HTCLIENT;
                        return (IntPtr)HTCAPTION;
                    }

                case WM_NCLBUTTONDOWN:
                    // Al hacer clic/arrastrar el widget, cerrar los ajustes (el widget no se activa, así que hay que avisarlo a mano)
                    if (_hAjustes != IntPtr.Zero) W.DestroyWindow(_hAjustes);
                    break;   // sigue a DefWindowProc para que el arrastre funcione

                case WM_SETCURSOR:
                    if (LO(lp) == HTCLIENT)
                    {
                        W.SetCursor(W.LoadCursorW(IntPtr.Zero, (IntPtr)32649));   // IDC_HAND
                        return (IntPtr)1;
                    }
                    break;

                case WM_LBUTTONUP:
                    {
                        int x = (short)LO(lp), y = (short)HI(lp);
                        int top = (Cfg.ALTO - Cfg.ICONO_TAM) / 2;
                        if (_oculto) Revelar(hwnd);
                        else if (En(_zonaCandado, x, y)) AlternarCandado(hwnd);
                        else if (_bloqueado) { /* candado cerrado: lo demás no responde */ }
                        else if (En(R(Cfg.ICONO_X, top, Cfg.ICONO_X + Cfg.ICONO_TAM, top + Cfg.ICONO_TAM), x, y)) IniciarOptimizacion(hwnd);
                        else if (En(_zonaEngranaje, x, y)) AlternarAjustes(hwnd);
                        return IntPtr.Zero;
                    }

                case WM_RBUTTONUP:
                case WM_NCRBUTTONUP:
                    if (!_bloqueado && !_oculto) MostrarMenu(hwnd);
                    return IntPtr.Zero;

                case WM_ENTERSIZEMOVE:
                    _moviendo = true;
                    return IntPtr.Zero;

                case WM_EXITSIZEMOVE:
                    _moviendo = false;
                    if (!_bloqueado) AjustarAlBorde(hwnd);     // cerca del borde superior: se pega y luego se ocultará solo
                    GuardarPosicion();
                    return IntPtr.Zero;

                case WM_LAYOUT_CAMBIO:
                    Locales.ReiniciarCpu();
                    Locales.Actualizar();
                    AplicarTamano(hwnd);
                    return IntPtr.Zero;

                case WM_ENCIMA_CAMBIO:
                    _sobreElevado = false;
                    _despiertoHasta = 0;
                    N.SetWindowPos(hwnd, S.Encima ? N.HWND_TOPMOST : N.HWND_NOTOPMOST, 0, 0, 0, 0, N.SWP_NOMOVE | N.SWP_NOSIZE | N.SWP_NOACTIVATE);
                    ActualizarHook();
                    Locales.ReiniciarCpu();
                    S.Activo = _oculto ? 0 : 1;
                    W.InvalidateRect(hwnd, IntPtr.Zero, false);
                    return IntPtr.Zero;



                case WM_OPTIMIZACION_LISTA:
                    {
                        _optimizando = false;

                        _mensaje = " " + FormatoTam(_basuraBytes)
                                 + " | RAM +" + FormatoTam(_ramBytes);

                        _mensajeHasta = Environment.TickCount64
                                      + Cfg.MENSAJE_DURACION_MS;

                        Locales.Actualizar();

                        // Ajustar el ancho para mostrar el resultado completo.
                        AplicarTamano(hwnd);

                        return IntPtr.Zero;
                    }

                case WM_COMMAND:
                    {
                        uint id = (uint)LO(wp);
                        if (id == ID_MENU_SALIR) W.DestroyWindow(hwnd);
                        else if (id == ID_MENU_AJUSTES) AlternarAjustes(hwnd);
                        return IntPtr.Zero;
                    }

                case WM_DESTROY:
                    QuitarTray(hwnd);
                    S.Salir = 1;
                    W.KillTimer(hwnd, (UIntPtr)ID_TIMER);
                    W.KillTimer(hwnd, (UIntPtr)ID_TIMER_RATON);
                    if (_hook != IntPtr.Zero) { N.UnhookWindowsHookEx(_hook); _hook = IntPtr.Zero; }
                    if (_hAjustes != IntPtr.Zero) W.DestroyWindow(_hAjustes);
                    if (_fuente != IntPtr.Zero) W.DeleteObject(_fuente);
                    if (_fTitulo != IntPtr.Zero) W.DeleteObject(_fTitulo);
                    if (_fTexto != IntPtr.Zero) W.DeleteObject(_fTexto);
                    if (_fPeq != IntPtr.Zero) W.DeleteObject(_fPeq);
                    W.PostQuitMessage(0);
                    return IntPtr.Zero;
            }
            return W.DefWindowProcW(hwnd, msg, wp, lp);
        }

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
                R(AjCfg.MARGEN, Y_TRANSP, w - AjCfg.MARGEN, Y_TRANSP + 22), IZQ);
            DibujarSlider(hdc);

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

        // =====================================================================
        //  ARRANQUE DE LA VENTANA (lo llama Main, en Program.cs)
        // =====================================================================
        public static void Ejecutar()
        {
            S.Init();
            Ini.PrepararRuta();
            Ini.CargarAjustes();
            _bloqueado = Ini.LeerInt("Candado", 0) != 0;     // el candado se recuerda entre sesiones

            // Fuentes (altura negativa = altura de carácter en píxeles)
            _fuente = W.CreateFontW(Cfg.FUENTE_TAM, 0, 0, 0, 600, 0, 0, 0, 1, 0, 0, 5, 0, "Segoe UI");           // widget
            _fTitulo = W.CreateFontW(-AjCfg.FUENTE_TITULO, 0, 0, 0, 700, 0, 0, 0, 1, 0, 0, 5, 0, "Segoe UI");    // título de ajustes
            _fTexto = W.CreateFontW(-AjCfg.FUENTE_TEXTO, 0, 0, 0, 400, 0, 0, 0, 1, 0, 0, 5, 0, "Segoe UI");      // filas de ajustes
            _fPeq = W.CreateFontW(-AjCfg.FUENTE_PEQ, 0, 0, 0, 400, 0, 0, 0, 1, 0, 0, 5, 0, "Segoe UI");          // textos pequeños

            CalcularLayout();

            IntPtr hInst = Inst;
            IntPtr flecha = W.LoadCursorW(IntPtr.Zero, (IntPtr)32512);   // IDC_ARROW

            // Iconos (ventana + bandeja)
            IntPtr iconoGrande = CargarIcono(W.GetSystemMetrics(11));    // SM_CXICON
            IntPtr iconoPeq = CargarIcono(W.GetSystemMetrics(49));       // SM_CXSMICON

            var wc = new WNDCLASS { lpfnWndProc = _procWidget, hInstance = hInst, lpszClassName = "MiWidgetClase", hCursor = flecha, hIcon = iconoGrande };
            W.RegisterClassW(ref wc);

            var wa = new WNDCLASS { lpfnWndProc = _procAjustes, hInstance = hInst, lpszClassName = "MiWidgetAjustes", hCursor = flecha };
            W.RegisterClassW(ref wa);

            // Posición guardada (si sigue dentro de algún monitor) o esquina superior derecha
            int x = Ini.LeerInt("X", int.MinValue), y = Ini.LeerInt("Y", int.MinValue);
            bool valida = false;
            if (x != int.MinValue && y != int.MinValue)
                valida = W.MonitorFromPoint(new POINT(x + _ancho / 2, y + Cfg.ALTO / 2), 0) != IntPtr.Zero;
            if (!valida)
            {
                x = W.GetSystemMetrics(0) - _ancho - Cfg.MARGEN_PANTALLA_DERECHA;
                y = Cfg.MARGEN_PANTALLA_ARRIBA;
            }

            // WS_EX_TOOLWINDOW = NO aparece en la barra de tareas normal (el acceso es el icono de la bandeja)
            uint exWidget = WS_EX_LAYERED | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE | (S.Encima ? WS_EX_TOPMOST : 0);
            _hwnd = W.CreateWindowExW(exWidget, "MiWidgetClase", "MiWidget", WS_POPUP, x, y, _ancho, Cfg.ALTO,
                IntPtr.Zero, IntPtr.Zero, hInst, IntPtr.Zero);
            if (_hwnd == IntPtr.Zero) return;

            if (iconoGrande != IntPtr.Zero) W.Send(_hwnd, WM_SETICON, 1, (long)iconoGrande);
            if (iconoPeq != IntPtr.Zero) W.Send(_hwnd, WM_SETICON, 0, (long)iconoPeq);

            AplicarTransparencia(_hwnd);
            AplicarRegion(_hwnd);
            W.ShowWindow(_hwnd, 4);           // SW_SHOWNOACTIVATE
            ActualizarHook();

            while (W.GetMessageW(out MSG m, IntPtr.Zero, 0, 0) > 0)
            {
                W.TranslateMessage(ref m);
                W.DispatchMessageW(ref m);
            }
        }
    }
}