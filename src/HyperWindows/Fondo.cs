using System.Drawing.Drawing2D;
using HyperWindows.Nucleo.Configuracion;
using HyperWindows.Nucleo.Geometria;
using HyperWindows.Nucleo.Plataforma;
using HyperWindows.Plataforma;

namespace HyperWindows;

/// <summary>Lo que se dibuja alrededor de las ventanas del grupo: contorno, separación y barra. Lo cambia la ventana de ajustes.</summary>
internal sealed class Apariencia
{
    /// <summary>Separación de serie: gris oscuro.</summary>
    public static readonly Color SeparacionDeSerie = Color.FromArgb(32, 32, 32);

    /// <summary>Barra de serie: gris claro.</summary>
    public static readonly Color BarraDeSerie = Color.FromArgb(200, 200, 200);

    /// <summary>Transparente: sin contorno.</summary>
    public Color Linea { get; private set; } = ColorDe(Contorno.Gris, Ajustes.ColorContornoDeSerie);

    public Trazo Trazo { get; private set; }

    public Color Separacion { get; private set; } = SeparacionDeSerie;

    public Color Barra { get; private set; } = BarraDeSerie;

    /// <summary>Texto que cambia con cualquier cosa que se dibuje: para saber si hay que repintar.</summary>
    public string Clave => $"{Linea}{Trazo}{Separacion}";

    public void Poner(Ajustes a)
    {
        ArgumentNullException.ThrowIfNull(a);
        (Linea, Trazo) = (ColorDe(a.Contorno, a.ColorContorno), a.Trazo);
        Separacion = a.ColorSeparacion is { } s ? Rgb(s) : SeparacionDeSerie;
        Barra = a.ColorBarra is { } b ? Rgb(b) : BarraDeSerie;
    }

    public static Color ColorDe(Contorno c, string propio) => c switch
    {
        Contorno.Ninguno => Color.Transparent,
        Contorno.Windows => SystemColors.Highlight,
        Contorno.Naranja => Color.FromArgb(255, 138, 31),
        Contorno.Propio => Rgb(propio),
        _ => Color.FromArgb(125, 125, 125),
    };

    public static Color Rgb(string hex)
    {
        var (r, g, b) = ColorHex.Componentes(hex);
        return Color.FromArgb(r, g, b);
    }

    /// <summary>Lápiz del contorno, con su trazo. El degradado va de una esquina a la otra de <paramref name="zona"/>.</summary>
    public Pen Lapiz(Rectangle zona)
    {
        if (Trazo == Trazo.Degradado && zona.Width > 0 && zona.Height > 0)
        {
            using var pincel = new LinearGradientBrush(zona, Linea, Color.FromArgb(40, Linea), LinearGradientMode.ForwardDiagonal);
            return new Pen(pincel, 2);
        }

        return new Pen(Linea, 2)
        {
            DashStyle = Trazo switch
            {
                Trazo.Rayas => DashStyle.Dash,
                Trazo.Puntos => DashStyle.Dot,
                _ => DashStyle.Solid,
            },
        };
    }
}

/// <summary>Crea un fondo para cada grupo en L.</summary>
internal sealed class FabricaFondos(Apariencia apariencia) : IFabricaFondos
{
    public IFondo Crear() => new Fondo(apariencia);
}

/// <summary>Plancha justo debajo de la central: rellena las separaciones del grupo y dibuja el contorno de cada ventana (en L o rectangular).</summary>
internal sealed class Fondo : FormaFlotante, IFondo
{
    readonly Apariencia apariencia;
    List<IReadOnlyList<Point>> contornos = [];
    string clave = "";

    public Fondo(Apariencia apariencia)
        : base("HyperWindows.Fondo", Estilos.NoActiva | Estilos.Herramienta)
    {
        this.apariencia = apariencia;
        DoubleBuffered = true;
        BackColor = apariencia.Separacion;
    }

    nint IFondo.Ventana => Handle;

    public void Seguir(nint centro, IReadOnlyList<Rectangle> vecinas, int separacion, Rectangle area, bool entero)
    {
        if (!Win32.IsWindowVisible(centro) || Win32.IsIconic(centro) || Win32.IsZoomed(centro) || Win32.Oculta(centro))
        {
            Hide();
            return;
        }

        var hueco = Rectangle.Inflate(Win32.Marco(centro), separacion, separacion);
        var nueva = $"{area}{entero}{apariencia.Clave}{hueco}{string.Concat(vecinas)}";
        if (nueva != clave)
        {
            clave = nueva;
            Dar(vecinas, separacion, area, entero, hueco);
        }

        if (!Visible)
        {
            Show();
        }

        Win32.PonerDebajo(Handle, centro);
    }

    /// <summary>
    /// Cubre el hueco y las separaciones, y deja libre el interior de cada L.
    /// Con las cuatro esquinas ocupadas cubre también el trozo de L que no usa una aplicación encogida.
    /// </summary>
    void Dar(IReadOnlyList<Rectangle> vecinas, int separacion, Rectangle area, bool entero, Rectangle hueco)
    {
        if (Bounds != area)
        {
            Bounds = area;
        }

        BackColor = apariencia.Separacion;

        Rectangle Local(Rectangle r) => r with { X = r.X - area.X, Y = r.Y - area.Y };
        var todo = new Rectangle(Point.Empty, area.Size);
        hueco = Local(hueco);
        contornos = [.. vecinas.Select(v => ContornoEnL.Vertices(Local(v), hueco))];

        var forma = new Region(entero ? todo : hueco);
        foreach (var v in vecinas)
        {
            forma.Union(Rectangle.Inflate(Local(v), separacion, separacion));
        }

        forma.Intersect(todo);
        foreach (var c in contornos)
        {
            using var p = Camino(c, 1);
            forma.Exclude(p);
        }

        var vieja = Region;
        Region = forma;
        vieja?.Dispose();
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        if (apariencia.Linea.A == 0)
        {
            return;
        }

        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var lapiz = apariencia.Lapiz(ClientRectangle);
        foreach (var c in contornos)
        {
            using var p = Camino(c, 0);
            e.Graphics.DrawPath(lapiz, p);
        }
    }

    /// <summary>Contorno con las esquinas redondeadas, metido <paramref name="dentro"/> píxeles hacia el interior.</summary>
    static GraphicsPath Camino(IReadOnlyList<Point> vertices, int dentro)
    {
        var g = new GraphicsPath();
        foreach (var c in ContornoEnL.Redondear(vertices, dentro))
        {
            g.AddBezier(c.Desde, c.Control1, c.Control2, c.Hasta);
        }

        g.CloseFigure();
        return g;
    }
}
