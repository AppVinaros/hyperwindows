using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Windows.Automation;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
namespace HyperWindows.Terminal;

/// Lectura (solo lectura) de la consola de otro proceso. Cada proceso solo puede estar unido a una, por eso hay un espejo por ventana.
static class ConsolaAjena
{
    [StructLayout(LayoutKind.Sequential)] struct C { public short X, Y; }
    [StructLayout(LayoutKind.Sequential)] struct SR { public short L, T, R, B; }
    [StructLayout(LayoutKind.Sequential)] struct CI { public ushort Car, Atr; }
    [StructLayout(LayoutKind.Sequential)] struct BI { public C Tam, Cur; public ushort At; public SR Vista; public C Max; }
    [StructLayout(LayoutKind.Sequential)] struct CUR { public uint Tam; public int Visible; }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct PE { public uint n, uso, pid; public nint heap; public uint mod, hilos, padre; public int pri; public uint f; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string exe; }
    [DllImport("kernel32.dll")] static extern bool AttachConsole(int pid);
    [DllImport("kernel32.dll")] static extern bool FreeConsole();
    [DllImport("kernel32.dll")] static extern bool SetConsoleCtrlHandler(nint h, bool a);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern nint CreateFileW(string n, uint a, uint s, nint p, uint c, uint f, nint t);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(nint h);
    [DllImport("kernel32.dll")] static extern bool GetConsoleScreenBufferInfo(nint h, out BI b);
    [DllImport("kernel32.dll")] static extern bool GetConsoleCursorInfo(nint h, out CUR c);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool ReadConsoleOutputW(nint h, [Out] CI[] b, C s, C o, ref SR r);
    [DllImport("kernel32.dll")] static extern nint CreateToolhelp32Snapshot(uint f, uint pid);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool Process32FirstW(nint h, ref PE p);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool Process32NextW(nint h, ref PE p);

    public record Marco(int W, int H, string Texto, int[] Atributos, int Cx, int Cy, bool Cursor)
    {
        public string[] Filas() => Enumerable.Range(0, H).Select(y => new string(Enumerable.Range(y * W, W).Where(i => (Atributos[i] & 0x200) == 0).Select(i => Texto[i]).ToArray()).TrimEnd()).ToArray();
        public bool Igual(Marco? o) => o != null && W == o.W && H == o.H && Cx == o.Cx && Cy == o.Cy && Cursor == o.Cursor && Texto == o.Texto && Atributos.AsSpan().SequenceEqual(o.Atributos);
    }

    static int unida;
    public static bool Unir(int pid)
    {
        if (unida == pid) return true;
        FreeConsole();
        unida = 0;
        if (!AttachConsole(pid)) return false;
        SetConsoleCtrlHandler(0, true); // un Ctrl+C del usuario va para su programa, no para el espejo
        unida = pid;
        return true;
    }
    public static void Separar() { FreeConsole(); unida = 0; }

    public static Marco? Leer()
    {
        nint h = CreateFileW("CONOUT$", 0x80000000, 3, 0, 3, 0, 0); // se abre cada vez: puede cambiar a la pantalla alternativa
        if (h is 0 or -1) return null;
        try
        {
            if (!GetConsoleScreenBufferInfo(h, out var b)) return null;
            int w = b.Tam.X, alto = b.Vista.B - b.Vista.T + 1;
            if (w <= 0 || alto <= 0 || w * alto > 200000) return null;
            var cs = new CI[w * alto];
            var r = new SR { L = 0, T = b.Vista.T, R = (short)(w - 1), B = b.Vista.B };
            if (!ReadConsoleOutputW(h, cs, new C { X = (short)w, Y = (short)alto }, default, ref r)) return null;
            GetConsoleCursorInfo(h, out var cur);
            var t = new char[cs.Length];
            var a = new int[cs.Length];
            for (int i = 0; i < cs.Length; i++) { t[i] = cs[i].Car < 32 || char.IsSurrogate((char)cs[i].Car) ? ' ' : (char)cs[i].Car; a[i] = cs[i].Atr; }
            // Emojis e iconos de fuera del plano básico llegan en dos celdas, una mitad en cada una: se conservan juntas.
            for (int i = 0; i + 1 < cs.Length; i++)
                if (char.IsSurrogatePair((char)cs[i].Car, (char)cs[i + 1].Car)) { t[i] = (char)cs[i].Car; t[i + 1] = (char)cs[i + 1].Car; i++; }
            return new Marco(w, alto, new string(t), a, b.Cur.X, b.Cur.Y - b.Vista.T, cur.Visible != 0);
        }
        finally { CloseHandle(h); }
    }

