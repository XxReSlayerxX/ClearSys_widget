// =====================================================================
//  widget_config.cs  -  CONFIGURACIÓN DEL INTERFAZ Y VENTANA DE AJUSTES
// =====================================================================
//  QUÉ HAY AQUÍ
//    Cfg ............ medidas, colores y tiempos del widget principal.
//    AjCfg .......... medidas y colores de la ventana de ajustes.
//    Tema ........... tamaño, colores y transparencia de texto e iconos
//                      (lo que el usuario elige en Ajustes avanzados).
//    Ventana (parte) . la ventana de ajustes completa: posiciones, dibujo
//                      de interruptores y barras, clics y su WndProc.
//
//  QUÉ HACE
//    Es el único sitio donde se cambia el aspecto "a mano": tamaño, colores,
//    redondeo, tiempos de ocultar, etc. Debajo de las clases de configuración
//    está el código que abre, dibuja y atiende la ventana de ajustes
//    (mostrar/ocultar datos, "Mantener encima" y el desplegable "Ajustes
//    avanzados": tamaño, colores y las dos transparencias).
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

        public const int TRANSPARENCIA_INICIAL = 33;     // transparencia del fondo/contorno (%)
        public const int TRANSPARENCIA_MAXIMA = 100;     // máximo de la transparencia del fondo/contorno (%): 100 = desaparece del todo
        public const int TRANSPARENCIA_TEXTO_MAXIMA = 80; // máximo de la transparencia de texto e iconos (%)
        public const int TRANSPARENCIA_TEXTO_INICIAL = 0; // transparencia de texto e iconos (%)

        // Tamaño general del widget (% de las medidas de abajo). Lo cambia el usuario en Ajustes avanzados.
        public const int ESCALA_MINIMA = 70;
        public const int ESCALA_MAXIMA = 160;
        public const int ESCALA_INICIAL = 100;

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
        // ---- Contorno del texto (negro, alrededor de las letras) ----
        public const int ICONOS_DISTANCIA = 14;          // con "Ocultar iconos": a qué distancia (px a 100 %) del icono aparece al acercar el ratón
        public const int CONTORNO_TEXTO = 1;             // GROSOR en píxeles a tamaño 100 % (0 = sin contorno). 1 es el mínimo posible
        public const int CONTORNO_FUERZA = 60;          // FUERZA del contorno (%): bájala (p. ej. 60) para que se vea más fino/suave

        public static readonly int COLOR_FONDO = Rgb(0, 0, 0);
        public static readonly int COLOR_TEXTO = Rgb(255, 255, 255);
        public static readonly int COLOR_TEXTO_APAGADO = Rgb(150, 150, 150);
        public static readonly int COLOR_CONTORNO_TEXTO = Rgb(0, 0, 0);   // color del contorno del texto
        public static readonly int COLOR_TEMP_ALTA = Rgb(255, 90, 90);
        public static readonly int COLOR_ICONO = Rgb(80, 170, 255);
        public static readonly int COLOR_ICONO_OCUPADO = Rgb(255, 180, 60);
        public static readonly int COLOR_RAYO = Rgb(0, 0, 0);
        public static readonly int COLOR_ENGRANAJE = Rgb(200, 200, 200);
        // (ya no se usan: el candado toma el color de iconos que elige el usuario)
        public static readonly int COLOR_CANDADO_ABIERTO = Rgb(200, 200, 200);
        public static readonly int COLOR_CANDADO_CERRADO = Rgb(255, 180, 60);

        public const int UMBRAL_TEMP_ALTA = 80;
        public const int INTERVALO_DATOS_MS = 1000;
        public const int MENSAJE_DURACION_MS = 5000;
        public const bool ENCIMA_INICIAL = true;
        public const int ENCIMA_INTERVALO_MS = 500;        // cada cuánto se reafirma "siempre encima"
        public const int ENCIMA_INTERVALO_JUEGO_MS = 150;  // lo mismo cuando hay una ventana a pantalla completa (un juego) en primer plano
        public const int ENCIMA_RAFAGA_MS = 3000;          // al cambiar la ventana en primer plano se reafirma rápido durante este tiempo
        public const int SENSOR_ESPERA_MS = 15000;         // sensor de temperatura activado sin ninguna lectura durante este tiempo = "no disponible"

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

        // ---- Ajustes avanzados (desplegable) ----
        public const int AVANZ_FILA_ALTO = 30;       // alto de la fila "Ajustes avanzados" (la que lleva la flecha)
        public const int AVANZ_ETIQUETA_ALTO = 20;   // alto del texto sobre cada barra
        public const int AVANZ_BLOQUE_ALTO = AVANZ_ETIQUETA_ALTO + SLIDER_ZONA_ALTO + 2;   // etiqueta + barra
        public const int AVANZ_COLOR_ALTO = 32;      // alto de cada fila de colores
        public const int COLOR_BOLA = 20;            // diámetro de cada muestra de color
        public const int COLOR_ETIQUETA_ANCHO = 62;  // ancho reservado al nombre ("Texto", "Iconos")
        public const int VERSION_ALTO = 18;          // alto de la línea de versión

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
    //  TEMA DEL USUARIO (Ajustes > Ajustes avanzados)
    //    - Escala: tamaño general del widget (ventana, texto e iconos).
    //    - ColorTexto / ColorIconos: colores elegidos (sin rojo: el rojo queda
    //      reservado para las alertas de temperatura alta).
    //    - TranspTexto: transparencia de texto e iconos (%).
    //    - La transparencia del fondo/contorno es S.TranspPct (ya existía).
    //  Se guardan en el .ini con Ini.GuardarInt (Tema.Guardar) y se leen al
    //  arrancar (Tema.Cargar).
    //  Las medidas "escaladas" salen de las constantes de Cfg multiplicadas por
    //  la escala; el resto del programa lee Tema.Alto, Tema.IconoTam, etc.
    // =====================================================================
    static class Tema
    {
        public static int Escala = Cfg.ESCALA_INICIAL;
        public static int TranspTexto = Cfg.TRANSPARENCIA_TEXTO_INICIAL;
        public static int ColorTexto = Cfg.COLOR_TEXTO;
        public static int ColorIconos = Cfg.COLOR_ICONO;

        // Colores principales a elegir (el rojo no está: se usa solo para las alertas)
        public static readonly int[] Paleta =
        {
            Cfg.Rgb(255, 255, 255),   // blanco
            Cfg.Rgb(200, 200, 200),   // gris claro
            Cfg.Rgb(80, 170, 255),    // azul
            Cfg.Rgb(0, 220, 220),     // cian
            Cfg.Rgb(80, 220, 120),    // verde
            Cfg.Rgb(255, 220, 60),    // amarillo
            Cfg.Rgb(255, 150, 50),    // naranja
            Cfg.Rgb(180, 120, 255),   // morado
        };

        // Escala de pantalla de Windows (96 = 100 %, 120 = 125 %, 144 = 150 %...). La fija Ventana al arrancar y al cambiar de monitor.
        public static int Dpi = 96;
        public static int Px(int v) { return (int)Math.Round(v * Dpi / 96.0); }          // píxeles "de diseño" (a 96 dpi) -> píxeles reales
        public static int Logico(int v) { return (int)Math.Round(v * 96.0 / Dpi); }      // píxeles reales -> píxeles "de diseño"

        static int E(int v) { return Math.Max(1, (int)Math.Round(v * Escala / 100.0 * Dpi / 96.0)); }

        // ---- Medidas del widget ya escaladas ----
        public static int Alto { get { return E(Cfg.ALTO); } }
        public static int Radio { get { return E(Cfg.RADIO_ESQUINAS); } }
        public static int IconoX { get { return E(Cfg.ICONO_X); } }
        public static int IconoTam { get { return E(Cfg.ICONO_TAM); } }
        public static int EngranajeTam { get { return E(Cfg.ENGRANAJE_TAM); } }
        public static int EngranajeMargenDerecho { get { return E(Cfg.ENGRANAJE_MARGEN_DERECHO); } }
        public static int CandadoTam { get { return E(Cfg.CANDADO_TAM); } }
        public static int EspacioBotones { get { return E(Cfg.ESPACIO_ENTRE_BOTONES); } }
        public static int TextoXInicio { get { return E(Cfg.TEXTO_X_INICIO); } }
        public static int EspacioItems { get { return E(Cfg.ESPACIO_ENTRE_ITEMS); } }
        public static int EspacioAntesEngranaje { get { return E(Cfg.ESPACIO_ANTES_ENGRANAJE); } }
        public static int FuenteTam { get { return E(Cfg.FUENTE_TAM); } }
        public static bool OcultarIconos;                                  // "Ocultar iconos" (Ajustes): solo se ven cerca del ratón
        public static int IconosDistancia { get { return E(Cfg.ICONOS_DISTANCIA); } }
        public static int ContornoTexto { get { return Cfg.CONTORNO_TEXTO <= 0 ? 0 : E(Cfg.CONTORNO_TEXTO); } }
        public static int FlechaAncho { get { return E(Cfg.FLECHA_ANCHO); } }
        public static int FlechaAlto { get { return E(Cfg.FLECHA_ALTO); } }
        public static int TextoAjusteY { get { return (int)Math.Round(Cfg.TEXTO_AJUSTE_Y * Escala / 100.0 * Dpi / 96.0); } }   // puede ser 0

        // Mezcla dos colores (COLORREF): pctA % del primero + el resto del segundo
        public static int Mezclar(int a, int b, int pctA)
        {
            int r = ((a & 255) * pctA + (b & 255) * (100 - pctA)) / 100;
            int g = (((a >> 8) & 255) * pctA + ((b >> 8) & 255) * (100 - pctA)) / 100;
            int bl = (((a >> 16) & 255) * pctA + ((b >> 16) & 255) * (100 - pctA)) / 100;
            return Cfg.Rgb(r, g, bl);
        }

        static int Limitar(int v, int min, int max) { return v < min ? min : (v > max ? max : v); }

        public static void Cargar()
        {
            Escala = Limitar(Ini.LeerInt("Escala", Cfg.ESCALA_INICIAL), Cfg.ESCALA_MINIMA, Cfg.ESCALA_MAXIMA);
            TranspTexto = Limitar(Ini.LeerInt("TranspTexto", Cfg.TRANSPARENCIA_TEXTO_INICIAL), 0, Cfg.TRANSPARENCIA_TEXTO_MAXIMA);
            ColorTexto = Ini.LeerInt("ColorTexto", Cfg.COLOR_TEXTO) & 0xFFFFFF;
            ColorIconos = Ini.LeerInt("ColorIconos", Cfg.COLOR_ICONO) & 0xFFFFFF;
            OcultarIconos = Ini.LeerInt("OcultarIconos", 0) == 1;
        }

        public static void Guardar()
        {
            Ini.GuardarInt("Escala", Escala);
            Ini.GuardarInt("TranspTexto", TranspTexto);
            Ini.GuardarInt("ColorTexto", ColorTexto);
            Ini.GuardarInt("ColorIconos", ColorIconos);
            Ini.GuardarInt("OcultarIconos", OcultarIconos ? 1 : 0);
        }
    }

    static partial class Ventana
    {
        // ---------- Posiciones verticales de la ventana de ajustes (calculadas desde AjCfg) ----------
        // Son propiedades y no constantes porque la ventana cambia de alto al abrir/cerrar "Ajustes avanzados".
        static int Y_ENCIMA { get { return AjCfg.LISTA_Y + It.N * AjCfg.FILA_ALTO + 8; } }       // fila "Mantener encima"
        static int Y_DESC { get { return Y_ENCIMA + AjCfg.FILA_ALTO + 2; } }                     // texto explicativo
        static int Y_ICONOS { get { return Y_DESC + AjCfg.DESC_ALTO + 4; } }                     // fila "Ocultar iconos"
        static int Y_AVANZ { get { return Y_ICONOS + AjCfg.FILA_ALTO + 4; } }                    // fila "Ajustes avanzados"
        static int Y_AV_INICIO { get { return Y_AVANZ + AjCfg.AVANZ_FILA_ALTO + 4; } }           // primer bloque (si está abierto)
        static int Y_BLOQUE(int i) { return Y_AV_INICIO + i * AjCfg.AVANZ_BLOQUE_ALTO; }         // barras: 0 tamaño, 1 fondo, 2 texto
        static int Y_COLOR(int i) { return Y_AV_INICIO + 3 * AjCfg.AVANZ_BLOQUE_ALTO + i * AjCfg.AVANZ_COLOR_ALTO; }   // colores: 0 texto, 1 iconos
        static int Y_VERSION { get { return (_avanzado ? Y_COLOR(2) : Y_AVANZ + AjCfg.AVANZ_FILA_ALTO) + 6; } }
        static int ALTO_AJUSTES { get { return Y_VERSION + AjCfg.VERSION_ALTO + AjCfg.MARGEN + AjCfg.ALTO_EXTRA; } }   // alto total
        // La ventana de ajustes se diseña en píxeles a 96 dpi (AjCfg) y se dibuja escalada. Tamaño real de la ventana:
        static int AnchoAjPx { get { return Tema.Px(AjCfg.ANCHO); } }
        static int AltoAjPx { get { return Tema.Px(ALTO_AJUSTES); } }

        [DllImport("gdi32.dll")] static extern int SetMapMode(IntPtr hdc, int modo);
        [DllImport("gdi32.dll")] static extern bool SetWindowExtEx(IntPtr hdc, int x, int y, IntPtr tam);
        [DllImport("gdi32.dll")] static extern bool SetViewportExtEx(IntPtr hdc, int x, int y, IntPtr tam);

        // estado de la ventana de ajustes
        static bool _avanzado;        // desplegable "Ajustes avanzados" abierto
        static int _slider = -1;      // barra que se está arrastrando (-1 = ninguna)
        static long _cerradoEn;       // cuándo se cerró (evita reabrir en el mismo clic)

        // Barras del desplegable
        const int SL_ESCALA = 0, SL_FONDO = 1, SL_TEXTO = 2;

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
        static RECT RectIconos() { return R(AjCfg.MARGEN, Y_ICONOS, AjCfg.ANCHO - AjCfg.MARGEN, Y_ICONOS + AjCfg.FILA_ALTO); }
        static RECT RectAvanz() { return R(AjCfg.MARGEN, Y_AVANZ, AjCfg.ANCHO - AjCfg.MARGEN, Y_AVANZ + AjCfg.AVANZ_FILA_ALTO); }

        static RECT RectSlider(int i)
        {
            int m = AjCfg.SLIDER_BOLA / 2, y = Y_BLOQUE(i) + AjCfg.AVANZ_ETIQUETA_ALTO;
            return R(AjCfg.MARGEN - m, y, AjCfg.ANCHO - AjCfg.MARGEN + m, y + AjCfg.SLIDER_ZONA_ALTO);
        }

        // Muestra de color k de la fila de colores "fila" (0 texto, 1 iconos)
        static RECT RectMuestra(int fila, int k)
        {
            int ini = AjCfg.MARGEN + AjCfg.COLOR_ETIQUETA_ANCHO;
            int ancho = AjCfg.ANCHO - AjCfg.MARGEN - ini;
            int paso = (ancho - AjCfg.COLOR_BOLA) / (Tema.Paleta.Length - 1);
            int x = ini + k * paso;
            int y = Y_COLOR(fila) + (AjCfg.AVANZ_COLOR_ALTO - AjCfg.COLOR_BOLA) / 2;
            return R(x, y, x + AjCfg.COLOR_BOLA, y + AjCfg.COLOR_BOLA);
        }

        static bool MuestraEn(int x, int y, out int fila, out int idx)
        {
            for (int f = 0; f < 2; f++)
                for (int k = 0; k < Tema.Paleta.Length; k++)
                    if (En(Inflar(RectMuestra(f, k), 4), x, y)) { fila = f; idx = k; return true; }
            fila = -1; idx = -1;
            return false;
        }

        static bool EnZonaClic(int x, int y)
        {
            for (int i = 0; i < It.N; i++) if (En(RectFila(i), x, y) && !SensorNoDisponible(i)) return true;
            if (En(RectEncima(), x, y) || En(RectIconos(), x, y) || En(RectAvanz(), x, y)) return true;
            if (!_avanzado) return false;
            for (int i = 0; i < 3; i++) if (En(RectSlider(i), x, y)) return true;
            return MuestraEn(x, y, out _, out _);
        }

        // Datos de cada barra
        static int SlMin(int i) { return i == SL_ESCALA ? Cfg.ESCALA_MINIMA : 0; }
        static int SlMax(int i) { return i == SL_ESCALA ? Cfg.ESCALA_MAXIMA : (i == SL_FONDO ? Cfg.TRANSPARENCIA_MAXIMA : Cfg.TRANSPARENCIA_TEXTO_MAXIMA); }
        static int SlValor(int i) { return i == SL_ESCALA ? Tema.Escala : (i == SL_FONDO ? S.TranspPct : Tema.TranspTexto); }
        static string SlTexto(int i)
        {
            switch (i)
            {
                case SL_ESCALA: return "Tamaño del widget: " + Tema.Escala + "%";
                case SL_FONDO: return "Transparencia del contorno: " + S.TranspPct + "%";
                default: return "Transparencia de texto e iconos: " + Tema.TranspTexto + "%";
            }
        }

        // ---------- dibujo de piezas ----------
        static void Texto(IntPtr hdc, IntPtr fuente, int color, string s, RECT r, uint fmt)
        {
            W.SelectObject(hdc, fuente);
            W.SetTextColor(hdc, color);
            W.DrawTextW(hdc, s, -1, ref r, fmt);
        }

        // Interruptor tipo "píldora" alineado a la derecha de la fila
        static void DibujarSwitch(IntPtr hdc, RECT fila, bool on, bool deshabilitado = false)
        {
            int w = AjCfg.SWITCH_ANCHO, h = AjCfg.SWITCH_ALTO;
            int l = fila.Right - w, t = fila.Top + (AjCfg.FILA_ALTO - h) / 2;

            IntPtr bFondo = W.CreateSolidBrush(deshabilitado ? Cfg.Rgb(45, 45, 45) : on ? Cfg.COLOR_ICONO : AjCfg.COLOR_SWITCH_OFF);
            IntPtr bBola = W.CreateSolidBrush(deshabilitado ? Cfg.Rgb(95, 95, 95) : Cfg.COLOR_TEXTO);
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

        // Flecha del desplegable: cerrado = apunta a la derecha, abierto = hacia abajo
        static void DibujarFlechaAvanzado(IntPtr hdc, RECT fila)
        {
            int cx = fila.Right - 8, cy = (fila.Top + fila.Bottom) / 2;
            POINT[] tri = _avanzado
                ? new[] { new POINT(cx - 5, cy - 3), new POINT(cx + 5, cy - 3), new POINT(cx, cy + 4) }
                : new[] { new POINT(cx - 3, cy - 5), new POINT(cx - 3, cy + 5), new POINT(cx + 4, cy) };

            IntPtr b = W.CreateSolidBrush(Cfg.COLOR_TEXTO);
            IntPtr sinBorde = W.GetStockObject(8);
            IntPtr viejoB = W.SelectObject(hdc, b);
            IntPtr viejoP = W.SelectObject(hdc, sinBorde);
            W.Polygon(hdc, tri, 3);
            W.SelectObject(hdc, viejoB);
            W.SelectObject(hdc, viejoP);
            W.DeleteObject(b);
        }

        // Barra deslizante i (0 tamaño, 1 transparencia del fondo, 2 transparencia de texto e iconos)
        static void DibujarSlider(IntPtr hdc, int i)
        {
            int l = AjCfg.MARGEN, r = AjCfg.ANCHO - AjCfg.MARGEN;
            int cy = Y_BLOQUE(i) + AjCfg.AVANZ_ETIQUETA_ALTO + AjCfg.SLIDER_ZONA_ALTO / 2;
            int ph = AjCfg.SLIDER_PISTA_ALTO;
            int min = SlMin(i), max = SlMax(i);
            int px = l + (int)((r - l) * ((SlValor(i) - min) / (double)(max - min)) + 0.5);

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

        // Fila de colores: nombre + muestras de la paleta (la elegida lleva un anillo)
        static void DibujarMuestras(IntPtr hdc, int fila, int colorActual, string nombre)
        {
            const uint IZQ = 0x4 | 0x20 | 0x8000;   // DT_VCENTER | DT_SINGLELINE | DT_END_ELLIPSIS
            int y = Y_COLOR(fila);
            Texto(hdc, _fTexto, Cfg.COLOR_TEXTO, nombre,
                R(AjCfg.MARGEN, y, AjCfg.MARGEN + AjCfg.COLOR_ETIQUETA_ANCHO, y + AjCfg.AVANZ_COLOR_ALTO), IZQ);

            IntPtr sinBorde = W.GetStockObject(8);
            IntPtr sinRelleno = W.GetStockObject(5);
            IntPtr viejoP = W.SelectObject(hdc, sinBorde);

            for (int k = 0; k < Tema.Paleta.Length; k++)
            {
                RECT m = RectMuestra(fila, k);
                IntPtr b = W.CreateSolidBrush(Tema.Paleta[k]);
                IntPtr viejoB = W.SelectObject(hdc, b);
                W.Ellipse(hdc, m.Left, m.Top, m.Right + 1, m.Bottom + 1);
                W.SelectObject(hdc, viejoB);
                W.DeleteObject(b);

                if (Tema.Paleta[k] == colorActual)
                {
                    IntPtr lapiz = W.CreatePen(0, 2, Cfg.COLOR_TEXTO);
                    IntPtr vP = W.SelectObject(hdc, lapiz);
                    IntPtr vB = W.SelectObject(hdc, sinRelleno);
                    W.Ellipse(hdc, m.Left - 4, m.Top - 4, m.Right + 5, m.Bottom + 5);
                    W.SelectObject(hdc, vP);
                    W.SelectObject(hdc, vB);
                    W.DeleteObject(lapiz);
                }
            }
            W.SelectObject(hdc, viejoP);
        }

        static void DibujarAjustes(IntPtr hdcPantalla)
        {
            const uint IZQ = 0x0 | 0x4 | 0x20 | 0x8000;   // DT_VCENTER | DT_SINGLELINE | DT_END_ELLIPSIS
            const uint PARRAFO = 0x10 | 0x800;            // DT_WORDBREAK | DT_NOPREFIX
            int w = AjCfg.ANCHO, h = ALTO_AJUSTES;           // medidas de diseño (96 dpi): todo se dibuja con ellas
            int wd = AnchoAjPx, hd = AltoAjPx;               // medidas reales del bitmap

            IntPtr hdc = W.CreateCompatibleDC(hdcPantalla);
            IntPtr bmp = W.CreateCompatibleBitmap(hdcPantalla, wd, hd);
            IntPtr bmpViejo = W.SelectObject(hdc, bmp);

            // Escala: 96 unidades lógicas = Dpi píxeles reales (así todo el dibujo de abajo se ajusta solo a cualquier escala)
            SetMapMode(hdc, 8);                              // MM_ANISOTROPIC
            SetWindowExtEx(hdc, 96, 96, IntPtr.Zero);
            SetViewportExtEx(hdc, Tema.Dpi, Tema.Dpi, IntPtr.Zero);

            // Fondo (mismo color que el widget)
            RECT todo = R(0, 0, w + 2, h + 2);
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
                bool sin = SensorNoDisponible(i);   // el equipo no tiene ese sensor: la opción se ve en gris y no se puede activar
                Texto(hdc, _fTexto, sin ? Cfg.COLOR_TEXTO_APAGADO : Cfg.COLOR_TEXTO, sin ? It.NombreCasilla[i] + " - no disponible" : It.NombreCasilla[i],
                    R(f.Left, f.Top, f.Right - AjCfg.SWITCH_ANCHO - AjCfg.SWITCH_MARGEN_TEXTO, f.Bottom), IZQ);
                DibujarSwitch(hdc, f, S.Mostrar[i] && !sin, sin);
            }

            // "Mantener encima" + explicación
            RECT fe = RectEncima();
            Texto(hdc, _fTexto, Cfg.COLOR_TEXTO, "Mantener encima",
                R(fe.Left, fe.Top, fe.Right - AjCfg.SWITCH_ANCHO - AjCfg.SWITCH_MARGEN_TEXTO, fe.Bottom), IZQ);
            DibujarSwitch(hdc, fe, S.Encima);
            Texto(hdc, _fPeq, Cfg.COLOR_TEXTO_APAGADO,
                "Desmarcado: si otra ventana tapa el widget, se hiberna. Se reactiva al volver al escritorio o al pulsar la tecla Windows.",
                R(AjCfg.MARGEN, Y_DESC, w - AjCfg.MARGEN, Y_DESC + AjCfg.DESC_ALTO), PARRAFO);

            // "Ocultar iconos"
            RECT fi = RectIconos();
            Texto(hdc, _fTexto, Cfg.COLOR_TEXTO, "Ocultar iconos",
                R(fi.Left, fi.Top, fi.Right - AjCfg.SWITCH_ANCHO - AjCfg.SWITCH_MARGEN_TEXTO, fi.Bottom), IZQ);
            DibujarSwitch(hdc, fi, Tema.OcultarIconos);

            // Ajustes avanzados (desplegable)
            RECT fa = RectAvanz();
            Texto(hdc, _fTexto, Cfg.COLOR_TEXTO, "Ajustes avanzados",
                R(fa.Left, fa.Top, fa.Right - 24, fa.Bottom), IZQ);
            DibujarFlechaAvanzado(hdc, fa);

            if (_avanzado)
            {
                for (int i = 0; i < 3; i++)
                {
                    Texto(hdc, _fTexto, Cfg.COLOR_TEXTO, SlTexto(i),
                        R(AjCfg.MARGEN, Y_BLOQUE(i), w - AjCfg.MARGEN, Y_BLOQUE(i) + AjCfg.AVANZ_ETIQUETA_ALTO), IZQ);
                    DibujarSlider(hdc, i);
                }
                DibujarMuestras(hdc, 0, Tema.ColorTexto, "Texto");
                DibujarMuestras(hdc, 1, Tema.ColorIconos, "Iconos");
            }

            // Versión
            Texto(hdc, _fPeq, Cfg.COLOR_TEXTO_APAGADO,
                "Versión V" + Info.Version,
                R(AjCfg.MARGEN, Y_VERSION, w - AjCfg.MARGEN, Y_VERSION + AjCfg.VERSION_ALTO), IZQ);

            SetMapMode(hdc, 1);                              // MM_TEXT: la copia a pantalla es en píxeles reales
            W.BitBlt(hdcPantalla, 0, 0, wd, hd, hdc, 0, 0, 0x00CC0020);
            W.SelectObject(hdc, bmpViejo);
            W.DeleteObject(bmp);
            W.DeleteDC(hdc);
        }

        // ---------- acciones ----------
        static void AlternarDato(int i)
        {
            if (SensorNoDisponible(i)) return;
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

        // "Ocultar iconos": los iconos solo se ven cuando el ratón está cerca de ellos
        static void AlternarOcultarIconos()
        {
            Tema.OcultarIconos = !Tema.OcultarIconos;
            Tema.Guardar();
            _iconosCerca = 0;
            Dibujar(_hwnd);
        }

        // Mueve la barra i según la posición x del ratón y aplica el cambio al momento
        static void MoverSlider(int i, int x)
        {
            int l = AjCfg.MARGEN, r = AjCfg.ANCHO - AjCfg.MARGEN;
            double t = (x - l) / (double)(r - l);
            if (t < 0) t = 0;
            if (t > 1) t = 1;
            int v = SlMin(i) + (int)(t * (SlMax(i) - SlMin(i)) + 0.5);

            switch (i)
            {
                case SL_ESCALA:
                    if (v != Tema.Escala) { Tema.Escala = v; AplicarEscala(); }
                    break;
                case SL_FONDO:
                    if (v != S.TranspPct) { S.TranspPct = v; AplicarTransparencia(_hwnd); }
                    break;
                default:
                    if (v != Tema.TranspTexto) { Tema.TranspTexto = v; AplicarTransparencia(_hwnd); }
                    break;
            }
            W.InvalidateRect(_hAjustes, IntPtr.Zero, false);
        }

        static void ElegirColor(int fila, int k)
        {
            if (fila == 0) Tema.ColorTexto = Tema.Paleta[k];
            else Tema.ColorIconos = Tema.Paleta[k];
            Tema.Guardar();
            Dibujar(_hwnd);
        }

        static void AlternarAvanzado()
        {
            _avanzado = !_avanzado;
            AjustarVentanaAjustes();
        }

        // Cambia el alto de la ventana de ajustes al abrir/cerrar "Ajustes avanzados"
        static void AjustarVentanaAjustes()
        {
            if (_hAjustes == IntPtr.Zero) return;
            int w = AnchoAjPx, h = AltoAjPx;
            W.GetWindowRect(_hAjustes, out RECT r);
            int x = r.Left, y = r.Top;

            var mi = new MONITORINFO { cbSize = (uint)Marshal.SizeOf<MONITORINFO>() };
            if (W.GetMonitorInfoW(W.MonitorFromWindow(_hAjustes, 2), ref mi))
            {
                if (y + h > mi.rcWork.Bottom) y = mi.rcWork.Bottom - h;   // si ya no cabe, sube
                if (y < mi.rcWork.Top) y = mi.rcWork.Top;
            }
            N.SetWindowPos(_hAjustes, IntPtr.Zero, x, y, w, h, N.SWP_NOZORDER | N.SWP_NOACTIVATE);
            N.SetWindowRgn(_hAjustes, N.CreateRoundRectRgn(0, 0, w + 1, h + 1, Tema.Px(AjCfg.REDONDEO), Tema.Px(AjCfg.REDONDEO)), true);
            W.InvalidateRect(_hAjustes, IntPtr.Zero, false);
        }

        // Si al agrandar el widget este tapa la ventana de ajustes, la mueve justo debajo (o encima)
        static void EvitarSolape()
        {
            if (_hAjustes == IntPtr.Zero || _hwnd == IntPtr.Zero) return;
            W.GetWindowRect(_hwnd, out RECT rw);
            W.GetWindowRect(_hAjustes, out RECT ra);
            bool solapa = ra.Left < rw.Right && ra.Right > rw.Left && ra.Top < rw.Bottom && ra.Bottom > rw.Top;
            if (!solapa) return;

            int h = ra.Bottom - ra.Top;
            int y = rw.Bottom + 8;
            var mi = new MONITORINFO { cbSize = (uint)Marshal.SizeOf<MONITORINFO>() };
            if (W.GetMonitorInfoW(W.MonitorFromWindow(_hwnd, 2), ref mi))
            {
                if (y + h > mi.rcWork.Bottom) y = rw.Top - h - 8;
                if (y < mi.rcWork.Top) y = mi.rcWork.Top;
            }
            N.SetWindowPos(_hAjustes, IntPtr.Zero, ra.Left, y, 0, 0, N.SWP_NOSIZE | N.SWP_NOZORDER | N.SWP_NOACTIVATE);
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
                        if (p.Y >= 0 && Tema.Logico(p.Y) < AjCfg.LISTA_Y - 4) return (IntPtr)HTCAPTION;
                        return (IntPtr)HTCLIENT;
                    }

                case WM_SETCURSOR:
                    if (LO(lp) == HTCLIENT)
                    {
                        W.GetCursorPos(out POINT pc);
                        W.ScreenToClient(hwnd, ref pc);
                        if (_slider >= 0 || EnZonaClic(Tema.Logico(pc.X), Tema.Logico(pc.Y)))
                        {
                            W.SetCursor(W.LoadCursorW(IntPtr.Zero, (IntPtr)32649));   // IDC_HAND
                            return (IntPtr)1;
                        }
                    }
                    break;

                case WM_LBUTTONDOWN:
                    {
                        int x = Tema.Logico((short)LO(lp)), y = Tema.Logico((short)HI(lp));   // a medidas de diseño
                        int sl = -1;
                        if (_avanzado)
                            for (int s = 0; s < 3; s++)
                                if (En(RectSlider(s), x, y)) { sl = s; break; }

                        if (sl >= 0)
                        {
                            _slider = sl;
                            W.SetCapture(hwnd);
                            MoverSlider(sl, x);
                        }
                        else if (En(RectAvanz(), x, y)) AlternarAvanzado();
                        else if (_avanzado && MuestraEn(x, y, out int fila, out int idx)) ElegirColor(fila, idx);
                        else if (En(RectEncima(), x, y)) AlternarEncima();
                        else if (En(RectIconos(), x, y)) AlternarOcultarIconos();
                        else
                        {
                            for (int i = 0; i < It.N; i++)
                                if (En(RectFila(i), x, y)) { AlternarDato(i); break; }
                        }
                        W.InvalidateRect(hwnd, IntPtr.Zero, false);
                        return IntPtr.Zero;
                    }

                case WM_MOUSEMOVE:
                    if (_slider >= 0) MoverSlider(_slider, Tema.Logico((short)LO(lp)));
                    return IntPtr.Zero;

                case WM_LBUTTONUP:
                    if (_slider >= 0)
                    {
                        int era = _slider;
                        _slider = -1;
                        W.ReleaseCapture();
                        Ini.GuardarAjustes();
                        Tema.Guardar();
                        if (era == SL_ESCALA) EvitarSolape();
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
                    Tema.Guardar();
                    _slider = -1;
                    _hAjustes = IntPtr.Zero;
                    _cerradoEn = Environment.TickCount64;
                    return IntPtr.Zero;
            }
            return W.DefWindowProcW(hwnd, msg, wp, lp);
        }

        static void CrearAjustes(IntPtr dueno)
        {
            _avanzado = false;                                  // siempre se abre con "Ajustes avanzados" plegado
            int w = AnchoAjPx, h = AltoAjPx;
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
                N.SetWindowRgn(_hAjustes, N.CreateRoundRectRgn(0, 0, w + 1, h + 1, Tema.Px(AjCfg.REDONDEO), Tema.Px(AjCfg.REDONDEO)), true);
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