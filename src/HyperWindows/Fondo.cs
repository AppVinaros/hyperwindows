using System.Diagnostics;
using HyperWindows.Nucleo.Bordes;
using HyperWindows.Nucleo.Configuracion;
using HyperWindows.Nucleo.Plataforma;
using HyperWindows.Plataforma;
using Temporizador = System.Windows.Forms.Timer;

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

    /// <summary>El contorno entero: colores, dibujo, movimiento y forma.</summary>
    public EstiloBorde Estilo { get; private set; } = new();

    public Color Separacion { get; private set; } = SeparacionDeSerie;

    public Color Barra { get; private set; } = BarraDeSerie;

    public void Poner(Ajustes a)
    {
        ArgumentNullException.ThrowIfNull(a);
        Linea = ColorDe(a.Contorno, a.ColorContorno);
        Separacion = a.ColorSeparacion is { } s ? Rgb(s) : SeparacionDeSerie;
        Barra = a.ColorBarra is { } b ? Rgb(b) : BarraDeSerie;
        Estilo = a.Borde(Linea.A == 0 ? null : Linea.ToArgb() & 0xFFFFFF, SeparacionDeSerie.ToArgb() & 0xFFFFFF);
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
}

/// <summary>Crea un fondo para cada grupo en L.</summary>
internal sealed class FabricaFondos(Apariencia apariencia) : IFabricaFondos
{
    public IFondo Crear() => new Fondo(apariencia);
}

/// <summary>
/// Plancha justo debajo de la central: rellena las separaciones del grupo y dibuja el contorno de cada ventana (en L o rectangular).
/// El ratón la atraviesa: así, en la separación, Windows sigue ofreciendo estirar la ventana de al lado.
/// </summary>
internal sealed class Fondo : FormaFlotante, IFondo
{
    const int Paso = 33; // unas 30 imágenes por segundo

    readonly Apariencia apariencia;
    readonly PintorBordes pintor = new();
    readonly Temporizador reloj = new() { Interval = Paso };
    readonly Stopwatch tiempo = Stopwatch.StartNew();
    string clave = "";

    public Fondo(Apariencia apariencia)
        : base("HyperWindows.Fondo", Estilos.NoActiva | Estilos.Herramienta | Estilos.PorCapas | Estilos.Transparente)
    {
        this.apariencia = apariencia;
        DoubleBuffered = true;
        BackColor = apariencia.Separacion;
        reloj.Tick += (_, _) => Avanzar();
    }

    nint IFondo.Ventana => Handle;

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Win32.Opacidad(Handle, 255);
    }

    public void Seguir(nint centro, IReadOnlyList<Rectangle> vecinas, int separacion, Rectangle area, bool entero)
    {
        if (!Win32.IsWindowVisible(centro) || Win32.IsIconic(centro) || Win32.IsZoomed(centro) || Win32.Oculta(centro))
        {
            reloj.Stop();
            Hide();
            return;
        }

        var marco = Win32.Marco(centro);
        int radioCentral = Win32.Acoplada(centro) ? 0 : Win32.RadioDeWindows(DeviceDpi); // las acopladas van sin redondear
        var nueva = $"{area}{entero}{apariencia.Estilo}{separacion}{marco}{radioCentral}{DeviceDpi}{string.Concat(vecinas)}";
        if (nueva != clave)
        {
            clave = nueva;
            Dar(vecinas, separacion, area, entero, marco, radioCentral);
        }

        if (!Visible)
        {
            Show();
        }

        reloj.Enabled = apariencia.Estilo.SeMueve && SystemInformation.UIEffectsEnabled && System.Windows.SystemParameters.ClientAreaAnimation;
        Win32.PonerDebajo(Handle, centro);
    }

    /// <summary>
    /// Cubre el hueco y las separaciones, y deja libre el interior de cada ventana.
    /// Con las cuatro esquinas ocupadas cubre también el trozo de L que no usa una aplicación encogida.
    /// </summary>
    void Dar(IReadOnlyList<Rectangle> vecinas, int separacion, Rectangle area, bool entero, Rectangle centro, int radioCentral)
    {
        if (Bounds != area)
        {
            Bounds = area;
        }

        BackColor = apariencia.Separacion;

        Rectangle Local(Rectangle r) => r with { X = r.X - area.X, Y = r.Y - area.Y };
        var todo = new Rectangle(Point.Empty, area.Size);
        centro = Local(centro);
        List<Rectangle> suyas = [.. vecinas.Select(Local)];
        var estilo = apariencia.Estilo;
        var cintas = Marcos.Vecinas(suyas, centro, todo, separacion, estilo, Win32.RadioDeWindows(DeviceDpi));

        var forma = new Region(Rectangle.Inflate(centro, separacion, separacion));
        foreach (var v in suyas)
        {
            forma.Union(Rectangle.Inflate(v, separacion, separacion));
        }

        forma.Intersect(todo);
        if (entero)
        {
            // Lo que no ocupa nadie se tapa y ahí sí se para el ratón: si no, un clic traería al frente lo que haya detrás.
            Win32.Atravesar(Handle, !Sobra(forma, todo));
            forma.Union(todo);
        }

        foreach (var c in cintas.OfType<Cinta>())
        {
            PintorBordes.QuitarInterior(forma, c);
        }

        pintor.Poner([.. cintas, Marcos.Central(centro, separacion, estilo, radioCentral)], estilo);
        pintor.Avanzar(tiempo.Elapsed.TotalSeconds);
        var vieja = Region;
        Region = forma;
        vieja?.Dispose();
        Invalidate();
    }

    bool Sobra(Region ocupado, Rectangle todo)
    {
        using var libre = new Region(todo);
        libre.Exclude(ocupado);
        using var g = CreateGraphics();
        return !libre.IsEmpty(g);
    }

    /// <summary>Un paso de la animación. Se pinta directamente, sin borrar antes: solo cambian los bordes.</summary>
    void Avanzar()
    {
        if (!Visible)
        {
            reloj.Stop();
            return;
        }

        pintor.Avanzar(tiempo.Elapsed.TotalSeconds);
        using var g = CreateGraphics();
        pintor.Pintar(g);
    }

    protected override void OnPaint(PaintEventArgs e) => pintor.Pintar(e.Graphics);

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            reloj.Dispose();
        }

        base.Dispose(disposing);
    }
}
