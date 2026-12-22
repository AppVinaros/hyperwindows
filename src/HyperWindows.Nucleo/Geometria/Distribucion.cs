using System.Drawing;
using static HyperWindows.Nucleo.Geometria.Rectangulos;

namespace HyperWindows.Nucleo.Geometria;

/// <summary>Qué rectángulo le toca a cada ventana alrededor de la central.</summary>
/// <remarks>Lo único que guarda es la separación entre ventanas, el redondeo del corte y el último cálculo del cruce, que es caro.</remarks>
public sealed class Distribucion
{
    /// <summary>Ancho por debajo del cual una ventana no sirve: se deja que la central la tape un poco.</summary>
    public const int AnchoMin = 320;

    /// <summary>Alto por debajo del cual una ventana no sirve.</summary>
    public const int AltoMin = 140;

    /// <summary>Separación de serie, en píxeles.</summary>
    public const int SeparacionPorDefecto = 8;

    /// <summary>Separación máxima que se permite elegir.</summary>
    public const int SeparacionMax = 24;

    // En los extremos de la pantalla, el cruce solo se busca donde cabe una columna útil.
    const int MargenCruce = 240, PasoCruce = 16;

    int separacion = SeparacionPorDefecto;
    (Rectangle Area, Rectangle Centro, Cruce Cruce)? memoria;

    /// <summary>Punto donde se juntan las cuatro ventanas en L y el sitio útil que le queda a la que menos (0: no caben).</summary>
    public readonly record struct Cruce(Point Punto, long Util);

    /// <summary>Separación entre las ventanas, y entre ellas y la central. Se limita a 0…<see cref="SeparacionMax"/>.</summary>
    public int Separacion
    {
        get => separacion;
        set
        {
            separacion = Math.Clamp(value, 0, SeparacionMax);
            memoria = null;
        }
    }

    /// <summary>Redondeo del trozo que se quita a las ventanas en L, en píxeles. Lo decide el estilo del borde.</summary>
    public int RadioCorte { get; set; } = 9;

    /// <summary>Lo que se aparta la central del canto de la pantalla cuando llega hasta él, para que se vea su borde. Lo decide el estilo del borde.</summary>
    public int MargenCentral { get; set; }

    /// <summary>La central, apartada del canto de la pantalla si la distribución la lleva hasta él.</summary>
    public Rectangle Apartada(Rectangle centro, Rectangle area, Modo modo) =>
        Distribuciones.EstiraCentral(modo) ? Rectangle.Intersect(centro, Rectangle.Inflate(area, -MargenCentral, -MargenCentral)) : centro;

    /// <summary>Hueco que deja la central: ella más la separación alrededor.</summary>
    public Rectangle Hueco(Rectangle centro) => Rectangle.Inflate(centro, separacion, separacion);

    /// <summary>¿Deja la ventana sitio para las demás si se pone en el centro?</summary>
    public static bool DejaSitio(Rectangle r, Rectangle area) =>
        r.Width <= area.Width - (2 * AnchoMin) && r.Height <= area.Height - (2 * AltoMin);

    /// <summary>Rectángulo de la esquina <paramref name="e"/> alrededor de <paramref name="centro"/>.</summary>
    /// <param name="e">Esquina.</param>
    /// <param name="area">Zona de trabajo del monitor.</param>
    /// <param name="centro">Rectángulo de la central.</param>
    /// <param name="modo">Distribución.</param>
    /// <param name="div">Líneas entre vecinas que el usuario ha movido; por defecto, ninguna.</param>
    public Rectangle Region(Esquina e, Rectangle area, Rectangle centro, Modo modo, Divisiones div = default) => modo switch
    {
        // Cada una ocupa su esquina entera; se juntan bajo la central, que las corta por encima.
        Modo.EnL or Modo.EnLGirada => Cuarto(e, area, PuntoCruce(area, centro, div)),
        Modo.Columnas => RegionColumnas(e, area, centro, div),
        Modo.Filas => RegionFilas(e, area, centro, div),
        Modo.Abanico => RegionAbanico(e, area, centro),
        Modo.AlLado => RegionAlLado(e, area, centro),
        _ => RegionMolinete(e, area, centro),
    };

    /// <summary>
    /// Región de la ventana de la esquina <paramref name="e"/> según qué esquinas estén ocupadas: en L, la suya más las vacías
    /// que se queda (ver <see cref="Formas"/>). En los demás modos, la de siempre.
    /// </summary>
    /// <param name="e">Esquina.</param>
    /// <param name="area">Zona de trabajo del monitor.</param>
    /// <param name="centro">Rectángulo de la central.</param>
    /// <param name="modo">Distribución.</param>
    /// <param name="div">Líneas entre vecinas que el usuario ha movido.</param>
    /// <param name="ocupadas">Esquinas con alguna ventana.</param>
    public Rectangle Region(Esquina e, Rectangle area, Rectangle centro, Modo modo, Divisiones div, IReadOnlySet<Esquina> ocupadas) =>
        Formas.DeLa(e, ocupadas, modo).Select(x => Region(x, area, centro, modo, div)).Where(TieneSuperficie).DefaultIfEmpty(Rectangle.Empty).Aggregate(Rectangle.Union);

