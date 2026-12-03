// =====================================================================
//  widget_win32.cs  -  ESTRUCTURAS Y FUNCIONES NATIVAS DE WINDOWS (NO TOCAR)
// =====================================================================
//  QUÉ HAY AQUÍ
//    Estructuras: POINT, RECT, SIZE, MSG, PAINTSTRUCT, MONITORINFO,
//                 NOTIFYICONDATA (icono de bandeja) y WNDCLASS.
//    WndProcDel ... tipo de la función que recibe los mensajes de una ventana.
//    Clase W ...... declaración de funciones de user32, gdi32 y shell32
//                   (crear ventanas, dibujar, menús, bandeja, temporizadores).
//
//  QUÉ HACE
//    No tiene lógica propia. Solo "presenta" a C# las funciones de Windows
//    que usa el widget, porque no usa WinForms ni WPF.
//
//  NOTA
//    Si el programa necesita una función nueva de Windows para ventanas o
//    dibujo, se agrega aquí. Las de memoria, CPU y archivos están en
//    la clase N de main.cs.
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
}