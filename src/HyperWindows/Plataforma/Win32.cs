using System.Runtime.InteropServices;

namespace HyperWindows.Plataforma;

/// <summary>Llamadas a Windows. Sin estado: lo que hay que recordar vive en <see cref="VentanasWin32"/>.</summary>
internal static class Win32
{
    [StructLayout(LayoutKind.Sequential)]
    internal struct Rect
    {
        public int L, T, R, B;

        public readonly Rectangle Rectangulo => Rectangle.FromLTRB(L, T, R, B);
    }

    [StructLayout(LayoutKind.Sequential)]
    struct MinMax
    {
        public Point Reservado, MaxTam, MaxPos, Min, Max;
    }

    internal delegate bool EnumProc(nint h, nint l);

    internal delegate void EventoProc(nint hook, uint ev, nint h, int obj, int hijo, uint hilo, uint t);

    // Constantes de Windows que se usan aquí.
    const int GwlEstilo = -16, GwlEstiloEx = -20;
    const long WsRedimensionable = 0x40000, WsExHerramienta = 0x80, WsExEncima = 0x8;
    const uint GaRaiz = 2, GwPropietaria = 4, GwAnterior = 3, GwSiguiente = 2;
    const uint SwpSinTamano = 0x1, SwpSinMover = 0x2, SwpSinOrden = 0x4, SwpSinActivar = 0x10, SwpAsincrono = 0x4000;
    const int DwmaMarco = 9, DwmaOculta = 14, DwmaEsquinas = 33;
    const uint WmNcHitTest = 0x84, WmGetMinMaxInfo = 0x24, SmtoAbortarSiColgada = 0x2;
    const int HtMaximizar = 9;
    internal static readonly nint Encima = -1, NoEncima = -2;

    [DllImport("user32.dll")]
    internal static extern bool EnumWindows(EnumProc p, nint l);

    [DllImport("user32.dll")]
    static extern bool GetWindowRect(nint h, out Rect r);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
    static extern nint GetWindowLongPtr(nint h, int i);

    [DllImport("user32.dll")]
    internal static extern nint GetWindow(nint h, uint c);

    [DllImport("user32.dll")]
    static extern nint GetAncestor(nint h, uint f);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern int GetWindowTextW(nint h, [Out] char[] s, int n);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern int GetClassNameW(nint h, [Out] char[] s, int n);

    [DllImport("user32.dll")]
    internal static extern uint GetWindowThreadProcessId(nint h, out uint pid);

    [DllImport("user32.dll")]
    internal static extern bool SetWindowPos(nint h, nint tras, int x, int y, int w, int hh, uint f);

    [DllImport("user32.dll")]
    static extern bool ShowWindowAsync(nint h, int c);

    [DllImport("dwmapi.dll")]
    static extern int DwmGetWindowAttribute(nint h, int a, out Rect r, int n);

    [DllImport("dwmapi.dll")]
    static extern int DwmGetWindowAttribute(nint h, int a, out int r, int n);

