// =====================================================================
//  widget_events.cs  -  EVENTOS DEL WIDGET: CANDADO, OCULTAR Y CLICS
// =====================================================================
//  QUÉ HAY AQUÍ  (parte de la clase Ventana)
//    Candado y ocultar arriba:
//      AplicarAtravesar ...... deja que los clics atraviesen el widget.
//      AlternarCandado ....... cierra/abre el candado y lo guarda.
//      Ocultar / Revelar ..... pliega el widget a una flecha y lo despliega.
//      AjustarAlBorde ........ pega el widget al borde superior al soltarlo.
//      TickRaton ............. temporizador rápido que vigila el ratón.
//      APantalla, AreaTrabajo, CercaDelBordeSuperior, ZonaIcono: apoyos de lo anterior.
//    MostrarMenu ............. menú de clic derecho y de la bandeja.
//    WndProcWidget ........... recibe todos los mensajes de la ventana:
//                              bandeja, temporizadores, pintado, clics,
//                              arrastre, cambio de medidas, cierre.
//
//  QUÉ HACE
//    Decide qué pasa cuando el usuario toca el widget. Con candado cerrado
//    el widget es fijo y los clics lo atraviesan (solo el candado y el
//    icono del optimizador responden).
//    Con candado abierto se puede mover, usar y, si queda pegado arriba,
//    se oculta solo. Mientras está oculto, deja de medir (hiberna).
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
        //  CANDADO Y OCULTAR ARRIBA
        // =====================================================================
        static RECT Inflar(RECT r, int d) { return R(r.Left - d, r.Top - d, r.Right + d, r.Bottom + d); }

        // Zona del icono del optimizador (coordenadas de la ventana)
        static RECT ZonaIcono()
        {
            int top = (Tema.Alto - Tema.IconoTam) / 2;
            return R(Tema.IconoX, top, Tema.IconoX + Tema.IconoTam, top + Tema.IconoTam);
        }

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
            return r.Top <= a.Top + Tema.Px(Cfg.OCULTAR_DISTANCIA_BORDE);
        }

        // Al soltar el widget cerca del borde superior, se pega al borde
        static void AjustarAlBorde(IntPtr hwnd)
        {
            if (!AreaTrabajo(hwnd, out RECT a)) return;
            W.GetWindowRect(hwnd, out RECT r);
            if (r.Top <= a.Top + Tema.Px(Cfg.OCULTAR_DISTANCIA_BORDE) && r.Top != a.Top)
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

            int fw = Tema.FlechaAncho, fh = Tema.FlechaAlto;
            int x = r.Left + _ancho / 2 - fw / 2;              // la flecha queda centrada sobre el widget
            if (x + fw > a.Right) x = a.Right - fw;
            if (x < a.Left) x = a.Left;

            _oculto = true;
            S.Activo = 0;                                      // oculto = hibernando
            W.KillTimer(hwnd, (UIntPtr)ID_TIMER);              // sin lecturas ni repintado mientras está oculto
            N.SetWindowPos(hwnd, IntPtr.Zero, x, a.Top, fw, fh, N.SWP_NOZORDER | N.SWP_NOACTIVATE);
            N.SetWindowRgn(hwnd, N.CreateRoundRectRgn(0, -fh, fw + 1, fh + 1, 14, 14), true);   // solo se redondean las esquinas de abajo
            Dibujar(hwnd);
        }

        // Despliega el widget en su posición real y reanuda las mediciones
        static void Revelar(IntPtr hwnd)
        {
            if (!_oculto) return;
            _oculto = false;
            _fueraDesde = 0;
            N.SetWindowPos(hwnd, IntPtr.Zero, _xReal, _yReal, _ancho, Tema.Alto, N.SWP_NOZORDER | N.SWP_NOACTIVATE);
            AplicarTamano(hwnd);                               // recalcula ancho, región y guarda la posición
            Locales.ReiniciarCpu();
            Locales.Actualizar();
            W.SetTimer(hwnd, (UIntPtr)ID_TIMER, (uint)Cfg.INTERVALO_DATOS_MS, IntPtr.Zero);   // se reanuda el temporizador de datos
            S.Activo = 1;
            Dibujar(hwnd);
        }

        static void AlternarCandado(IntPtr hwnd)
        {
            _bloqueado = !_bloqueado;
            Ini.GuardarInt("Candado", _bloqueado ? 1 : 0);
            if (_bloqueado && _hAjustes != IntPtr.Zero) W.DestroyWindow(_hAjustes);
            _fueraDesde = 0;
            Dibujar(hwnd);
        }

        // ---------- Siempre encima (también sobre juegos) ----------
        const uint WM_REAFIRMAR = WM_APP + 6;
        delegate void WinEventDel(IntPtr hook, uint evento, IntPtr hwnd, int idObjeto, int idHijo, uint hilo, uint tiempo);
        [DllImport("user32.dll")] static extern IntPtr SetWinEventHook(uint min, uint max, IntPtr modulo, WinEventDel proc, uint pid, uint hilo, uint flags);
        [DllImport("user32.dll")] static extern bool UnhookWinEvent(IntPtr hook);
        static WinEventDel _winEventProc;      // referencia para que el GC no recoja el delegado
        static IntPtr _hookPrimerPlano;

        // Sube el widget al tope de las ventanas "siempre encima" sin quitarle el foco a nadie
        static void SubirEncima(IntPtr hwnd)
        {
            N.SetWindowPos(hwnd, N.HWND_TOPMOST, 0, 0, 0, 0, N.SWP_NOMOVE | N.SWP_NOSIZE | N.SWP_NOACTIVATE);
        }

        // ¿La ventana en primer plano ocupa todo un monitor? (un juego en pantalla completa o sin bordes)
        static bool PrimerPlanoPantallaCompleta()
        {
            IntPtr f = N.GetForegroundWindow();
            if (f == IntPtr.Zero || f == _hwnd) return false;
            W.GetWindowRect(f, out RECT r);
            var mi = new MONITORINFO { cbSize = (uint)Marshal.SizeOf<MONITORINFO>() };
            if (!W.GetMonitorInfoW(W.MonitorFromWindow(f, 2), ref mi)) return false;
            return r.Left <= mi.rcMonitor.Left && r.Top <= mi.rcMonitor.Top && r.Right >= mi.rcMonitor.Right && r.Bottom >= mi.rcMonitor.Bottom;
        }

        // "Ocultar iconos": detecta qué iconos tienen el ratón cerca y repinta solo cuando cambia
        static void ActualizarIconosCerca(IntPtr hwnd, POINT c)
        {
            int d = Tema.IconosDistancia, m = 0;
            if (En(Inflar(APantalla(hwnd, ZonaIcono()), d), c.X, c.Y)) m |= IC_OPT;
            if (En(Inflar(APantalla(hwnd, _zonaEngranaje), d), c.X, c.Y)) m |= IC_ENG;
            if (En(Inflar(APantalla(hwnd, _zonaCandado), d), c.X, c.Y)) m |= IC_CAN;
            if (m != _iconosCerca)
            {
                _iconosCerca = m;
                Dibujar(hwnd);
            }
        }

        // Temporizador rápido: con candado cerrado decide si los clics atraviesan o no;
        // con candado abierto oculta/muestra el widget según el ratón.
        static void TickRaton(IntPtr hwnd)
        {
            W.GetCursorPos(out POINT c);

            if (Tema.OcultarIconos && !_oculto) ActualizarIconosCerca(hwnd, c);

            if (_bloqueado)
            {
                // Solo el candado y el icono del optimizador reciben clics; el resto del widget los deja pasar
                bool sobreActivo = En(APantalla(hwnd, _zonaCandado), c.X, c.Y)
                                || En(APantalla(hwnd, ZonaIcono()), c.X, c.Y);
                if (sobreActivo == _atravesar)
                {
                    _atravesar = !sobreActivo;
                    AplicarAtravesar(hwnd);
                }
                return;
            }

            if (_atravesar) { _atravesar = false; AplicarAtravesar(hwnd); }   // candado abierto: la ventana vuelve a recibir clics

            if (_oculto)
            {
                // Acercar el ratón a la flecha despliega el widget
                W.GetWindowRect(hwnd, out RECT f);
                if (En(Inflar(f, Tema.Px(Cfg.FLECHA_ZONA_EXTRA)), c.X, c.Y)) Revelar(hwnd);
                return;
            }

            // Visible y desbloqueado: si está pegado arriba y el ratón se aleja, se oculta
            if (_moviendo || _optimizando || _hAjustes != IntPtr.Zero || !CercaDelBordeSuperior(hwnd))
            {
                _fueraDesde = 0;
                return;
            }
            W.GetWindowRect(hwnd, out RECT w);
            if (En(Inflar(w, Tema.Px(6)), c.X, c.Y)) _fueraDesde = 0;
            else if (_fueraDesde == 0) _fueraDesde = Environment.TickCount64;
            else if (Environment.TickCount64 - _fueraDesde >= Cfg.OCULTAR_RETARDO_MS)
            {
                _fueraDesde = 0;
                Ocultar(hwnd);
            }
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

                    // Aviso inmediato cuando cambia la ventana en primer plano (un juego que arranca o toma el foco)
                    IntPtr miHwnd = hwnd;
                    _winEventProc = (_h1, _e1, _w1, _o1, _c1, _t1, _m1) => { W.PostMessageW(miHwnd, WM_REAFIRMAR, IntPtr.Zero, IntPtr.Zero); };
                    _hookPrimerPlano = SetWinEventHook(0x0003 /*EVENT_SYSTEM_FOREGROUND*/, 0x0003, IntPtr.Zero, _winEventProc, 0, 0, 0 /*OUTOFCONTEXT*/);
                    return IntPtr.Zero;

                case WM_REAFIRMAR:
                    if (S.Encima && !_moviendo && !_oculto)
                    {
                        _rafagaHasta = Environment.TickCount64 + Cfg.ENCIMA_RAFAGA_MS;
                        _ultimoTopmost = Environment.TickCount64;
                        SubirEncima(hwnd);
                    }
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

                            // Siempre encima: otras ventanas "encima" (p. ej. un juego) pueden tapar al widget; se reafirma cada 0,5 s,
                            // y más rápido si hay una ventana a pantalla completa o si acaba de cambiar la ventana en primer plano
                            if (S.Encima && !_moviendo)
                            {
                                long ahora = Environment.TickCount64;
                                long intervalo = (ahora < _rafagaHasta || PrimerPlanoPantallaCompleta()) ? Cfg.ENCIMA_INTERVALO_JUEGO_MS : Cfg.ENCIMA_INTERVALO_MS;
                                if (ahora - _ultimoTopmost > intervalo)
                                {
                                    _ultimoTopmost = ahora;
                                    SubirEncima(hwnd);
                                }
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
                                    Dibujar(hwnd);

                                return IntPtr.Zero;
                            }
                        }

                        Locales.Actualizar();
                        if (ActualizarSensores()) cambioTamano = true;   // un sensor se dio por "no disponible" (o volvió): recalcular el ancho

                        // Si desapareció el mensaje, recalcular y aplicar el ancho.
                        if (cambioTamano)
                            AplicarTamano(hwnd);
                        else
                            Dibujar(hwnd);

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
                        Dibujar(hwnd);
                    }
                    return IntPtr.Zero;

                case WM_PAINT:
                    {
                        IntPtr hdc = W.BeginPaint(hwnd, out PAINTSTRUCT ps);
                        Dibujar(hwnd);      // se envía con UpdateLayeredWindow; hdc solo valida la zona
                        W.EndPaint(hwnd, ref ps);
                        return IntPtr.Zero;
                    }

                case WM_ERASEBKGND:
                    return (IntPtr)1;

                case 0x02E0:   // WM_DPICHANGED: el widget pasó a un monitor con otra escala (o se cambió la escala de Windows)
                    {
                        int nuevo = LO(wp);
                        if (nuevo >= 96 && nuevo != Tema.Dpi)
                        {
                            Tema.Dpi = nuevo;
                            if (_hAjustes != IntPtr.Zero) W.DestroyWindow(_hAjustes);   // se reabre ya con la escala nueva
                            AplicarEscala();                                            // fuente, medidas y tamaño de la ventana
                        }
                        return IntPtr.Zero;
                    }

                case WM_NCHITTEST:
                    {
                        // Oculto: toda la flecha es "clic".
                        // Candado e icono del optimizador: siempre son "clic" (también con candado cerrado).
                        // Con candado cerrado el resto del widget no existe para el ratón.
                        // Candado abierto: el engranaje también es "clic"; el resto sirve para arrastrar.
                        if (_oculto) return (IntPtr)HTCLIENT;
                        var p = new POINT((short)LO(lp), (short)HI(lp));
                        W.ScreenToClient(hwnd, ref p);
                        if (En(_zonaCandado, p.X, p.Y)) return (IntPtr)HTCLIENT;
                        if (En(ZonaIcono(), p.X, p.Y)) return (IntPtr)HTCLIENT;
                        if (_bloqueado) return (IntPtr)HTTRANSPARENT;
                        if (En(_zonaEngranaje, p.X, p.Y)) return (IntPtr)HTCLIENT;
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
                        if (_oculto) Revelar(hwnd);
                        else if (En(_zonaCandado, x, y)) AlternarCandado(hwnd);
                        else if (En(ZonaIcono(), x, y)) IniciarOptimizacion(hwnd);   // funciona con o sin candado
                        else if (_bloqueado) { /* candado cerrado: lo demás no responde */ }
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
                    Dibujar(hwnd);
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
                    if (_hookPrimerPlano != IntPtr.Zero) { UnhookWinEvent(_hookPrimerPlano); _hookPrimerPlano = IntPtr.Zero; }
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
    }
}