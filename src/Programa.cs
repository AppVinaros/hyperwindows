using System.Diagnostics;
using System.IO;
using System.Windows.Forms.Integration;
namespace HyperWindows;

/// Ventana invisible: recibe los atajos globales y los recados de otras copias del programa.
class Atajos : NativeWindow, IDisposable
{
    public const string Titulo = "HyperWindows.Atajos";
    public const int Abrir = 0x8001, Salir = 0x8002;
    public event Action<int>? Pulsado;
    public event Action<int>? Recado;

    public Atajos() => CreateHandle(new CreateParams { Caption = Titulo });

    public bool Registrar(int id, Keys k)
    {
        Win32.UnregisterHotKey(Handle, id);
        if (k == Keys.None) return true;
        uint m = 0x4000; // sin repetición
        if (k.HasFlag(Keys.Alt)) m |= 1;
        if (k.HasFlag(Keys.Control)) m |= 2;
        if (k.HasFlag(Keys.Shift)) m |= 4;
        return Win32.RegisterHotKey(Handle, id, m, (uint)(k & Keys.KeyCode));
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x312) Pulsado?.Invoke((int)m.WParam);
        else if (m.Msg is Abrir or Salir) Recado?.Invoke(m.Msg);
        base.WndProc(ref m);
    }
    public void Dispose() { Win32.UnregisterHotKey(Handle, 1); Win32.UnregisterHotKey(Handle, 2); DestroyHandle(); }
}

/// Une el motor, el icono de la bandeja y la ventana de ajustes.
class Programa : ApplicationContext
{
    readonly bool prueba;
    readonly Motor motor;
    readonly Atajos atajos = new();
    readonly PanelAcople panel;
    readonly Tirador tirador;
    readonly NotifyIcon icono;
    readonly ToolStripMenuItem activo, centrar;
    readonly Dictionary<Modo, ToolStripMenuItem> modos = [];
    VentanaAjustes? ventana;
    Bienvenida? bienvenida;

    public Ajustes Ajustes { get; private set; }
    public int Colocadas => motor.Colocadas;
    public bool AtajoOcupado1 { get; private set; }
    public bool AtajoOcupado2 { get; private set; }
    public event Action? Cambiado;

    public Programa(Ajustes a, bool prueba)
    {
        (Ajustes, this.prueba) = (a, prueba);
        Aspecto(a);
        motor = new Motor(a.Modo) { Activo = a.Activo, AdaptarTexto = a.Texto, AjustarOtras = a.Otras, DoblarOtras = a.Doblar, Huecos = a.Huecos, Automatico = a.Automatico };
        panel = new PanelAcople(motor) { Activo = a.Activo && a.Panel };
        tirador = new Tirador(motor);

        var dibujo = new Icon(Path.Combine(AppContext.BaseDirectory, "icono.ico"), SystemInformation.SmallIconSize);
        icono = new NotifyIcon { Icon = dibujo, Text = "HyperWindows", Visible = true };
        motor.Aviso = Avisar;

        var menu = new ContextMenuStrip();
        menu.Items.Add(new ToolStripMenuItem("Abrir HyperWindows", null, (_, _) => Mostrar()) { Font = new Font(menu.Font, FontStyle.Bold) });
        activo = new ToolStripMenuItem("Activo", null, (_, _) => Cambiar(Ajustes with { Activo = !Ajustes.Activo }));
        centrar = new ToolStripMenuItem("Centrar o soltar la ventana activa", null, (_, _) => motor.Alternar());
        menu.Items.AddRange([activo, new ToolStripSeparator(), centrar]);
        menu.Items.Add("Abrir una terminal en L", null, (_, _) => AbrirTerminal());
        menu.Items.Add(new ToolStripSeparator());
        foreach (var (m, t) in new[] { (Modo.EnL, "En L"), (Modo.Molinete, "Molinete"), (Modo.Columnas, "Columnas") })
            menu.Items.Add(modos[m] = new ToolStripMenuItem(t, null, (_, _) => Cambiar(Ajustes with { Modo = m })));
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Salir", null, (_, _) => ExitThread());
        icono.ContextMenuStrip = menu;
        icono.MouseClick += (_, e) => { if (e.Button == MouseButtons.Left) Mostrar(); };

        atajos.Pulsado += id =>
        {
            if (id == 1) motor.Alternar();
            else Cambiar(Ajustes with { Modo = Ajustes.Modo switch { Modo.EnL => Modo.Molinete, Modo.Molinete => Modo.Columnas, _ => Modo.EnL } });
        };
        atajos.Recado += r => { if (r == Atajos.Abrir) Mostrar(); else ExitThread(); };
        PonerAtajos();
        if (AtajoOcupado1 || AtajoOcupado2) Avisar("Otro programa ya usa uno de los atajos de teclado. Puedes cambiarlo en HyperWindows, en «Atajos».");
        PintarMenu();
    }

    void Avisar(string t) => icono.ShowBalloonTip(3000, "HyperWindows", t, ToolTipIcon.Info);

    static void Aspecto(Ajustes a)
    {
        Distribucion.Separacion = a.Separacion;
        Fondo.Linea = a.Contorno switch
        {
            Contorno.Ninguno => Color.Transparent,
            Contorno.Windows => SystemColors.Highlight,
            Contorno.Naranja => Color.FromArgb(255, 138, 31),
            _ => Color.FromArgb(125, 125, 125),
        };
        Win32.Excluidas = new(a.Excluidas ?? [], StringComparer.OrdinalIgnoreCase);
    }

