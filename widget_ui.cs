// =====================================================================
//  widget_ui.cs  -  NÚCLEO DE LA VENTANA DEL WIDGET
// =====================================================================
//  QUÉ HAY AQUÍ  (parte de la clase Ventana)
//    - Constantes de mensajes y estilos de Windows.
//    - Campos de estado de la ventana (tamaño, zonas de clic, bandeja...).
//    - Utilidades: LO, HI, En, R, Inst, FormatoTam, GuardarPosicion.
//    - Iconos: IconoDelExe, CargarIcono.
//    - Bandeja del sistema: AgregarTray, QuitarTray.
//    - Gancho de la tecla Windows: HookTeclado, ActualizarHook.
//    - Siempre encima reforzado para juegos: EstaArriba, ReafirmarEncima,
//      ActualizarVigilanciaEncima, QuitarVigilanciaEncima.
//    - Medidas: CalcularLayout, AplicarTransparencia, AplicarRegion, AplicarTamano,
//      AplicarEscala y CrearFuenteWidget (tamaño general elegido en Ajustes avanzados).
//    - WidgetVisible (¿lo tapa otra ventana?, para hibernar).
//    - IniciarOptimizacion: lanza la limpieza en un hilo (la limpieza en sí
//      está en memory_cleaner.cs).
//    - Ejecutar: arranque del programa (crea fuentes y ventanas, abre el
//      bucle de mensajes). Lo llama Main, en main.cs.
//
//  QUÉ HACE
//    Prepara y mantiene la ventana: calcula su ancho según los datos que
//    se muestran, aplica transparencia y esquinas redondeadas, y la deja
//    lista para que widget_draw.cs la dibuje y widget_events.cs la atienda.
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
        const int ID_TIMER_ENCIMA = 3;           // vigila el orden de ventanas (siempre encima)
        const int INTERVALO_ENCIMA_MS = 100;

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

        // bandeja del sistema
        static uint _msgTaskbar;          // mensaje que Windows envía cuando el Explorador se reinicia
        static IntPtr _iconoTray;
        static bool _trayOk;              // ¿se pudo poner el icono en la bandeja?
        static int _reintentosTray;
        static long _ultimoTray;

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
                szTip = "ClearSys_widget V" + Info.Version,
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
        //  SIEMPRE ENCIMA REFORZADO (juegos y simuladores)
        //  >>> Antes se reafirmaba "encima" cada 0,5 s sin saber si estaba tapado.
        //  >>> Ahora: se reacciona al instante cuando cambia la ventana activa
        //      (SetWinEventHook) y además se vigila cada 100 ms. Solo se sube el
        //      widget si hay otra ventana visible por encima.
        //  >>> No funciona con pantalla completa EXCLUSIVA de DirectX: el juego
        //      debe estar en "Ventana sin bordes" (Borderless).
        // =====================================================================
        static IntPtr _hookForeground = IntPtr.Zero, _hookMinimizar = IntPtr.Zero;

        delegate void WinEventDelegate(IntPtr hook, uint evento, IntPtr hwnd, int idObjeto, int idHijo, uint hilo, uint tiempo);
        static WinEventDelegate _winEventProc;    // referencia para que el GC no lo recoja

        static class EncimaApi
        {
            [DllImport("user32.dll")] public static extern IntPtr SetWinEventHook(uint min, uint max, IntPtr hmod, WinEventDelegate proc, uint pid, uint tid, uint flags);
            [DllImport("user32.dll")] public static extern bool UnhookWinEvent(IntPtr hook);
            [DllImport("user32.dll")] public static extern IntPtr GetWindow(IntPtr hwnd, uint cmd);
            [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr hwnd);
            [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr hwnd);
            [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr hwnd, IntPtr despuesDe, int x, int y, int cx, int cy, uint flags);
        }

        // ¿Está el widget por encima de todas las ventanas visibles?
        static bool EstaArriba(IntPtr hwnd)
        {
            const uint GW_HWNDPREV = 3;
            for (IntPtr h = EncimaApi.GetWindow(hwnd, GW_HWNDPREV); h != IntPtr.Zero; h = EncimaApi.GetWindow(h, GW_HWNDPREV))
            {
                if (h == _hAjustes) continue;                                   // la ventana de ajustes puede estar encima
                if (!EncimaApi.IsWindowVisible(h) || EncimaApi.IsIconic(h)) continue;
                return false;
            }
            return true;
        }

        // Si algo lo tapa, lo vuelve a poner arriba del todo (sin quitarle el foco al juego)
        static void ReafirmarEncima(IntPtr hwnd)
        {
            if (!S.Encima || _moviendo || hwnd == IntPtr.Zero) return;
            if (EstaArriba(hwnd)) return;
            const uint NOSIZE = 0x1, NOMOVE = 0x2, NOACTIVATE = 0x10, SHOWWINDOW = 0x40, NOOWNERZORDER = 0x200;
            EncimaApi.SetWindowPos(hwnd, (IntPtr)(-1) /*HWND_TOPMOST*/, 0, 0, 0, 0, NOSIZE | NOMOVE | NOACTIVATE | SHOWWINDOW | NOOWNERZORDER);
        }

        // Windows lo llama al cambiar la ventana activa o al restaurar una ventana (justo cuando se abre un juego)
        static void AlCambiarVentanaActiva(IntPtr hook, uint evento, IntPtr h, int idObjeto, int idHijo, uint hilo, uint tiempo)
        {
            ReafirmarEncima(_hwnd);
        }

        // Activa o desactiva la vigilancia según la opción "siempre encima"
        static void ActualizarVigilanciaEncima()
        {
            if (_hwnd == IntPtr.Zero) return;
            if (S.Encima)
            {
                if (_winEventProc == null) _winEventProc = AlCambiarVentanaActiva;
                const uint EVENT_SYSTEM_FOREGROUND = 0x0003, EVENT_SYSTEM_MINIMIZEEND = 0x0017, WINEVENT_OUTOFCONTEXT = 0;
                if (_hookForeground == IntPtr.Zero)
                    _hookForeground = EncimaApi.SetWinEventHook(EVENT_SYSTEM_FOREGROUND, EVENT_SYSTEM_FOREGROUND, IntPtr.Zero, _winEventProc, 0, 0, WINEVENT_OUTOFCONTEXT);
                if (_hookMinimizar == IntPtr.Zero)
                    _hookMinimizar = EncimaApi.SetWinEventHook(EVENT_SYSTEM_MINIMIZEEND, EVENT_SYSTEM_MINIMIZEEND, IntPtr.Zero, _winEventProc, 0, 0, WINEVENT_OUTOFCONTEXT);
                W.SetTimer(_hwnd, (UIntPtr)ID_TIMER_ENCIMA, (uint)INTERVALO_ENCIMA_MS, IntPtr.Zero);
            }
            else
            {
                QuitarVigilanciaEncima();
            }
        }

        static void QuitarVigilanciaEncima()
        {
            if (_hookForeground != IntPtr.Zero) { EncimaApi.UnhookWinEvent(_hookForeground); _hookForeground = IntPtr.Zero; }
            if (_hookMinimizar != IntPtr.Zero) { EncimaApi.UnhookWinEvent(_hookMinimizar); _hookMinimizar = IntPtr.Zero; }
            if (_hwnd != IntPtr.Zero) W.KillTimer(_hwnd, (UIntPtr)ID_TIMER_ENCIMA);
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

            int x = Tema.TextoXInicio;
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

                x += sz.cx + Tema.EspacioItems;
                alguno = true;
            }

            // Ancho ocupado por los elementos visibles.
            int finItems = alguno
                ? x - Tema.EspacioItems
                : Tema.TextoXInicio;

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
                Tema.TextoXInicio + anchoMensaje
            );

            // Añadir el espacio del engranaje y sus márgenes.
            _ancho = finContenido
                   + Tema.EspacioAntesEngranaje
                   + Tema.CandadoTam
                   + Tema.EspacioBotones
                   + Tema.EngranajeTam
                   + Tema.EngranajeMargenDerecho;

            // Posición del engranaje: pegado a la derecha y centrado verticalmente.
            int gx = _ancho
                   - Tema.EngranajeMargenDerecho
                   - Tema.EngranajeTam;

            int gy = (Tema.Alto - Tema.EngranajeTam) / 2;

            _zonaEngranaje = R(
                gx,
                gy,
                gx + Tema.EngranajeTam,
                gy + Tema.EngranajeTam
            );

            // Candado: a la izquierda del engranaje
            int kx = gx - Tema.EspacioBotones - Tema.CandadoTam;
            int ky = (Tema.Alto - Tema.CandadoTam) / 2;
            _zonaCandado = R(kx, ky, kx + Tema.CandadoTam, ky + Tema.CandadoTam);
        }

        // La transparencia ya no usa SetLayeredWindowAttributes (una sola para todo): ahora se aplica
        // por píxel al dibujar -> fondo/contorno: S.TranspPct | texto e iconos: Tema.TranspTexto.
        // Ver Dibujar y la clase Capa en widget_draw.cs.
        static void AplicarTransparencia(IntPtr hwnd)
        {
            Dibujar(hwnd);
        }

        // Fuente del widget: su tamaño sigue la escala elegida en Ajustes avanzados
        static void CrearFuenteWidget()
        {
            // calidad 4 = ANTIALIASED: evita franjas de color (ClearType) sobre un fondo transparente
            IntPtr nueva = W.CreateFontW(Tema.FuenteTam, 0, 0, 0, 600, 0, 0, 0, 1, 0, 0, 4, 0, "Segoe UI");
            if (_fuente != IntPtr.Zero) W.DeleteObject(_fuente);
            _fuente = nueva;
        }

        // Aplica un nuevo tamaño general: fuente, medidas, ventana y dibujo
        static void AplicarEscala()
        {
            CrearFuenteWidget();
            AplicarTamano(_hwnd);
        }

        // Redondeo del widget (Cfg.RADIO_ESQUINAS)
        static void AplicarRegion(IntPtr hwnd)
        {
            N.SetWindowRgn(hwnd, N.CreateRoundRectRgn(0, 0, _ancho + 1, Tema.Alto + 1, Tema.Radio, Tema.Radio), true);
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
            N.SetWindowPos(hwnd, IntPtr.Zero, x, y, _ancho, Tema.Alto, N.SWP_NOZORDER | N.SWP_NOACTIVATE);
            AplicarRegion(hwnd);
            Dibujar(hwnd);
            GuardarPosicion();
        }


        // ¿Se ve el widget o lo tapa otra ventana? (para hibernar)
        static bool WidgetVisible(IntPtr hwnd)
        {
            if (!N.IsWindowVisible(hwnd) || N.IsIconic(hwnd)) return false;
            W.GetWindowRect(hwnd, out RECT r);
            int ys = (r.Top + r.Bottom) / 2;
            POINT[] pts = { new POINT(r.Left + Tema.Alto / 2, ys), new POINT((r.Left + r.Right) / 2, ys), new POINT(r.Right - Tema.Alto / 2, ys) };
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
        //  ARRANQUE DE LA VENTANA (lo llama Main, en Program.cs)
        // =====================================================================
        public static void Ejecutar()
        {
            S.Init();
            Ini.PrepararRuta();
            Ini.CargarAjustes();
            Tema.Cargar();                                   // tamaño, colores y transparencia de texto e iconos
            _bloqueado = Ini.LeerInt("Candado", 0) != 0;     // el candado se recuerda entre sesiones

            // Fuentes (altura negativa = altura de carácter en píxeles)
            CrearFuenteWidget();                                                                                  // widget (su tamaño sigue la escala)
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
                valida = W.MonitorFromPoint(new POINT(x + _ancho / 2, y + Tema.Alto / 2), 0) != IntPtr.Zero;
            if (!valida)
            {
                x = W.GetSystemMetrics(0) - _ancho - Cfg.MARGEN_PANTALLA_DERECHA;
                y = Cfg.MARGEN_PANTALLA_ARRIBA;
            }

            // WS_EX_TOOLWINDOW = NO aparece en la barra de tareas normal (el acceso es el icono de la bandeja)
            uint exWidget = WS_EX_LAYERED | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE | (S.Encima ? WS_EX_TOPMOST : 0);
            _hwnd = W.CreateWindowExW(exWidget, "MiWidgetClase", "MiWidget", WS_POPUP, x, y, _ancho, Tema.Alto,
                IntPtr.Zero, IntPtr.Zero, hInst, IntPtr.Zero);
            if (_hwnd == IntPtr.Zero) return;

            if (iconoGrande != IntPtr.Zero) W.Send(_hwnd, WM_SETICON, 1, (long)iconoGrande);
            if (iconoPeq != IntPtr.Zero) W.Send(_hwnd, WM_SETICON, 0, (long)iconoPeq);

            AplicarTransparencia(_hwnd);
            AplicarRegion(_hwnd);
            W.ShowWindow(_hwnd, 4);           // SW_SHOWNOACTIVATE
            ActualizarHook();
            ActualizarVigilanciaEncima();     // siempre encima reforzado (juegos)

            while (W.GetMessageW(out MSG m, IntPtr.Zero, 0, 0) > 0)
            {
                W.TranslateMessage(ref m);
                W.DispatchMessageW(ref m);
            }
        }
    }
}