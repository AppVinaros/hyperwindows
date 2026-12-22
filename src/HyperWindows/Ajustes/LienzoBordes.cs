using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using HyperWindows.Nucleo.Bordes;
using HyperWindows.Nucleo.Configuracion;
using HyperWindows.Plataforma;

namespace HyperWindows;

/// <summary>Bordes dibujados igual que en las ventanas de verdad y a su tamaño: un grupo en L o una sola ventana, de muestra.</summary>
internal sealed class LienzoBordes : FrameworkElement
{
    const int RadioNormal = Marcos.RadioWindows, Barra = 24, Curva = 4;

    readonly PintorBordes pintor = new(), pintorCentral = new();
    readonly DispatcherTimer reloj = new() { Interval = TimeSpan.FromMilliseconds(33) };
    readonly Stopwatch tiempo = Stopwatch.StartNew();
    EstiloBorde estilo = new();
    int separacion;
    Rectangle centro;
    WriteableBitmap? imagen;
    int[] pixeles = [], ventanas = [];

    public LienzoBordes()
    {
        reloj.Tick += (_, _) => Avanzar();
        IsVisibleChanged += (_, _) => Animar();
        SizeChanged += (_, _) => Rehacer();
        Loaded += (_, _) => Rehacer();
        Unloaded += (_, _) => reloj.Stop();
    }

    /// <summary>Un grupo con su central, en vez de una ventana.</summary>
    public bool Grupo { get; set; }

    /// <summary>Lo que se dibuja.</summary>
    public void Poner(EstiloBorde nuevo, int nuevaSeparacion)
    {
        if (nuevo != estilo || nuevaSeparacion != separacion)
        {
            (estilo, separacion) = (nuevo, nuevaSeparacion);
            Rehacer();
        }
    }

    static bool ConMovimiento => SystemParameters.ClientAreaAnimation;

    void Animar() => reloj.IsEnabled = IsVisible && estilo.SeMueve && ConMovimiento;

    void Rehacer()
    {
        var escala = VisualTreeHelper.GetDpi(this);
        int ancho = (int)(ActualWidth * escala.DpiScaleX), alto = (int)(ActualHeight * escala.DpiScaleY);
        if (ancho < 20 || alto < 20)
        {
            return;
        }

        if (imagen?.PixelWidth != ancho || imagen.PixelHeight != alto)
        {
            imagen = new WriteableBitmap(ancho, alto, 96 * escala.DpiScaleX, 96 * escala.DpiScaleY, PixelFormats.Bgr32, null);
            (pixeles, ventanas) = (new int[ancho * alto], new int[ancho * alto]);
        }

        var area = new Rectangle(0, 0, ancho, alto);
        Array.Fill(ventanas, estilo.Fondo);
        int radio = Win32.RadioDeWindows((int)(96 * escala.DpiScaleX));
        if (Grupo)
        {
            PonerGrupo(area, radio);
        }
        else
        {
            Ventana(ventanas, area, false);
            pintor.Poner(Marcos.Vecinas([area], Rectangle.Empty, area, 0, estilo, RadioNormal), estilo);
        }

        Avanzar();
        Animar();
        InvalidateVisual();
    }

