using System.Runtime.InteropServices;
using System.Text;
namespace HyperWindows;

static class Win32
{
    [StructLayout(LayoutKind.Sequential)] struct RECT { public int L, T, R, B; }
    delegate bool EnumProc(nint h, nint l);
    public delegate void EventoProc(nint hook, uint ev, nint h, int obj, int hijo, uint hilo, uint t);

    [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc p, nint l);
    [DllImport("user32.dll")] static extern bool GetWindowRect(nint h, out RECT r);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] static extern nint GetWindowLongPtr(nint h, int i);
    [DllImport("user32.dll")] static extern nint GetWindow(nint h, uint c);
    [DllImport("user32.dll")] static extern nint GetAncestor(nint h, uint f);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowTextW(nint h, StringBuilder s, int n);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassNameW(nint h, StringBuilder s, int n);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(nint h, out uint pid);
    [DllImport("user32.dll")] static extern bool SetWindowPos(nint h, nint tras, int x, int y, int w, int hh, uint f);
    [DllImport("user32.dll")] static extern bool ShowWindowAsync(nint h, int c);
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(nint h, int a, out RECT r, int n);
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(nint h, int a, out int r, int n);
    [DllImport("user32.dll")] public static extern bool IsWindow(nint h);
    [DllImport("user32.dll")] public static extern bool IsWindowVisible(nint h);
    [DllImport("user32.dll")] public static extern bool IsIconic(nint h);
    [DllImport("user32.dll")] public static extern bool IsZoomed(nint h);
    [DllImport("user32.dll")] public static extern nint GetForegroundWindow();
    [DllImport("user32.dll")] public static extern nint SetWinEventHook(uint min, uint max, nint mod, EventoProc p, uint pid, uint hilo, uint f);
    [DllImport("user32.dll")] public static extern bool UnhookWinEvent(nint hook);
    [DllImport("user32.dll", SetLastError = true)] public static extern bool RegisterHotKey(nint h, int id, uint mod, uint vk);
    [DllImport("user32.dll")] public static extern bool UnregisterHotKey(nint h, int id);
    [DllImport("user32.dll")] public static extern bool DestroyIcon(nint h);

    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(nint h);
    [DllImport("user32.dll")] static extern nint WindowFromPoint(Point p);
    [DllImport("user32.dll")] static extern nint SendMessageTimeoutW(nint h, uint m, nint w, nint l, uint f, uint ms, out nint res);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern nint FindWindowExW(nint padre, nint tras, string? clase, string? titulo);
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(nint h, int a, ref int v, int n);

    public static void Redondear(nint h) { int v = 2; DwmSetWindowAttribute(h, 33, ref v, 4); }

    public static nint RaizEn(Point p) => GetAncestor(WindowFromPoint(p), 2);

    /// Ventana cuyo botón de maximizar está bajo el punto, o 0. Es la misma pregunta que hace Windows para abrir su menú.
    public static nint BotonMaximizar(Point p)
    {
        nint h = WindowFromPoint(p), raiz = GetAncestor(h, 2);
        if (h == 0 || !Gestionable(raiz)) return 0;
        nint l = (nint)((p.Y << 16) | (p.X & 0xFFFF));
        foreach (var v in h == raiz ? new[] { h } : new[] { h, raiz })
            if (SendMessageTimeoutW(v, 0x84, 0, l, 0x2, 50, out var res) != 0 && res == 9) return raiz;
        return 0;
    }

    /// Menú de diseños de acoplamiento de Windows 11, si está abierto junto al punto.
    public static Rectangle? MenuAcople(Point p)
    {
        nint h = 0;
        while ((h = FindWindowExW(0, h, "XamlExplorerHostIslandWindow", null)) != 0)
        {
            if (!IsWindowVisible(h) || Oculta(h)) continue;
            var r = Marco(h);
            // La misma clase la usan Alt+Tab y la vista de tareas, mucho más grandes.
            if (r.Width is > 100 and < 900 && r.Height is > 80 and < 700 && Rectangle.Inflate(r, 60, 60).Contains(p)) return r;
        }
        return null;
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool SetPropW(nint h, string n, nint v);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern nint RemovePropW(nint h, string n);
    /// Deja dicho en la ventana quién la corta, para que la terminal haga fluir el texto alrededor.
    public static void MarcarCorte(nint h, nint centro)
    {
        if (centro == 0) { RemovePropW(h, "HyperWindows.Corte"); RemovePropW(h, "HyperWindows.Separacion"); return; }
        SetPropW(h, "HyperWindows.Separacion", Distribucion.Separacion + 1); // +1: un 0 no se distingue de «no está»
        SetPropW(h, "HyperWindows.Corte", centro);
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern nint GetPropW(nint h, string n);
    [DllImport("user32.dll")] static extern int SetWindowRgn(nint h, nint r, bool repinta);
    [DllImport("user32.dll")] static extern bool IsHungAppWindow(nint h);
    [DllImport("gdi32.dll")] static extern nint CreateRectRgn(int a, int b, int c, int d);
    [DllImport("gdi32.dll")] static extern nint CreateRoundRectRgn(int a, int b, int c, int d, int w, int h);
    [DllImport("gdi32.dll")] static extern int CombineRgn(nint destino, nint a, nint b, int modo);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(nint h);

    /// Da a la ventana forma de L quitándole «hueco» (coordenadas de pantalla). Vacío = vuelve a ser rectangular.
    /// Devuelve false si la aplicación no responde y hay que reintentar.
    public static bool Recortar(nint h, Rectangle hueco)
    {
        if (IsHungAppWindow(h)) return false;
        if (hueco.IsEmpty) { SetWindowRgn(h, 0, true); return true; }
        GetWindowRect(h, out var w);
        nint forma = CreateRectRgn(0, 0, w.R - w.L, w.B - w.T);
        nint quita = CreateRoundRectRgn(hueco.Left - w.L, hueco.Top - w.T, hueco.Right - w.L + 1, hueco.Bottom - w.T + 1, 18, 18);
        CombineRgn(forma, forma, quita, 4);
        DeleteObject(quita);
        if (SetWindowRgn(h, forma, true) == 0) DeleteObject(forma); // si va bien, la región pasa a ser de Windows
        return true;
    }

    public static Rectangle Ventana(nint h) { GetWindowRect(h, out var r); return Rectangle.FromLTRB(r.L, r.T, r.R, r.B); }

    /// Si la vez anterior el programa se cerró de golpe, deja como estaban las ventanas que quedaron cortadas.
    public static void LimpiarRestos()
    {
        EnumWindows((h, _) =>
        {
            nint centro = GetPropW(h, "HyperWindows.Corte");
            if (centro == 0 || (FiltroTitulo != null && !Titulo(h).StartsWith(FiltroTitulo))) return true;
            Recortar(h, Rectangle.Empty);
            MarcarCorte(h, 0);
            if (IsWindow(centro)) SetWindowPos(centro, -2, 0, 0, 0, 0, SoloOrden(centro));
            return true;
        }, 0);
    }

    [StructLayout(LayoutKind.Sequential)] struct MINMAX { public Point r, maxTam, maxPos, min, max; }
    [DllImport("user32.dll", EntryPoint = "SendMessageTimeoutW")] static extern nint PedirMinimo(nint h, uint m, nint w, ref MINMAX l, uint f, uint ms, out nint res);
    /// Tamaño visible más pequeño que admite la aplicación.
    public static Size Minimo(nint h)
    {
        var m = new MINMAX { min = new Point(136, 39), max = new Point(32000, 32000) };
        PedirMinimo(h, 0x24, 0, ref m, 0x2, 100, out _);
        var v = Ventana(h); var k = Marco(h);
        return new Size(Math.Max(0, m.min.X - (v.Width - k.Width)), Math.Max(0, m.min.Y - (v.Height - k.Height)));
    }

    /// ¿Sabe poner su texto en L? (Windows Terminal, con el espejo, y la terminal propia)
    public static bool EsTerminal(nint h)
    {
        if (Clase(h) == "CASCADIA_HOSTING_WINDOW_CLASS") return true;
        if (FiltroTitulo != null && Titulo(h).EndsWith("[L]")) return true; // en las pruebas, hace de terminal
        return Clase(h).StartsWith("WindowsForms10") && Proceso(Pid(h)) == "HyperWindows";
    }

    /// Solo para pruebas: limita el programa a ventanas cuyo título empiece así.
    public static string? FiltroTitulo;

    public static string Titulo(nint h) { var s = new StringBuilder(256); GetWindowTextW(h, s, 256); return s.ToString(); }
    public static string Clase(nint h) { var s = new StringBuilder(128); GetClassNameW(h, s, 128); return s.ToString(); }
    public static bool Oculta(nint h) => DwmGetWindowAttribute(h, 14, out int c, 4) == 0 && c != 0; // otro escritorio virtual
    public static void Restaurar(nint h) => ShowWindowAsync(h, 9);
    [DllImport("user32.dll", EntryPoint = "IsWindowArranged")] static extern bool IsWindowArranged(nint h);
    /// ¿La ha acoplado Windows (Snap: a un borde, con Win+flechas o con los diseños)?
    public static bool Acoplada(nint h) { try { return IsWindowArranged(h); } catch (EntryPointNotFoundException) { return false; } }

    /// Rectángulo que se ve (sin los bordes invisibles de Windows 11).
    public static Rectangle Marco(nint h)
    {
        if (DwmGetWindowAttribute(h, 9, out RECT r, 16) != 0) GetWindowRect(h, out r);
        return Rectangle.FromLTRB(r.L, r.T, r.R, r.B);
    }

    public static void Mover(nint h, Rectangle v)
    {
        GetWindowRect(h, out var w);
        var m = Marco(h);
        int x = v.Left - (m.Left - w.L), y = v.Top - (m.Top - w.T);
        int der = v.Right + (w.R - m.Right), aba = v.Bottom + (w.B - m.Bottom);
        // NOZORDER | NOACTIVATE | ASYNCWINDOWPOS: ni roba el foco ni se cuelga si la otra app no responde
        SetWindowPos(h, 0, x, y, der - x, aba - y, 0x4 | 0x10 | 0x4000);
    }

    /// Centrales que este programa mantiene por encima de sus vecinas.
    public static readonly HashSet<nint> Fijadas = [];
    // Al momento, para que la central y su fondo no se crucen; en diferido solo si la aplicación no responde.
    static uint SoloOrden(nint h) => 0x1u | 0x2 | 0x10 | (IsHungAppWindow(h) ? 0x4000u : 0);
    public static bool SiempreEncima(nint h) => (GetWindowLongPtr(h, -20) & 0x8) != 0;
    public static void Fijar(nint h) { if (Fijadas.Add(h)) SetWindowPos(h, -1, 0, 0, 0, 0, SoloOrden(h)); }
    /// tras = 0: queda arriba de las normales; si no, justo debajo de esa ventana.
    public static void Desfijar(nint h, nint tras = 0)
    {
        if (!Fijadas.Remove(h) || !IsWindow(h)) return;
        SetWindowPos(h, -2, 0, 0, 0, 0, SoloOrden(h));
        if (tras != 0) SetWindowPos(h, tras, 0, 0, 0, 0, SoloOrden(h));
    }

    public static void PonerDebajo(nint h, nint de)
    {
        if (GetWindow(h, 3) == de && SiempreEncima(h) == SiempreEncima(de)) return;
        if (SiempreEncima(h) && !SiempreEncima(de)) SetWindowPos(h, -2, 0, 0, 0, 0, 0x1 | 0x2 | 0x10);
        SetWindowPos(h, de, 0, 0, 0, 0, 0x1 | 0x2 | 0x10);
    }

    /// Aplicaciones que el usuario no quiere que se toquen (nombre del proceso, sin .exe).
    public static HashSet<string> Excluidas = new(StringComparer.OrdinalIgnoreCase);
    static readonly Dictionary<uint, string> procesos = [];
    static string Proceso(uint pid)
    {
        if (procesos.TryGetValue(pid, out var n)) return n;
        if (procesos.Count > 500) procesos.Clear();
        try { using var p = System.Diagnostics.Process.GetProcessById((int)pid); n = p.ProcessName; } catch (ArgumentException) { n = ""; }
        return procesos[pid] = n;
    }
    static uint Pid(nint h) { GetWindowThreadProcessId(h, out var pid); return pid; }
    public static string ProcesoDe(nint h) { GetWindowThreadProcessId(h, out var pid); return Proceso(pid); }

    public static bool Gestionable(nint h)
    {
        if (h == 0 || !IsWindowVisible(h) || GetAncestor(h, 2) != h || GetWindow(h, 4) != 0 || Oculta(h)) return false;
        long estilo = GetWindowLongPtr(h, -16), ex = GetWindowLongPtr(h, -20);
        if ((estilo & 0x40000) == 0 || (ex & 0x80) != 0 || ((ex & 0x8) != 0 && !Fijadas.Contains(h))) return false; // sin borde redimensionable, herramienta o siempre encima
        if (Clase(h) is "Progman" or "WorkerW" or "Shell_TrayWnd" or "Windows.UI.Core.CoreWindow") return false;
        GetWindowThreadProcessId(h, out var pid);
        if (pid == Environment.ProcessId || (Excluidas.Count > 0 && Excluidas.Contains(Proceso(pid)))) return false;
        var t = Titulo(h);
        return t.Length > 0 && (FiltroTitulo == null || t.StartsWith(FiltroTitulo));
    }

    /// De la de más arriba a la de más abajo.
    public static List<nint> Ventanas()
    {
        var l = new List<nint>();
        EnumWindows((h, _) => { if (Gestionable(h) && !IsIconic(h)) l.Add(h); return true; }, 0);
        return l;
    }
}