    public static List<int> Hijos(uint padre)
    {
        var l = new List<int>();
        nint s = CreateToolhelp32Snapshot(2, 0);
        var p = new PE { n = (uint)Marshal.SizeOf<PE>() };
        for (bool ok = Process32FirstW(s, ref p); ok; ok = Process32NextW(s, ref p))
            if (p.padre == padre && !p.exe.Equals("OpenConsole.exe", StringComparison.OrdinalIgnoreCase)) l.Add((int)p.pid);
        CloseHandle(s);
        return l;
    }
}

/// Capa sobre una Windows Terminal en L: copia su texto y lo recoloca alrededor del corte. No recibe ratón ni teclado.
class Espejo : Form
{
    [StructLayout(LayoutKind.Sequential)] struct RECT { public int L, T, R, B; }
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern nint GetPropW(nint h, string n);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern nint FindWindowW(string? c, string t);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowTextW(nint h, StringBuilder s, int n);
    [DllImport("user32.dll")] static extern bool IsWindow(nint h);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(nint h);
    [DllImport("user32.dll")] static extern bool IsIconic(nint h);
    [DllImport("user32.dll")] static extern bool IsZoomed(nint h);
    [DllImport("user32.dll")] static extern nint GetForegroundWindow();
    [DllImport("user32.dll")] static extern nint GetWindow(nint h, uint c);
    [DllImport("user32.dll")] static extern bool GetWindowRect(nint h, out RECT r);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(nint h, out uint pid);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] static extern nint GetWindowLongPtr(nint h, int i);
    [DllImport("user32.dll")] static extern bool SetWindowPos(nint h, nint tras, int x, int y, int w, int hh, uint f);
    [DllImport("user32.dll")] static extern bool SetLayeredWindowAttributes(nint h, uint c, byte a, uint f);
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(nint h, int a, out RECT r, int n);
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(nint h, int a, out int r, int n);

    readonly nint objetivo;
    readonly WebView2 web = new() { Dock = DockStyle.Fill, DefaultBackgroundColor = Color.FromArgb(12, 12, 12) };
    readonly System.Windows.Forms.Timer reloj = new() { Interval = 40 };
    readonly object cerrojo = new();
    // Lo que averigua el hilo de fondo: dónde está el texto dentro de la ventana y qué consola es.
    Rectangle zona;      // relativa a la ventana
    Size tamanoZona;     // tamaño de la ventana cuando se midió
    volatile bool encontrada, cerrando;
    ConsolaAjena.Marco? ultimo;
    bool lista, focoEnviado;
    string corteEnviado = "";

    public Espejo(nint ventana)
    {
        objetivo = ventana;
        Text = "HyperWindows.Espejo";
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        AutoScaleMode = AutoScaleMode.None;
        BackColor = Color.FromArgb(12, 12, 12);
        Bounds = new Rectangle(-32000, -32000, 900, 500); // fuera de la vista hasta tener algo que enseñar
        Controls.Add(web);
        Load += async (_, _) =>
        {
            try { await Preparar(); }
            catch (Exception e) when (e is COMException or InvalidOperationException or IOException) { Close(); }
        };
        reloj.Tick += (_, _) => Tic();
        FormClosed += (_, _) => { cerrando = true; reloj.Stop(); };
    }

    protected override bool ShowWithoutActivation => true;
    protected override CreateParams CreateParams
    {
        // no activa · herramienta · por capas · transparente al ratón
        get { var c = base.CreateParams; c.ExStyle |= 0x08000000 | 0x80 | 0x80000 | 0x20; return c; }
    }
    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); SetLayeredWindowAttributes(Handle, 0, 255, 2); }

    async Task Preparar()
    {
        var datos = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HyperWindows", "Terminal");
        await web.EnsureCoreWebView2Async(await CoreWebView2Environment.CreateAsync(null, datos));
        var w = web.CoreWebView2;
        w.SetVirtualHostNameToFolderMapping("terminal.local", Path.Combine(AppContext.BaseDirectory, "web"), CoreWebView2HostResourceAccessKind.Deny);
        w.NavigationStarting += (_, e) => { if (!e.Uri.StartsWith("https://terminal.local/")) e.Cancel = true; };
        w.WebMessageReceived += (_, _) => { lista = true; ultimo = null; corteEnviado = ""; };
        w.Navigate("https://terminal.local/espejo.html");
        new Thread(Buscar) { IsBackground = true }.Start();
        reloj.Start();
    }

    void Enviar(object o) => web.CoreWebView2?.PostWebMessageAsJson(JsonSerializer.Serialize(o));

    static string[] Lineas(string t) => t.Replace("\r", "").Split('\n').Select(x => x.TrimEnd()).ToArray();

    /// Parte de las filas con texto que aparecen igual en los dos sitios.
    static double Parecido(string[] a, string[] b)
    {
        var x = a.Where(s => s.Length > 3).ToList();
        if (x.Count == 0) return a.Any(s => s.Length > 0) && a.Where(s => s.Length > 0).All(b.Contains) ? 0.7 : 0;
        var y = b.ToHashSet();
        return x.Count(y.Contains) / (double)x.Count;
    }

    /// Hilo de fondo: compara lo que enseña la ventana con cada consola hasta dar con la suya. Se repite por si cambias de pestaña.
    void Buscar()
    {
        GetWindowThreadProcessId(objetivo, out var pidWT);
        int fallos = 0;
        while (!cerrando)
        {
            try
            {
                var raiz = AutomationElement.FromHandle(objetivo);
                var t = raiz.FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.ClassNameProperty, "TermControl"));
                // Con la ventana partida en paneles no se sabe qué texto va en cada sitio: mejor no tapar nada.
                int paneles = raiz.FindAll(TreeScope.Descendants, new PropertyCondition(AutomationElement.ClassNameProperty, "TermControl")).Count;
                if (t != null && paneles == 1 && t.TryGetCurrentPattern(TextPattern.Pattern, out var patron))
                {
                    var r = t.Current.BoundingRectangle;
                    GetWindowRect(objetivo, out var v);
                    var filas = Lineas(string.Join("\n", ((TextPattern)patron).GetVisibleRanges().Select(x => x.GetText(-1))));
                    bool bien;
                    lock (cerrojo)
                    {
                        zona = new Rectangle((int)r.X - v.L, (int)r.Y - v.T, (int)r.Width, (int)r.Height);
                        tamanoZona = new Size(v.R - v.L, v.B - v.T);
                        bien = encontrada && ConsolaAjena.Leer() is { } m && Parecido(m.Filas(), filas) >= 0.5;
                    }
                    if (bien) fallos = 0;
                    else if (!encontrada || ++fallos >= 2)
                    {
                        // Mientras sale texto nuevo la comparación falla a ratos: solo se cambia con dos fallos seguidos.
                        double mejor = 0.5; int pid = 0;
                        foreach (var h in ConsolaAjena.Hijos(pidWT))
                            lock (cerrojo)
                                if (ConsolaAjena.Unir(h) && ConsolaAjena.Leer() is { } m && Parecido(m.Filas(), filas) is var p && p > mejor) { mejor = p; pid = h; }
                        lock (cerrojo) { encontrada = pid != 0 && ConsolaAjena.Unir(pid); if (!encontrada) ConsolaAjena.Separar(); }
                        fallos = 0;
                    }
                }
                else encontrada = false;
            }
            catch (Exception e) when (e is ElementNotAvailableException or COMException or InvalidOperationException or TimeoutException) { encontrada = false; }
            Thread.Sleep(encontrada ? 700 : 300);
        }
    }

    void Tic()
    {
        nint centro = GetPropW(objetivo, "HyperWindows.Corte");
        if (!IsWindow(objetivo) || centro == 0 || !IsWindow(centro) || FindWindowW(null, "HyperWindows.Atajos") == 0) { Close(); return; }
        if (!lista) return;
        bool oculta = DwmGetWindowAttribute(objetivo, 14, out int c1, 4) == 0 && c1 != 0;
        if (!encontrada || oculta || !IsWindowVisible(objetivo) || IsIconic(objetivo) || IsZoomed(objetivo) || IsIconic(centro) || IsZoomed(centro)) { Apartar(); return; }

        ConsolaAjena.Marco? m; Rectangle z; Size tz;
        lock (cerrojo) { m = encontrada ? ConsolaAjena.Leer() : null; z = zona; tz = tamanoZona; }
        if (m == null) { encontrada = false; Apartar(); return; }

        GetWindowRect(objetivo, out var v);
        // Si ha cambiado de tamaño, la zona de texto crece o mengua lo mismo.
        var sitio = new Rectangle(v.L + z.X, v.T + z.Y, z.Width + (v.R - v.L - tz.Width), z.Height + (v.B - v.T - tz.Height));
        if (sitio.Width < 100 || sitio.Height < 60) { Apartar(); return; }
        if (Bounds != sitio) Bounds = sitio;
        Ordenar(centro);

        object? corte = null;
        if (DwmGetWindowAttribute(centro, 9, out RECT k, 16) == 0)
        {
            int sep = Ventana.Separacion(objetivo);
            var r = web.RectangleToClient(Rectangle.Inflate(Rectangle.FromLTRB(k.L, k.T, k.R, k.B), sep, sep));
            if (r.IntersectsWith(web.ClientRectangle)) corte = new { x1 = r.Left, y1 = r.Top, x2 = r.Right, y2 = r.Bottom };
        }
        var s = JsonSerializer.Serialize(corte);
        if (s != corteEnviado) { corteEnviado = s; Enviar(new { t = "corte", r = corte }); }
        bool foco = GetForegroundWindow() == objetivo;
        if (m.Igual(ultimo) && foco == focoEnviado) return;
        ultimo = m; focoEnviado = foco;
        Enviar(new { t = "marco", w = m.W, h = m.H, s = m.Texto, a = m.Atributos, cx = m.Cx, cy = m.Cy, cv = m.Cursor, foco });
    }

    void Apartar() { if (Left > -30000) Location = new Point(-32000, -32000); }

    /// Por encima de su terminal y por debajo de la central y del contorno.
    void Ordenar(nint centro)
    {
        nint tope = centro, sig = GetWindow(centro, 2);
        var t = new StringBuilder(64);
        if (sig != 0 && GetWindowTextW(sig, t, 64) > 0 && t.ToString() == "HyperWindows.Fondo") tope = sig;
        bool encima = (GetWindowLongPtr(tope, -20) & 8) != 0;
        if (encima == ((GetWindowLongPtr(Handle, -20) & 8) != 0))
        {
            nint h = tope;
            for (int i = 0; i < 400 && (h = GetWindow(h, 2)) != 0 && h != objetivo; i++) if (h == Handle) return;
        }
        if (!encima) SetWindowPos(Handle, -2, 0, 0, 0, 0, 0x13);
        SetWindowPos(Handle, tope, 0, 0, 0, 0, 0x13);
    }
}
