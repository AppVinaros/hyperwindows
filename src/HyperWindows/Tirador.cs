using System.Drawing.Drawing2D;
using HyperWindows.Nucleo.Geometria;
using HyperWindows.Nucleo.Grupos;
using HyperWindows.Plataforma;
using Temporizador = System.Windows.Forms.Timer;

namespace HyperWindows;

/// <summary>Barra que aparece sobre los bordes de la central para cambiarle el tamaño, como la de la pantalla partida.</summary>
internal sealed class Tirador : FormaFlotante
{
    const int Alcance = 6, Punta = 18, Espera = 100;

    readonly IAccionesGrupos acciones;
    readonly IConsultaGrupos grupos;
    readonly Temporizador reloj = new() { Interval = 40 };
    (nint Centro, Borde Borde)? actual;
    Rectangle inicio;
    Point agarre;
    bool arrastrando;
    long desde;

    public Tirador(IAccionesGrupos acciones, IConsultaGrupos grupos)
        : base("HyperWindows.Tirador", Estilos.NoActiva | Estilos.Herramienta | Estilos.Encima)
    {
        (this.acciones, this.grupos) = (acciones, grupos);
        DoubleBuffered = true;
        ResizeRedraw = true;
        BackColor = Color.FromArgb(32, 32, 32);
        reloj.Tick += (_, _) => Vigilar();
        reloj.Start();
    }

    bool Vertical => actual?.Borde is Borde.Izq or Borde.Der;

    void Vigilar()
    {
        if (arrastrando)
        {
            return;
        }

        var cerca = MouseButtons == MouseButtons.None ? Buscar(Cursor.Position) : null;
        if (cerca == null || cerca != actual)
        {
            (actual, desde) = (cerca, Environment.TickCount64);
            if (Visible)
            {
                Hide();
            }

            return;
        }

        if (Environment.TickCount64 - desde < Espera)
        {
            return; // solo de paso: no molestar
        }

        Situar(Win32.Marco(cerca.Value.Centro));
        if (!Visible)
        {
            Show();
        }
    }

    (nint Centro, Borde Borde)? Buscar(Point p)
    {
        foreach (var g in grupos.Grupos())
        {
            if (BordeBajo(p, g) is { } b && LibreDelante(p, g))
            {
                return (g.Centro, b);
            }
        }

        return null;
    }

    /// <summary>Borde de la central que hay bajo el punto. Las puntas se dejan libres: ahí Windows ya deja estirar en diagonal.</summary>
    static Borde? BordeBajo(Point p, GrupoVisible g)
    {
        if (!SeVe(g.Centro))
        {
            return null;
        }

        var r = Win32.Marco(g.Centro);
        if (!Rectangle.Inflate(r, Alcance, Alcance).Contains(p))
        {
            return null;
        }

        return Lateral(p, r) ?? (g.Modo == Modo.Columnas ? null : Horizontal(p, r));
    }

    static Borde? Lateral(Point p, Rectangle r) =>
        p.Y > r.Top + Punta && p.Y < r.Bottom - Punta && Cerca(p.X, r.Left, r.Right) is { } izq ? (izq ? Borde.Izq : Borde.Der) : null;

    static Borde? Horizontal(Point p, Rectangle r) =>
        p.X > r.Left + Punta && p.X < r.Right - Punta && Cerca(p.Y, r.Top, r.Bottom) is { } arriba ? (arriba ? Borde.Arriba : Borde.Abajo) : null;

    static bool SeVe(nint c) => Win32.IsWindowVisible(c) && !Win32.IsIconic(c) && !Win32.IsZoomed(c) && !Win32.Oculta(c);

    /// <summary>true si está junto al primer borde, false si junto al segundo, null si junto a ninguno.</summary>
    static bool? Cerca(int v, int primero, int segundo) =>
        Math.Abs(v - primero) <= Alcance ? true : Math.Abs(v - segundo) <= Alcance ? false : null;

    /// <summary>Que no haya otra aplicación por delante.</summary>
    bool LibreDelante(Point p, GrupoVisible g)
    {
        var debajo = Win32.RaizEn(p);
        return debajo == Handle || debajo == g.Centro || g.Ventanas.Contains(debajo);
    }

    void Situar(Rectangle r)
    {
        int g = Math.Max(6, 8 * DeviceDpi / 96);
        Bounds = actual!.Value.Borde switch
        {
            Borde.Izq => new Rectangle(r.Left - (g / 2), r.Top + Punta, g, r.Height - (2 * Punta)),
            Borde.Der => new Rectangle(r.Right - (g / 2), r.Top + Punta, g, r.Height - (2 * Punta)),
            Borde.Arriba => new Rectangle(r.Left + Punta, r.Top - (g / 2), r.Width - (2 * Punta), g),
            _ => new Rectangle(r.Left + Punta, r.Bottom - (g / 2), r.Width - (2 * Punta), g),
        };
        Cursor = Vertical ? Cursors.SizeWE : Cursors.SizeNS;
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left || actual == null)
        {
            return;
        }

        arrastrando = true;
        agarre = Cursor.Position;
        inicio = Win32.Marco(actual.Value.Centro);
        acciones.EmpezarEstirar(actual.Value.Centro);
        Invalidate();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (!arrastrando)
        {
            return;
        }

        var p = Cursor.Position;
        var r = acciones.Estirar(actual!.Value.Centro, inicio, actual.Value.Borde, Vertical ? p.X - agarre.X : p.Y - agarre.Y);
        if (!r.IsEmpty)
        {
            Situar(r);
        }
    }

    protected override void OnMouseUp(MouseEventArgs e) => Terminar();

    protected override void OnMouseCaptureChanged(EventArgs e)
    {
        base.OnMouseCaptureChanged(e);
        if (!Capture)
        {
            Terminar();
        }
    }

    void Terminar()
    {
        if (!arrastrando)
        {
            return;
        }

        arrastrando = false;
        acciones.TerminarEstirar(actual!.Value.Centro);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        int largo = 44 * DeviceDpi / 96, grueso = 4 * DeviceDpi / 96;
        var r = Vertical
            ? new Rectangle((Width - grueso) / 2, (Height - largo) / 2, grueso, largo)
            : new Rectangle((Width - largo) / 2, (Height - grueso) / 2, largo, grueso);
        using var b = new SolidBrush(arrastrando ? SystemColors.Highlight : Color.FromArgb(200, 200, 200));
        using var p = new GraphicsPath();
        p.AddRoundedRectangle(r, new Size(grueso, grueso));
        g.FillPath(b, p);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            reloj.Dispose();
        }

        base.Dispose(disposing);
    }
}
