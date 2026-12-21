using System.Drawing.Drawing2D;
using HyperWindows.Nucleo.Geometria;
using HyperWindows.Nucleo.Grupos;
using HyperWindows.Plataforma;
using Temporizador = System.Windows.Forms.Timer;

namespace HyperWindows;

/// <summary>
/// Barra que aparece al acercar el ratón al centro de una línea del grupo, como la de la pantalla partida de Windows.
/// El resto de la línea se deja libre: ahí Windows estira solo esa ventana.
/// En los bordes de la central le cambia el tamaño; en las líneas entre vecinas, las reparte de otra forma.
/// Doble clic en una línea entre vecinas: vuelve a donde la pone el programa.
/// </summary>
internal sealed class Tirador : FormaFlotante
{
    // Alcance: a cuántos píxeles de la línea aparece. Punta: lo que se deja libre en cada extremo.
    // Paso: cada cuánto, como mucho, se recoloca el grupo mientras se arrastra una línea entre vecinas.
    const int Alcance = 6, Punta = 18, Espera = 100, Paso = 40;

    readonly IAccionesGrupos acciones;
    readonly IConsultaGrupos grupos;
    readonly Apariencia apariencia;
    readonly Temporizador reloj = new() { Interval = 40 };
    (nint Centro, Barra Barra)? actual;
    Rectangle inicio;
    Point agarre;
    int desplazamiento;
    bool arrastrando;
    long desde, ultimo;

    public Tirador(IAccionesGrupos acciones, IConsultaGrupos grupos, Apariencia apariencia)
        : base("HyperWindows.Tirador", Estilos.NoActiva | Estilos.Herramienta | Estilos.Encima)
    {
        (this.acciones, this.grupos, this.apariencia) = (acciones, grupos, apariencia);
        DoubleBuffered = true;
        ResizeRedraw = true;
        BackColor = apariencia.Separacion;
        reloj.Tick += (_, _) => Vigilar();
        reloj.Start();
    }

    bool Vertical => actual?.Barra.Vertical == true;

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

        Situar(cerca.Value.Barra);
        if (!Visible)
        {
            Show();
        }
    }

    (nint Centro, Barra Barra)? Buscar(Point p)
    {
        foreach (var g in grupos.Grupos())
        {
            if (SeVe(g.Centro) && Barras.Bajo(g.Barras, p, Win32.Marco(g.Centro), Alcance, Punta) is { } b && LibreDelante(p, b, g))
            {
                return (g.Centro, b);
            }
        }

        return null;
    }

    static bool SeVe(nint c) => Win32.IsWindowVisible(c) && !Win32.IsIconic(c) && !Win32.IsZoomed(c) && !Win32.Oculta(c);

    /// <summary>Que no haya otra aplicación por delante. Entre dos vecinas puede verse lo de detrás por la separación: basta con que a un lado esté el grupo.</summary>
    bool LibreDelante(Point p, Barra b, GrupoVisible g)
    {
        Point[] lados = b.Vertical ? [p, new(p.X - Alcance, p.Y), new(p.X + Alcance, p.Y)] : [p, new(p.X, p.Y - Alcance), new(p.X, p.Y + Alcance)];
        return lados.Select(Win32.RaizEn).Any(h => h == Handle || h == g.Centro || g.Ventanas.Contains(h));
    }

    void Situar(Barra b)
    {
        int g = Math.Max(6, 8 * DeviceDpi / 96);
        var l = Barras.AsaDe(b, Punta);
        Bounds = b.Vertical ? new Rectangle(l.X - (g / 2), l.Top, g, l.Height) : new Rectangle(l.Left, l.Y - (g / 2), l.Width, g);
        Cursor = b.Vertical ? Cursors.SizeWE : Cursors.SizeNS;
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left || actual is not { } a)
        {
            return;
        }

        arrastrando = true;
        agarre = Cursor.Position;
        inicio = Win32.Marco(a.Centro);
        desplazamiento = a.Barra.Posicion - (a.Barra.Vertical ? agarre.X : agarre.Y); // que la línea no salte al cogerla
        acciones.EmpezarEstirar(a.Centro);
        Invalidate();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (arrastrando)
        {
            Mover(Cursor.Position, false);
        }
    }

    void Mover(Point p, bool ultima)
    {
        var (centro, barra) = actual!.Value;
        int d = Vertical ? p.X - agarre.X : p.Y - agarre.Y;
        if (barra.Borde is { } borde)
        {
            acciones.Estirar(centro, inicio, borde, d);
        }
        else if (barra.Divisor is { } divisor && (ultima || Environment.TickCount64 - ultimo >= Paso))
        {
            ultimo = Environment.TickCount64;
            acciones.Dividir(centro, divisor, (Vertical ? p.X : p.Y) + desplazamiento);
        }

        Seguir(centro, barra, p);
    }

    /// <summary>La barra se va con la línea, que puede haber cambiado de tramo.</summary>
    void Seguir(nint centro, Barra antes, Point p)
    {
        if (grupos.Grupos().FirstOrDefault(g => g.Centro == centro) is { } g && Barras.Misma(g.Barras, antes, p) is { } nueva)
        {
            actual = (centro, nueva);
            Situar(nueva);
        }
    }

    protected override void OnMouseUp(MouseEventArgs e) => Terminar();

    protected override void OnMouseDoubleClick(MouseEventArgs e)
    {
        base.OnMouseDoubleClick(e);
        if (e.Button == MouseButtons.Left && actual is { Barra.Divisor: { } d } a)
        {
            acciones.Restablecer(a.Centro, d);
            Seguir(a.Centro, a.Barra, Cursor.Position);
        }
    }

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

        Mover(Cursor.Position, true); // la última posición, aunque llegue antes de tiempo
        arrastrando = false;
        acciones.TerminarEstirar(actual!.Value.Centro);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(apariencia.Separacion); // va encima de la separación: mismo color
        g.SmoothingMode = SmoothingMode.AntiAlias;
        int largo = 44 * DeviceDpi / 96, grueso = 4 * DeviceDpi / 96;
        var r = Vertical
            ? new Rectangle((Width - grueso) / 2, (Height - largo) / 2, grueso, largo)
            : new Rectangle((Width - largo) / 2, (Height - grueso) / 2, largo, grueso);
        using var b = new SolidBrush(arrastrando ? SystemColors.Highlight : apariencia.Barra);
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