    /// <summary>Cuatro ventanas en L y la central, con la separación de verdad.</summary>
    void PonerGrupo(Rectangle area, int radio)
    {
        int s = separacion, x = area.Width / 2, y = area.Height / 2;
        centro = Rectangle.FromLTRB(area.Width / 4, area.Height / 4, area.Width * 3 / 4, area.Height * 3 / 4);
        Rectangle[] v =
        [
            Rectangle.FromLTRB(0, 0, x - (s / 2), y - (s / 2)), Rectangle.FromLTRB(x + (s / 2), 0, area.Width, y - (s / 2)),
            Rectangle.FromLTRB(x + (s / 2), y + (s / 2), area.Width, area.Height), Rectangle.FromLTRB(0, y + (s / 2), x - (s / 2), area.Height),
        ];
        foreach (var r in v)
        {
            Ventana(ventanas, r, true);
        }

        // La separación alrededor de la central. Las curvas del mordisco ya las rellena el borde de cada vecina.
        int curva = Math.Min(estilo.Radio, RadioNormal);
        Rellenar(ventanas, Rectangle.Inflate(centro, s, curva == 0 ? s : -curva), estilo.Fondo);
        Rellenar(ventanas, Rectangle.Inflate(centro, -curva, s), estilo.Fondo);
        pintor.Poner(Marcos.Vecinas(v, centro, area, s, estilo, radio), estilo);
        var borde = Marcos.MargenCentral(estilo, s) > 0 ? estilo : estilo with { Linea = estilo.Fondo, Trazo = Trazo.Liso, Animacion = Animacion.Ninguna, Grosor = 1, Central = true };
        pintorCentral.Poner([Marcos.Central(centro, Math.Max(s, 2), borde, radio)], borde); // sin borde, solo le redondea las esquinas
    }

    /// <summary>Una ventana en miniatura: su barra con el título y los tres botones, y unos renglones.</summary>
    void Ventana(int[] donde, Rectangle r, bool entera)
    {
        bool claro = TryFindResource("TextFillColorPrimaryBrush") is SolidColorBrush { Color.R: < 128 };
        var (papel, barra, tinta, renglon) = claro ? (0xFBFBFB, 0xEDEDED, 0x8A8A8A, 0xDEDEDE) : (0x3A3A3A, 0x474747, 0xA6A6A6, 0x4C4C4C);
        Rellenar(donde, r, papel);
        if (!entera)
        {
            return;
        }

        Rellenar(donde, r with { Height = Math.Min(Barra, r.Height) }, barra);
        Rellenar(donde, new Rectangle(r.X + 20, r.Y + 13, 56, 3), tinta);
        for (int i = 0; i < 3; i++)
        {
            Rellenar(donde, new Rectangle(r.Right - 28 - (i * 16), r.Y + 11, 7, 7), tinta);
        }

        for (int y = Barra + 14, i = 0; y < r.Height - 14; y += 14, i++)
        {
            Rellenar(donde, new Rectangle(r.X + 20, r.Y + y, (r.Width - 40) * (i % 3 == 2 ? 55 : 88) / 100, 4), renglon);
        }
    }

    void Rellenar(int[] donde, Rectangle r, int color)
    {
        r.Intersect(new Rectangle(0, 0, imagen!.PixelWidth, imagen.PixelHeight));
        for (int y = r.Top; y < r.Bottom; y++)
        {
            Array.Fill(donde, color, (y * imagen.PixelWidth) + r.Left, r.Width);
        }
    }

    void Avanzar()
    {
        if (imagen == null)
        {
            return;
        }

        ventanas.CopyTo(pixeles, 0);
        pintor.Avanzar(tiempo.Elapsed.TotalSeconds);
        var tamano = new Size(imagen.PixelWidth, imagen.PixelHeight);
        pintor.Pintar(pixeles, tamano);
        if (Grupo)
        {
            // La central va encima de todo, como en el escritorio.
            Ventana(pixeles, centro, true);
            pintorCentral.Avanzar(tiempo.Elapsed.TotalSeconds);
            pintorCentral.Pintar(pixeles, tamano);
        }

        imagen.WritePixels(new Int32Rect(0, 0, imagen.PixelWidth, imagen.PixelHeight), pixeles, imagen.PixelWidth * 4, 0);
    }

    protected override void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi) => Rehacer();

    protected override void OnRender(DrawingContext drawingContext)
    {
        if (imagen != null)
        {
            var donde = new Rect(0, 0, imagen.Width, imagen.Height);
            drawingContext.PushClip(new RectangleGeometry(donde, Curva, Curva));
            drawingContext.DrawImage(imagen, donde);
            drawingContext.Pop();
        }
    }
}