    /// <summary>En L, dónde se juntan las cuatro: el cruce calculado o, si el usuario ha movido sus líneas, donde las dejó (sin dejar a nadie por debajo del mínimo).</summary>
    public Point PuntoCruce(Rectangle area, Rectangle centro, Divisiones div)
    {
        var p = CalcularCruce(area, centro).Punto;
        int x = div.CruceX is { } fx ? Entre(centro.Left + (int)Math.Round(fx * centro.Width), area.Left + AnchoMin, area.Right - AnchoMin) : p.X;
        int y = div.CruceY is { } fy ? Entre(centro.Top + (int)Math.Round(fy * centro.Height), area.Top + AltoMin, area.Bottom - AltoMin) : p.Y;
        return new Point(x, y);
    }

    /// <summary>En columnas, altura de la línea que parte una columna: a media pantalla o donde la dejó el usuario.</summary>
    public static int Particion(Rectangle area, double? fraccion) =>
        fraccion is { } f ? Entre(area.Top + (int)Math.Round(f * area.Height), area.Top + AltoMin, area.Bottom - AltoMin) : area.Top + (area.Height / 2);

    /// <summary>En filas, dónde está la línea que parte una fila: a media pantalla o donde la dejó el usuario.</summary>
    public static int ParticionFila(Rectangle area, double? fraccion) =>
        fraccion is { } f ? Entre(area.Left + (int)Math.Round(f * area.Width), area.Left + AnchoMin, area.Right - AnchoMin) : area.Left + (area.Width / 2);

    /// <summary>Como Math.Clamp, pero si no cabe nada (min mayor que max) se queda con el mínimo en vez de fallar.</summary>
    static int Entre(int v, int min, int max) => Math.Max(min, Math.Min(v, max));

    /// <summary>¿Hay un reparto en L en el que todas tengan sitio con la central aquí?</summary>
    public bool CabeEnL(Rectangle area, Rectangle centro) => CalcularCruce(area, centro).Util > 0;

    /// <summary>Columnas: la central de arriba abajo; dos a cada lado, una encima de otra, con la separación en medio.</summary>
    Rectangle RegionColumnas(Esquina e, Rectangle area, Rectangle centro, Divisiones div)
    {
        var h = Hueco(centro);
        int izq = Math.Max(h.Left, area.Left + AnchoMin), der = Math.Min(h.Right, area.Right - AnchoMin);
        int medio = Particion(area, EsDerecha(e) ? div.MedioDer : div.MedioIzq), m = separacion / 2;
        int x1 = EsDerecha(e) ? der : area.Left, x2 = EsDerecha(e) ? area.Right : izq;
        return EsAbajo(e) ? Rectangle.FromLTRB(x1, medio + m, x2, area.Bottom) : Rectangle.FromLTRB(x1, area.Top, x2, medio - m);
    }

    /// <summary>Filas: la central de lado a lado; dos arriba y dos abajo, partidas por la mitad o por donde diga el usuario.</summary>
    Rectangle RegionFilas(Esquina e, Rectangle area, Rectangle centro, Divisiones div)
    {
        var h = Hueco(centro);
        int arr = Math.Max(h.Top, area.Top + AltoMin), aba = Math.Min(h.Bottom, area.Bottom - AltoMin);
        int medio = ParticionFila(area, EsAbajo(e) ? div.MedioAbajo : div.MedioArriba), m = separacion / 2;
        int x1 = EsDerecha(e) ? medio + m : area.Left, x2 = EsDerecha(e) ? area.Right : medio - m;
        return EsAbajo(e) ? Rectangle.FromLTRB(x1, aba, x2, area.Bottom) : Rectangle.FromLTRB(x1, area.Top, x2, arr);
    }

    /// <summary>Abanico: a la izquierda y a la derecha, de arriba abajo; la tercera, encima de la central. Abajo no hay sitio: llega la central.</summary>
    Rectangle RegionAbanico(Esquina e, Rectangle area, Rectangle centro)
    {
        var h = Hueco(centro);
        int izq = Math.Max(h.Left, area.Left + AnchoMin), der = Math.Min(h.Right, area.Right - AnchoMin);
        return e switch
        {
            Esquina.ArribaIzq => Rectangle.FromLTRB(area.Left, area.Top, izq, area.Bottom),
            Esquina.ArribaDer => Rectangle.FromLTRB(izq, area.Top, der, Math.Max(h.Top, area.Top + AltoMin)),
            Esquina.AbajoDer => Rectangle.FromLTRB(der, area.Top, area.Right, area.Bottom),
            _ => Rectangle.Empty,
        };
    }

