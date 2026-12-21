using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Automation;
using HyperWindows.Nucleo.Terminal;
using HyperWindows.Plataforma;
using Microsoft.Web.WebView2.WinForms;
using Temporizador = System.Windows.Forms.Timer;

namespace HyperWindows.Terminal;

/// <summary>Lectura (solo lectura) de la consola de otro proceso. Cada proceso solo puede estar unido a una, por eso hay un espejo por ventana.</summary>
internal static class ConsolaAjena
{
    const int MaxCeldas = 200000;
    const uint LeerGenerico = 0x80000000, CompartirLecturaEscritura = 3, AbrirExistente = 3, InstantaneaProcesos = 2;

    [StructLayout(LayoutKind.Sequential)]
    struct C
    {
        public short X, Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct Sr
    {
        public short L, T, R, B;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct Ci
    {
        public ushort Car, Atr;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct Bi
    {
        public C Tam, Cur;
        public ushort At;
        public Sr Vista;
        public C Max;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct Cur
    {
        public uint Tam;
        public int Visible;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct Pe
    {
        public uint N, Uso, Pid;
        public nint Heap;
        public uint Mod, Hilos, Padre;
        public int Pri;
        public uint F;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
        public string Exe;
    }

    [DllImport("kernel32.dll")]
    static extern bool AttachConsole(int pid);

    [DllImport("kernel32.dll")]
    static extern bool FreeConsole();

    [DllImport("kernel32.dll")]
    static extern bool SetConsoleCtrlHandler(nint h, bool a);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    static extern nint CreateFileW(string n, uint a, uint s, nint p, uint c, uint f, nint t);

    [DllImport("kernel32.dll")]
    static extern bool CloseHandle(nint h);

    [DllImport("kernel32.dll")]
    static extern bool GetConsoleScreenBufferInfo(nint h, out Bi b);

    [DllImport("kernel32.dll")]
    static extern bool GetConsoleCursorInfo(nint h, out Cur c);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    static extern bool ReadConsoleOutputW(nint h, [Out] Ci[] b, C s, C o, ref Sr r);

    [DllImport("kernel32.dll")]
    static extern nint CreateToolhelp32Snapshot(uint f, uint pid);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    static extern bool Process32FirstW(nint h, ref Pe p);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    static extern bool Process32NextW(nint h, ref Pe p);

    static int unida;

    public static bool Unir(int pid)
    {
        if (unida == pid)
        {
            return true;
        }

        FreeConsole();
        unida = 0;
        if (!AttachConsole(pid))
        {
            return false;
        }

        SetConsoleCtrlHandler(0, true); // un Ctrl+C del usuario va para su programa, no para el espejo
        unida = pid;
        return true;
    }

    public static void Separar()
    {
        FreeConsole();
        unida = 0;
    }

    /// <summary>Lo que se ve ahora en la consola a la que está unido, o null si no se puede leer.</summary>
    public static MarcoConsola? Leer()
    {
        nint h = CreateFileW("CONOUT$", LeerGenerico, CompartirLecturaEscritura, 0, AbrirExistente, 0, 0); // se abre cada vez: puede cambiar a la pantalla alternativa
        if (h is 0 or -1)
        {
            return null;
        }

        try
        {
            return Leer(h);
        }
        finally
        {
            CloseHandle(h);
        }
    }

    static MarcoConsola? Leer(nint h)
    {
        if (!GetConsoleScreenBufferInfo(h, out var b))
        {
            return null;
        }

        int w = b.Tam.X, alto = b.Vista.B - b.Vista.T + 1;
        if (w <= 0 || alto <= 0 || w * alto > MaxCeldas)
        {
            return null;
        }

        var cs = new Ci[w * alto];
        var r = new Sr { L = 0, T = b.Vista.T, R = (short)(w - 1), B = b.Vista.B };
        if (!ReadConsoleOutputW(h, cs, new C { X = (short)w, Y = (short)alto }, default, ref r))
        {
            return null;
        }

        GetConsoleCursorInfo(h, out var cur);
        var texto = TextoConsola.Celdas([.. cs.Select(x => (char)x.Car)]);
        return new MarcoConsola(w, alto, texto, [.. cs.Select(x => (int)x.Atr)], b.Cur.X, b.Cur.Y - b.Vista.T, cur.Visible != 0);
    }

    /// <summary>Procesos hijos de <paramref name="padre"/> (las consolas de cada pestaña), sin contar OpenConsole.</summary>
    public static IReadOnlyList<int> Hijos(uint padre)
    {
        var l = new List<int>();
        nint s = CreateToolhelp32Snapshot(InstantaneaProcesos, 0);
        try
        {
            var p = new Pe { N = (uint)Marshal.SizeOf<Pe>() };
            for (bool ok = Process32FirstW(s, ref p); ok; ok = Process32NextW(s, ref p))
            {
                if (p.Padre == padre && !p.Exe.Equals("OpenConsole.exe", StringComparison.OrdinalIgnoreCase))
                {
                    l.Add((int)p.Pid);
                }
            }
        }
        finally
        {
            CloseHandle(s);
        }

        return l;
    }
}

/// <summary>
/// Capa sobre una Windows Terminal en L: copia su texto y lo recoloca alrededor del corte. No recibe el teclado, y del ratón
/// solo el botón izquierdo (lo retiene <see cref="RatonEspejo"/>), para elegir el texto tal como se ve.
/// </summary>
internal sealed class Espejo : FormaFlotante
{
    const double Suficiente = 0.5;
    const int FallosParaCambiar = 2, EsperaEncontrada = 700, EsperaBuscando = 300, MaxVentanasAlOrdenar = 400;

    [DllImport("user32.dll")]
    static extern bool SetLayeredWindowAttributes(nint h, uint c, byte a, uint f);

    readonly nint objetivo;
    readonly WebView2 web = new() { Dock = DockStyle.Fill, DefaultBackgroundColor = Color.FromArgb(12, 12, 12) };
    readonly Temporizador reloj = new() { Interval = 40 };
    readonly object cerrojo = new();
    readonly RatonEspejo raton;

    // Lo que averigua el hilo de fondo: dónde está el texto dentro de la ventana y qué consola es.
    Rectangle zona; // relativa a la ventana
    Size tamanoZona; // tamaño de la ventana cuando se midió
    volatile bool encontrada, cerrando;
    MarcoConsola? ultimo;
    bool lista, focoEnviado;
    string corteEnviado = "";

    public Espejo(nint ventana)
        : base("HyperWindows.Espejo", Estilos.NoActiva | Estilos.Herramienta | Estilos.PorCapas | Estilos.Transparente)
    {
        objetivo = ventana;
        BackColor = Color.FromArgb(12, 12, 12);
        Bounds = new Rectangle(-32000, -32000, 900, 500); // fuera de la vista hasta tener algo que enseñar
        Controls.Add(web);
        Load += async (_, _) => await Empezar().ConfigureAwait(true);
        reloj.Tick += (_, _) => Tic();
        raton = new RatonEspejo(SobreTexto, (e, p, n) => BeginInvoke(() => AlRaton(e, p, n)));
        FormClosed += (_, _) =>
        {
            cerrando = true;
            reloj.Stop();
        };
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        SetLayeredWindowAttributes(Handle, 0, 255, 2);
    }

    async Task Empezar()
    {
        try
        {
            await Pagina.Preparar(web, "espejo.html").ConfigureAwait(true);
            web.CoreWebView2.WebMessageReceived += (_, e) => Recibir(PeticionPagina.Leer(e.WebMessageAsJson));
            new Thread(Buscar) { IsBackground = true }.Start();
            reloj.Start();
        }
        catch (Exception e) when (e is COMException or InvalidOperationException or IOException or Microsoft.Web.WebView2.Core.WebView2RuntimeNotFoundException)
        {
            Close();
        }
    }

    void Enviar(string json) => web.CoreWebView2?.PostWebMessageAsJson(json);

    /// <summary>La página avisa de que está lista (al cargar o recargar: hay que mandarle todo) o pide copiar lo elegido.</summary>
    void Recibir(PeticionPagina p)
    {
        if (p.Tipo != TipoPeticion.Copiar)
        {
            (lista, ultimo, corteEnviado) = (true, null, "");
            return;
        }

        try
        {
            Clipboard.SetText(p.Texto);
        }
        catch (Exception e) when (e is ExternalException or ArgumentException)
        {
            // Portapapeles ocupado por otro programa o texto vacío.
        }
    }

    /// <summary>¿El punto cae sobre el texto que enseña el espejo? No, si delante hay otra ventana (la central, un menú…).</summary>
    bool SobreTexto(Point p) => Left > -30000 && Bounds.Contains(p) && Win32.RaizEn(p) == objetivo;

    void AlRaton(EventoRaton e, Point p, int clics)
    {
        if (e == EventoRaton.Abajo)
        {
            Win32.TraerAlFrente(objetivo); // el clic no le ha llegado: para escribir en ella, hay que activarla
        }

        Enviar(MensajesPagina.Raton(e, p.X - Left, p.Y - Top, clics));
    }

    /// <summary>Hilo de fondo: compara lo que enseña la ventana con cada consola hasta dar con la suya. Se repite por si cambias de pestaña.</summary>
    void Buscar()
    {
        _ = Win32.GetWindowThreadProcessId(objetivo, out var pidWT);
        int fallos = 0;
        while (!cerrando)
        {
            try
            {
                fallos = Comprobar(pidWT, fallos);
            }
            catch (Exception e) when (e is ElementNotAvailableException or COMException or InvalidOperationException or TimeoutException)
            {
                encontrada = false;
            }

            Thread.Sleep(encontrada ? EsperaEncontrada : EsperaBuscando);
        }
    }

    /// <summary>Mira si la consola unida sigue siendo la que se ve y, si no, busca otra. Devuelve los fallos seguidos.</summary>
    int Comprobar(uint pidWT, int fallos)
    {
        if (TextoVisible() is not { } filas)
        {
            encontrada = false;
            return fallos;
        }

        bool bien;
        lock (cerrojo)
        {
            bien = encontrada && ConsolaAjena.Leer() is { } m && TextoConsola.Parecido(m.Filas(), filas) >= Suficiente;
        }

        if (bien)
        {
            return 0;
        }

        // Mientras sale texto nuevo la comparación falla a ratos: solo se cambia con dos fallos seguidos.
        if (encontrada && fallos + 1 < FallosParaCambiar)
        {
            return fallos + 1;
        }

        Unirse(pidWT, filas);
        return 0;
    }

    /// <summary>Texto que enseña la ventana ahora mismo, y de paso dónde. Null si está partida en paneles: no se sabe qué va en cada sitio.</summary>
    IReadOnlyList<string>? TextoVisible()
    {
        var raiz = AutomationElement.FromHandle(objetivo);
        var condicion = new PropertyCondition(AutomationElement.ClassNameProperty, "TermControl");
        var t = raiz.FindFirst(TreeScope.Descendants, condicion);
        if (t == null || raiz.FindAll(TreeScope.Descendants, condicion).Count != 1 || !t.TryGetCurrentPattern(TextPattern.Pattern, out var patron))
        {
            return null;
        }

        var r = t.Current.BoundingRectangle;
        var v = Win32.Ventana(objetivo);
        lock (cerrojo)
        {
            zona = new Rectangle((int)r.X - v.Left, (int)r.Y - v.Top, (int)r.Width, (int)r.Height);
            tamanoZona = v.Size;
        }

        return TextoConsola.Lineas(string.Join("\n", ((TextPattern)patron).GetVisibleRanges().Select(x => x.GetText(-1))));
    }

    /// <summary>Se une a la consola hija que más se parece a lo que se ve.</summary>
    void Unirse(uint pidWT, IReadOnlyList<string> filas)
    {
        double mejor = Suficiente;
        int pid = 0;
        foreach (var h in ConsolaAjena.Hijos(pidWT))
        {
            lock (cerrojo)
            {
                if (ConsolaAjena.Unir(h) && ConsolaAjena.Leer() is { } m && TextoConsola.Parecido(m.Filas(), filas) is var p && p > mejor)
                {
                    (mejor, pid) = (p, h);
                }
            }
        }

        lock (cerrojo)
        {
            encontrada = pid != 0 && ConsolaAjena.Unir(pid);
            if (!encontrada)
            {
                ConsolaAjena.Separar();
            }
        }
    }

    void Tic()
    {
        nint centro = VentanasWin32.Corte(objetivo);
        if (!Win32.IsWindow(objetivo) || centro == 0 || !Win32.IsWindow(centro) || Win32.FindWindowW(null, Atajos.Titulo) == 0)
        {
            Close();
            return;
        }

        if (lista)
        {
            Copiar(centro);
        }
    }

    void Copiar(nint centro)
    {
        if (!encontrada || !SeVen(centro))
        {
            Apartar();
            return;
        }

        MarcoConsola? m;
        Rectangle z;
        Size tz;
        lock (cerrojo)
        {
            (m, z, tz) = (encontrada ? ConsolaAjena.Leer() : null, zona, tamanoZona);
        }

        // Si ha cambiado de tamaño, la zona de texto crece o mengua lo mismo.
        var v = Win32.Ventana(objetivo);
        var sitio = new Rectangle(v.Left + z.X, v.Top + z.Y, z.Width + (v.Width - tz.Width), z.Height + (v.Height - tz.Height));
        if (m == null || sitio.Width < 100 || sitio.Height < 60)
        {
            encontrada &= m != null;
            Apartar();
            return;
        }

        if (Bounds != sitio)
        {
            Bounds = sitio;
        }

        Ordenar(centro);
        EnviarCambios(m);
    }

    bool SeVen(nint centro) =>
        !Win32.Oculta(objetivo) && Win32.IsWindowVisible(objetivo) && !Win32.IsIconic(objetivo) && !Win32.IsZoomed(objetivo)
        && !Win32.IsIconic(centro) && !Win32.IsZoomed(centro);

    void EnviarCambios(MarcoConsola m)
    {
        var s = MensajesPagina.Corte(Pagina.CorteDe(objetivo, web, false));
        if (s != corteEnviado)
        {
            corteEnviado = s;
            Enviar(s);
        }

        bool foco = Win32.GetForegroundWindow() == objetivo;
        if (m.Igual(ultimo) && foco == focoEnviado)
        {
            return;
        }

        (ultimo, focoEnviado) = (m, foco);
        Enviar(MensajesPagina.Marco(m, foco));
    }

    void Apartar()
    {
        if (Left > -30000)
        {
            Location = new Point(-32000, -32000);
        }
    }

    /// <summary>Por encima de su terminal y por debajo de la central y del contorno.</summary>
    void Ordenar(nint centro)
    {
        nint tope = centro, sig = Win32.Siguiente(centro);
        if (sig != 0 && Win32.Titulo(sig) == "HyperWindows.Fondo")
        {
            tope = sig;
        }

        bool encima = Win32.SiempreEncima(tope);
        if (encima == Win32.SiempreEncima(Handle) && YaDebajo(tope))
        {
            return;
        }

        if (!encima)
        {
            Win32.SetWindowPos(Handle, Win32.NoEncima, 0, 0, 0, 0, 0x13);
        }

        Win32.SetWindowPos(Handle, tope, 0, 0, 0, 0, 0x13);
    }

    /// <summary>¿Está ya entre <paramref name="tope"/> y su terminal?</summary>
    bool YaDebajo(nint tope)
    {
        nint h = tope;
        for (int i = 0; i < MaxVentanasAlOrdenar && (h = Win32.Siguiente(h)) != 0 && h != objetivo; i++)
        {
            if (h == Handle)
            {
                return true;
            }
        }

        return false;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            raton.Dispose();
            reloj.Dispose();
            web.Dispose();
        }

        base.Dispose(disposing);
    }
}
