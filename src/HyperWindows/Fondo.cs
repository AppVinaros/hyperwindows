using System.Drawing.Drawing2D;
using HyperWindows.Nucleo.Configuracion;
using HyperWindows.Nucleo.Geometria;
using HyperWindows.Nucleo.Plataforma;
using HyperWindows.Plataforma;

namespace HyperWindows;

/// <summary>Color del contorno que se dibuja alrededor de cada ventana en L. Lo cambia la ventana de ajustes.</summary>
internal sealed class Apariencia
{
    /// <summary>Transparente: sin contorno.</summary>
    public Color Linea { get; private set; } = ColorDe(Contorno.Gris);

    public void Poner(Contorno c) => Linea = ColorDe(c);

    public static Color ColorDe(Contorno c) => c switch
    {
        Contorno.Ninguno => Color.Transparent,
        Contorno.Windows => SystemColors.Highlight,
        Contorno.Naranja => Color.FromArgb(255, 138, 31),
        _ => Color.FromArgb(125, 125, 125),
    };
}

/// <summary>Crea un fondo para cada grupo en L.</summary>
internal sealed class FabricaFondos(Apariencia apariencia) : IFabricaFondos
{
    public IFondo Crear() => new Fondo(apariencia);
}

/// <summary>Plancha justo debajo de la central: rellena las separaciones del grupo y dibuja el contorno en L de cada ventana.</summary>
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
        BackColor = Color.FromArgb(32, 32, 32);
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
        var nueva = $"{area}{entero}{apariencia.Linea}{hueco}{string.Concat(vecinas)}";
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
        using var lapiz = new Pen(apariencia.Linea, 2);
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