    /// <summary>Al lado: la ventana se queda con lo que deja la central a su lado, de arriba abajo.</summary>
    Rectangle RegionAlLado(Esquina e, Rectangle area, Rectangle centro)
    {
        var h = Hueco(centro);
        return EsDerecha(e) ? Rectangle.FromLTRB(h.Right, area.Top, area.Right, area.Bottom) : Rectangle.FromLTRB(area.Left, area.Top, h.Left, area.Bottom);
    }

    /// <summary>Molinete: cada una empieza donde acaba la anterior, con la separación entre ellas y con la central.</summary>
    Rectangle RegionMolinete(Esquina e, Rectangle area, Rectangle centro)
    {
        var h = Hueco(centro);
        int izq = Math.Max(h.Left, area.Left + AnchoMin), der = Math.Min(h.Right, area.Right - AnchoMin);
        int arr = Math.Max(h.Top, area.Top + AltoMin), aba = Math.Min(h.Bottom, area.Bottom - AltoMin);
        return e switch
        {
            Esquina.ArribaIzq => Rectangle.FromLTRB(area.Left, area.Top, der - separacion, arr),
            Esquina.ArribaDer => Rectangle.FromLTRB(der, area.Top, area.Right, aba - separacion),
            Esquina.AbajoDer => Rectangle.FromLTRB(izq + separacion, aba, area.Right, area.Bottom),
            _ => Rectangle.FromLTRB(area.Left, arr + separacion, izq, area.Bottom),
        };
    }

    /// <summary>Cruce de las cuatro ventanas en L. Se recuerda el último, porque se pide muchas veces seguidas con los mismos datos.</summary>
    public Cruce CalcularCruce(Rectangle area, Rectangle centro)
    {
        if (memoria is { } m && m.Area == area && m.Centro == centro)
        {
            return m.Cruce;
        }

        var cruce = EnZonaCentral(centro, area) ? CruceCentrado(area, centro) : MejorCruce(area, centro);
        memoria = (area, centro, cruce);
        return cruce;
    }

    /// <summary>Con la central en el medio, se juntan justo debajo de ella.</summary>
    static Cruce CruceCentrado(Rectangle area, Rectangle centro)
    {
        var m = Medio(centro);
        var p = new Point(Math.Clamp(m.X, area.Left + AnchoMin, area.Right - AnchoMin), Math.Clamp(m.Y, area.Top + AltoMin, area.Bottom - AltoMin));
        return new Cruce(p, DejaSitio(centro, area) ? 1 : 0);
    }

    /// <summary>Fuera del centro, juntarlas bajo la central dejaría a alguna sin sitio: se busca el reparto más equilibrado.</summary>
    Cruce MejorCruce(Rectangle area, Rectangle centro)
    {
        var hueco = Hueco(centro);
        var mejor = new Cruce(CruceCentrado(area, centro).Punto, 0);
        double nota = -1;
        for (int x = area.Left + MargenCruce; x <= area.Right - MargenCruce; x += PasoCruce)
        {
            for (int y = area.Top + AltoMin; y <= area.Bottom - AltoMin; y += PasoCruce)
            {
                var (peor, n) = Nota(area, hueco, new Point(x, y));
                if (peor > 0 && n > nota)
                {
                    (nota, mejor) = (n, new Cruce(new Point(x, y), peor));
                }
            }
        }

        return mejor;
    }

    /// <summary>Lo que le queda a la que menos sitio tiene, y una nota que además premia el total.</summary>
    (long Peor, double Nota) Nota(Rectangle area, Rectangle hueco, Point cruce)
    {
        long peor = long.MaxValue, suma = 0;
        foreach (var e in Enum.GetValues<Esquina>())
        {
            var libre = MayorLibre(Cuarto(e, area, cruce), hueco, new Size(MargenCruce, AltoMin));
            long a = libre is { } l ? Superficie(l) : 0;
            peor = Math.Min(peor, a);
            suma += a;
        }

        return (peor, peor + (suma * 0.05));
    }

    Rectangle Cuarto(Esquina e, Rectangle area, Point cruce)
    {
        int m = separacion / 2;
        bool d = EsDerecha(e), b = EsAbajo(e);
        return Rectangle.FromLTRB(d ? cruce.X + m : area.Left, b ? cruce.Y + m : area.Top, d ? area.Right : cruce.X - m, b ? area.Bottom : cruce.Y - m);
    }
}
