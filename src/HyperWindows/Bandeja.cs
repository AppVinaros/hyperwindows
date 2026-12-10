using System.IO;
using HyperWindows.Nucleo.Configuracion;
using HyperWindows.Nucleo.Geometria;
using HyperWindows.Nucleo.Plataforma;
using HyperWindows.Plataforma;

namespace HyperWindows;

/// <summary>Lo que se puede hacer desde el menú del icono.</summary>
internal sealed record AccionesBandeja(Action Abrir, Action<Ajustes> Cambiar, Action Centrar, Action AbrirTerminal, Action Salir);

/// <summary>Icono junto al reloj, con su menú y sus globos de aviso.</summary>
internal sealed class Bandeja : IAvisos, IDisposable
{
    readonly NotifyIcon icono;
    readonly Icon dibujo;
    readonly ContextMenuStrip menu = new();
    readonly ToolStripMenuItem activo = new("Activo"), centrar = new("Centrar o soltar la ventana activa");
    readonly Dictionary<Modo, ToolStripMenuItem> modos = [];
    Ajustes ajustes = new();
    Action? alPulsarAviso;

    public Bandeja()
    {
        dibujo = new Icon(Path.Combine(AppContext.BaseDirectory, "icono.ico"), SystemInformation.SmallIconSize);
        icono = new NotifyIcon { Icon = dibujo, Text = "HyperWindows", Visible = true, ContextMenuStrip = menu };
        icono.BalloonTipClicked += (_, _) =>
        {
            var a = alPulsarAviso;
            alPulsarAviso = null;
            a?.Invoke();
        };
    }

    /// <summary>Monta el menú. Se hace aparte porque el programa necesita la bandeja (para avisar) antes de tener sus acciones.</summary>
    public void Preparar(AccionesBandeja a)
    {
        ArgumentNullException.ThrowIfNull(a);
        menu.Items.Add(new ToolStripMenuItem("Abrir HyperWindows", null, (_, _) => a.Abrir()) { Font = new Font(menu.Font, FontStyle.Bold) });
        activo.Click += (_, _) => a.Cambiar(ajustes with { Activo = !ajustes.Activo });
        centrar.Click += (_, _) => a.Centrar();
        menu.Items.Add(activo);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(centrar);
        menu.Items.Add("Abrir una terminal en L", null, (_, _) => a.AbrirTerminal());
        menu.Items.Add(new ToolStripSeparator());
        foreach (var m in DibujoDistribucion.Modos)
        {
            menu.Items.Add(modos[m] = new ToolStripMenuItem(DibujoDistribucion.Nombre(m), null, (_, _) => a.Cambiar(ajustes with { Modo = m })));
        }

        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Salir", null, (_, _) => a.Salir());
        icono.MouseClick += (_, e) =>
        {
            if (e.Button == MouseButtons.Left)
            {
                a.Abrir();
            }
        };
    }

    /// <summary>Pone el menú al día con los ajustes.</summary>
    public void Pintar(Ajustes a, string atajoCentrar)
    {
        ajustes = a ?? throw new ArgumentNullException(nameof(a));
        activo.Checked = a.Activo;
        centrar.ShortcutKeyDisplayString = atajoCentrar;
        centrar.Enabled = a.Activo;
        foreach (var (m, i) in modos)
        {
            i.Checked = m == a.Modo;
        }

        icono.Text = a.Activo ? "HyperWindows" : "HyperWindows (en pausa)";
    }

    public void Avisar(string texto)
    {
        alPulsarAviso = null;
        icono.ShowBalloonTip(3000, "HyperWindows", texto, ToolTipIcon.Info);
    }

    /// <summary>Aviso que hace algo al pulsarlo.</summary>
    public void Ofrecer(string texto, Action alPulsar)
    {
        icono.ShowBalloonTip(10000, "HyperWindows", texto, ToolTipIcon.Info);
        alPulsarAviso = alPulsar;
    }

    public void Dispose()
    {
        icono.Visible = false;
        icono.Dispose();
        menu.Dispose();
        activo.Dispose();
        centrar.Dispose();
        dibujo.Dispose();
    }
}

/// <summary>Ventana invisible: recibe los atajos globales y los recados de otras copias del programa.</summary>
internal sealed class Atajos : NativeWindow, IDisposable
{
    public const string Titulo = "HyperWindows.Atajos";
    public const int Abrir = 0x8001, Salir = 0x8002;
    public const int Centrar = 1, Distribucion = 2;
    const int WmTeclaRapida = 0x312;
    const uint SinRepeticion = 0x4000, ModAlt = 1, ModControl = 2, ModMayus = 4;

    public Atajos() => CreateHandle(new CreateParams { Caption = Titulo });

    public event EventHandler<int>? Pulsado;

    public event EventHandler<int>? Recado;

    /// <summary>Registra el atajo en Windows. false si otro programa ya lo usa.</summary>
    public bool Registrar(int id, Atajo a)
    {
        Win32.UnregisterHotKey(Handle, id);
        if (a.Vacio)
        {
            return true;
        }

        uint m = SinRepeticion | (a.ConAlt ? ModAlt : 0) | (a.ConControl ? ModControl : 0) | (a.ConMayus ? ModMayus : 0);
        return Win32.RegisterHotKey(Handle, id, m, (uint)a.Tecla);
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WmTeclaRapida)
        {
            Pulsado?.Invoke(this, (int)m.WParam);
        }
        else if (m.Msg is Abrir or Salir)
        {
            Recado?.Invoke(this, m.Msg);
        }

        base.WndProc(ref m);
    }

    public void Dispose()
    {
        Win32.UnregisterHotKey(Handle, Centrar);
        Win32.UnregisterHotKey(Handle, Distribucion);
        DestroyHandle();
    }
}