    [DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(nint h, int a, ref int v, int n);

    [DllImport("user32.dll")]
    internal static extern bool IsWindow(nint h);

    [DllImport("user32.dll")]
    internal static extern bool IsWindowVisible(nint h);

    [DllImport("user32.dll")]
    internal static extern bool IsIconic(nint h);

    [DllImport("user32.dll")]
    internal static extern bool IsZoomed(nint h);

    [DllImport("user32.dll")]
    internal static extern nint GetForegroundWindow();

    [DllImport("user32.dll")]
    internal static extern bool SetForegroundWindow(nint h);

    [DllImport("user32.dll")]
    internal static extern nint SetWinEventHook(uint min, uint max, nint mod, EventoProc p, uint pid, uint hilo, uint f);

    [DllImport("user32.dll")]
    internal static extern bool UnhookWinEvent(nint hook);

    [DllImport("user32.dll", SetLastError = true)]
    internal static extern bool RegisterHotKey(nint h, int id, uint mod, uint vk);

    [DllImport("user32.dll")]
    internal static extern bool UnregisterHotKey(nint h, int id);

    [DllImport("user32.dll")]
    static extern nint WindowFromPoint(Point p);

    [DllImport("user32.dll")]
    static extern nint SendMessageTimeoutW(nint h, uint m, nint w, nint l, uint f, uint ms, out nint res);

    [DllImport("user32.dll", EntryPoint = "SendMessageTimeoutW")]
    static extern nint PedirMinimo(nint h, uint m, nint w, ref MinMax l, uint f, uint ms, out nint res);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern nint FindWindowExW(nint padre, nint tras, string? clase, string? titulo);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    internal static extern nint FindWindowW(string? c, string t);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    internal static extern bool SetPropW(nint h, string n, nint v);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    internal static extern nint RemovePropW(nint h, string n);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    internal static extern nint GetPropW(nint h, string n);

    [DllImport("user32.dll")]
    internal static extern int SetWindowRgn(nint h, nint r, bool repinta);

    [DllImport("user32.dll")]
    internal static extern bool IsHungAppWindow(nint h);

    [DllImport("user32.dll", EntryPoint = "IsWindowArranged")]
    static extern bool IsWindowArranged(nint h);

    [DllImport("user32.dll")]
    internal static extern bool PostMessageW(nint h, int m, nint w, nint l);

    [DllImport("user32.dll")]
    internal static extern bool AllowSetForegroundWindow(int pid);

    [DllImport("user32.dll")]
    static extern bool AttachThreadInput(uint de, uint a, bool unir);

    [DllImport("kernel32.dll")]
    static extern uint GetCurrentThreadId();

    /// <summary>
    /// Activa la ventana aunque Windows no deje a este proceso cambiar el primer plano (el clic que lo pide no le ha llegado a nadie):
    /// se une un momento a la cola de entrada de la que está delante, que sí puede.
    /// </summary>
    internal static void TraerAlFrente(nint h)
    {
        nint delante = GetForegroundWindow();
        if (delante == h || SetForegroundWindow(h))
        {
            return;
        }

        uint suyo = GetWindowThreadProcessId(delante, out _), mio = GetCurrentThreadId();
        if (suyo == 0 || !AttachThreadInput(mio, suyo, true))
        {
            return;
        }

        SetForegroundWindow(h);
        AttachThreadInput(mio, suyo, false);
    }

    [DllImport("gdi32.dll")]
    internal static extern nint CreateRectRgn(int a, int b, int c, int d);

    [DllImport("gdi32.dll")]
    internal static extern nint CreateRoundRectRgn(int a, int b, int c, int d, int w, int h);

    [DllImport("gdi32.dll")]
    internal static extern int CombineRgn(nint destino, nint a, nint b, int modo);

    [DllImport("gdi32.dll")]
    internal static extern bool DeleteObject(nint h);

    /// <summary>Esquinas redondeadas de Windows 11 en una ventana propia.</summary>
    internal static void Redondear(nint h)
    {
        int v = 2;
        _ = DwmSetWindowAttribute(h, DwmaEsquinas, ref v, sizeof(int));
    }

    /// <summary>Barra de título oscura.</summary>
    internal static void TituloOscuro(nint h)
    {
        int si = 1;
        _ = DwmSetWindowAttribute(h, 20, ref si, sizeof(int));
    }

    /// <summary>Ventana principal que hay bajo el punto.</summary>
    internal static nint RaizEn(Point p) => GetAncestor(WindowFromPoint(p), GaRaiz);

    internal static nint Raiz(nint h) => GetAncestor(h, GaRaiz);

    internal static nint Propietaria(nint h) => GetWindow(h, GwPropietaria);

    /// <summary>Ventana cuyo botón de maximizar está bajo el punto, o 0. Es la misma pregunta que hace Windows para abrir su menú.</summary>
    internal static nint BotonMaximizar(Point p, Func<nint, bool> gestionable)
    {
        nint h = WindowFromPoint(p), raiz = GetAncestor(h, GaRaiz);
        if (h == 0 || !gestionable(raiz))
        {
            return 0;
        }

        nint l = (p.Y << 16) | (p.X & 0xFFFF);
        nint[] candidatas = h == raiz ? [h] : [h, raiz];
        return candidatas.Any(v => SendMessageTimeoutW(v, WmNcHitTest, 0, l, SmtoAbortarSiColgada, 50, out var res) != 0 && res == HtMaximizar) ? raiz : 0;
    }

    /// <summary>Menú de diseños de acoplamiento de Windows 11, si está abierto junto al punto.</summary>
    internal static Rectangle? MenuAcople(Point p)
    {
        nint h = 0;
        while ((h = FindWindowExW(0, h, "XamlExplorerHostIslandWindow", null)) != 0)
        {
            var r = Marco(h);
            // La misma clase la usan Alt+Tab y la vista de tareas, mucho más grandes.
            if (IsWindowVisible(h) && !Oculta(h) && r.Width is > 100 and < 900 && r.Height is > 80 and < 700 && Rectangle.Inflate(r, 60, 60).Contains(p))
            {
                return r;
            }
        }

        return null;
    }

    /// <summary>Barra de diseños que saca Windows 11 arriba al arrastrar una ventana, si se ve. Es de la misma clase que el menú.</summary>
    internal static Rectangle? BarraAcople(Rectangle area)
    {
        nint h = 0;
        while ((h = FindWindowExW(0, h, "XamlExplorerHostIslandWindow", null)) != 0)
        {
            var r = Marco(h);
            if (IsWindowVisible(h) && !Oculta(h) && r.Height is > 40 && r.Height < area.Height / 3 && Math.Abs(r.Top - area.Top) < r.Height && area.Contains(Rectangle.Intersect(r, area).Location) && r.IntersectsWith(area))
            {
                return r;
            }
        }

        return null;
    }

    /// <summary>Rectángulo de la ventana con los bordes invisibles.</summary>
    internal static Rectangle Ventana(nint h)
    {
        GetWindowRect(h, out var r);
        return r.Rectangulo;
    }

    /// <summary>Rectángulo que se ve (sin los bordes invisibles de Windows 11).</summary>
    internal static Rectangle Marco(nint h)
    {
        if (DwmGetWindowAttribute(h, DwmaMarco, out Rect r, Marshal.SizeOf<Rect>()) != 0)
        {
            GetWindowRect(h, out r);
        }

        return r.Rectangulo;
    }

    /// <summary>Tamaño visible más pequeño que admite la aplicación.</summary>
    internal static Size Minimo(nint h)
    {
        var m = new MinMax { Min = new Point(136, 39), Max = new Point(32000, 32000) };
        _ = PedirMinimo(h, WmGetMinMaxInfo, 0, ref m, SmtoAbortarSiColgada, 100, out _);
        var v = Ventana(h);
        var k = Marco(h);
        return new Size(Math.Max(0, m.Min.X - (v.Width - k.Width)), Math.Max(0, m.Min.Y - (v.Height - k.Height)));
    }

    internal static string Titulo(nint h)
    {
        var s = new char[256];
        return new string(s, 0, Math.Max(0, GetWindowTextW(h, s, s.Length)));
    }

    internal static string Clase(nint h)
    {
        var s = new char[128];
        return new string(s, 0, Math.Max(0, GetClassNameW(h, s, s.Length)));
    }

    /// <summary>¿Está en otro escritorio virtual?</summary>
    internal static bool Oculta(nint h) => DwmGetWindowAttribute(h, DwmaOculta, out int c, sizeof(int)) == 0 && c != 0;

    internal static void Restaurar(nint h) => ShowWindowAsync(h, 9);

    /// <summary>¿La ha acoplado Windows (Snap: a un borde, con Win+flechas o con los diseños)?</summary>
    internal static bool Acoplada(nint h)
    {
        try
        {
            return IsWindowArranged(h);
        }
        catch (EntryPointNotFoundException)
        {
            return false; // Windows 10
        }
    }

    internal static long Estilo(nint h) => GetWindowLongPtr(h, GwlEstilo);

    /// <summary>Deja que el ratón atraviese la ventana, o no. Solo para ventanas por capas.</summary>
    internal static void Atravesar(nint h, bool si)
    {
        long antes = EstiloEx(h), ahora = si ? antes | (long)Estilos.Transparente : antes & ~(long)Estilos.Transparente;
        if (ahora != antes)
        {
            SetWindowLongPtr(h, GwlEstiloEx, (nint)ahora);
        }
    }

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
    static extern nint SetWindowLongPtr(nint h, int i, nint v);

    /// <summary>Opacidad de una ventana por capas, de 0 a 255.</summary>
    internal static void Opacidad(nint h, byte cuanta) => SetLayeredWindowAttributes(h, 0, cuanta, 2);

    [DllImport("user32.dll")]
    static extern bool SetLayeredWindowAttributes(nint h, uint c, byte a, uint f);

    /// <summary>Redondeo que da Windows a las ventanas con esa escala. Windows 10 no las redondea.</summary>
    internal static int RadioDeWindows(int ppp) => Environment.OSVersion.Version.Build >= 22000 ? Nucleo.Bordes.Marcos.RadioWindows * ppp / 96 : 0;

    internal static long EstiloEx(nint h) => GetWindowLongPtr(h, GwlEstiloEx);

    internal static bool SiempreEncima(nint h) => (EstiloEx(h) & WsExEncima) != 0;

    /// <summary>¿Tiene borde para cambiarle el tamaño y no es una ventana de herramientas?</summary>
    internal static bool Redimensionable(nint h) => (Estilo(h) & WsRedimensionable) != 0 && (EstiloEx(h) & WsExHerramienta) == 0;

    /// <summary>Lleva el marco visible a <paramref name="v"/>, sin robar el foco ni esperar a una aplicación colgada.</summary>
    internal static void Mover(nint h, Rectangle v)
    {
        var w = Ventana(h);
        var m = Marco(h);
        int x = v.Left - (m.Left - w.Left), y = v.Top - (m.Top - w.Top);
        int der = v.Right + (w.Right - m.Right), aba = v.Bottom + (w.Bottom - m.Bottom);
        SetWindowPos(h, 0, x, y, der - x, aba - y, SwpSinOrden | SwpSinActivar | SwpAsincrono);
    }

    /// <summary>Solo el orden. Al momento, para que la central y su fondo no se crucen; en diferido si la aplicación no responde.</summary>
    internal static uint SoloOrden(nint h) => SwpSinTamano | SwpSinMover | SwpSinActivar | (IsHungAppWindow(h) ? SwpAsincrono : 0);

    /// <summary>Pone <paramref name="h"/> justo debajo de <paramref name="de"/>.</summary>
    internal static void PonerDebajo(nint h, nint de)
    {
        if (GetWindow(h, GwAnterior) == de && SiempreEncima(h) == SiempreEncima(de))
        {
            return;
        }

        if (SiempreEncima(h) && !SiempreEncima(de))
        {
            SetWindowPos(h, NoEncima, 0, 0, 0, 0, SwpSinTamano | SwpSinMover | SwpSinActivar);
        }

        SetWindowPos(h, de, 0, 0, 0, 0, SwpSinTamano | SwpSinMover | SwpSinActivar);
    }

    /// <summary>La ventana de debajo en el orden de Windows.</summary>
    internal static nint Siguiente(nint h) => GetWindow(h, GwSiguiente);
}