    void PonerAtajos()
    {
        if (prueba) return;
        AtajoOcupado1 = !atajos.Registrar(1, Ajustes.AtajoCentrar);
        AtajoOcupado2 = !atajos.Registrar(2, Ajustes.AtajoDistribucion);
    }
    /// Mientras se graba un atajo nuevo, los actuales no deben dispararse.
    public void PausarAtajos(bool pausa)
    {
        if (pausa) { atajos.Registrar(1, Keys.None); atajos.Registrar(2, Keys.None); } else PonerAtajos();
    }

    /// Único camino para cambiar algo: lo aplica al momento, lo guarda y avisa a la ventana y al menú.
    public void Cambiar(Ajustes n)
    {
        var v = Ajustes;
        Ajustes = n;
        Aspecto(n);
        if (v.Modo != n.Modo) motor.CambiarModo(n.Modo);
        if (v.Texto != n.Texto) motor.AdaptarTexto = n.Texto;
        motor.AjustarOtras = n.Otras;
        motor.DoblarOtras = n.Doblar;
        motor.Huecos = n.Huecos;
        if (v.Automatico != n.Automatico) motor.Automatico = n.Automatico;
        motor.Activo = n.Activo;
        panel.Activo = n.Activo && n.Panel;
        if (v.Separacion != n.Separacion || v.Contorno != n.Contorno) motor.Refrescar();
        if (!(v.Excluidas ?? []).SequenceEqual(n.Excluidas ?? [])) motor.Reiniciar();
        if (v.AtajoCentrar != n.AtajoCentrar || v.AtajoDistribucion != n.AtajoDistribucion) PonerAtajos();
        if (!prueba && !n.Guardar()) Avisar("No se han podido guardar los ajustes. Seguirán activos hasta que cierres el programa.");
        PintarMenu();
        Cambiado?.Invoke();
    }

    void PintarMenu()
    {
        activo.Checked = Ajustes.Activo;
        centrar.ShortcutKeyDisplayString = Nombre(Ajustes.AtajoCentrar);
        centrar.Enabled = Ajustes.Activo;
        foreach (var (m, i) in modos) i.Checked = m == Ajustes.Modo;
        icono.Text = Ajustes.Activo ? "HyperWindows" : "HyperWindows (en pausa)";
    }

    public static string Nombre(Keys k)
    {
        if (k == Keys.None) return "Sin atajo";
        var t = k & Keys.KeyCode;
        var n = t is >= Keys.D0 and <= Keys.D9 ? ((char)t).ToString() : t switch
        {
            Keys.Left => "Izquierda", Keys.Right => "Derecha", Keys.Up => "Arriba", Keys.Down => "Abajo", Keys.Space => "Espacio", Keys.Return => "Intro",
            Keys.PageUp => "Re Pág", Keys.PageDown => "Av Pág", Keys.Home => "Inicio", Keys.End => "Fin", Keys.Insert => "Insert", _ => t.ToString(),
        };
        return (k.HasFlag(Keys.Control) ? "Ctrl+" : "") + (k.HasFlag(Keys.Alt) ? "Alt+" : "") + (k.HasFlag(Keys.Shift) ? "Mayús+" : "") + n;
    }

    public void AbrirTerminal()
    {
        try { Process.Start(Environment.ProcessPath!, "--terminal")?.Dispose(); }
        catch (System.ComponentModel.Win32Exception) { Avisar("No se ha podido abrir la terminal."); }
    }

    public void Mostrar()
    {
        if (!Ajustes.TutorialVisto && bienvenida == null) { Ensenar(); return; } // la primera vez, el tutorial
        if (ventana == null)
        {
            PrepararWpf();
            ventana = new VentanaAjustes(this);
            ventana.Closed += (_, _) => ventana = null;
        }
        Traer(ventana);
    }

    public void Ensenar()
    {
        if (bienvenida == null)
        {
            PrepararWpf();
            bienvenida = new Bienvenida(this);
            bienvenida.Closed += (_, _) => bienvenida = null;
        }
        Traer(bienvenida);
    }
    public void TutorialVisto() { if (!Ajustes.TutorialVisto) Cambiar(Ajustes with { TutorialVisto = true }); }

    static void PrepararWpf()
    {
        if (System.Windows.Application.Current == null)
            _ = new System.Windows.Application { ShutdownMode = System.Windows.ShutdownMode.OnExplicitShutdown, ThemeMode = System.Windows.ThemeMode.System };
    }
    static void Traer(System.Windows.Window v)
    {
        if (!v.IsVisible)
        {
            ElementHost.EnableModelessKeyboardInterop(v); // el bucle de mensajes es de WinForms
            v.Show();
        }
        if (v.WindowState == System.Windows.WindowState.Minimized) v.WindowState = System.Windows.WindowState.Normal;
        v.Activate();
    }

    protected override void ExitThreadCore()
    {
        bienvenida?.Close();
        ventana?.Close();
        icono.Visible = false;
        panel.Dispose();
        tirador.Dispose();
        motor.Dispose(); // devuelve las ventanas a su sitio
        icono.Dispose();
        atajos.Dispose();
        base.ExitThreadCore();
    }
}
