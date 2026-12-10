using System.Drawing;
using static HyperWindows.Nucleo.Geometria.Rectangulos;

namespace HyperWindows.Nucleo.Geometria;

/// <summary>Qué rectángulo le toca a cada ventana alrededor de la central.</summary>
/// <remarks>Lo único que guarda es la separación entre ventanas y el último cálculo del cruce, que es caro.</remarks>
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

    /// <summary>Hueco que deja la central: ella más la separación alrededor.</summary>
    public Rectangle Hueco(Rectangle centro) => Rectangle.Inflate(centro, separacion, separacion);

    /// <summary>¿Deja la ventana sitio para las demás si se pone en el centro?</summary>
    public static bool DejaSitio(Rectangle r, Rectangle area) =>
        r.Width <= area.Width - (2 * AnchoMin) && r.Height <= area.Height - (2 * AltoMin);

    /// <summary>Rectángulo de la esquina <paramref name="e"/> alrededor de <paramref name="centro"/>.</summary>
    public Rectangle Region(Esquina e, Rectangle area, Rectangle centro, Modo modo) => modo switch
    {
        // Cada una ocupa su esquina entera; se juntan bajo la central, que las corta por encima.
        Modo.EnL => Cuarto(e, area, CalcularCruce(area, centro).Punto),
        Modo.Columnas => RegionColumnas(e, area, centro),
        _ => RegionMolinete(e, area, centro),
    };

    /// <summary>¿Hay un reparto en L en el que todas tengan sitio con la central aquí?</summary>
    public bool CabeEnL(Rectangle area, Rectangle centro) => CalcularCruce(area, centro).Util > 0;

    static Rectangle RegionColumnas(Esquina e, Rectangle area, Rectangle centro)
    {
        int izq = Math.Max(centro.Left, area.Left + AnchoMin), der = Math.Min(centro.Right, area.Right - AnchoMin);
        int medio = area.Top + (area.Height / 2);
        int x1 = EsDerecha(e) ? der : area.Left, x2 = EsDerecha(e) ? area.Right : izq;
        return EsAbajo(e) ? Rectangle.FromLTRB(x1, medio, x2, area.Bottom) : Rectangle.FromLTRB(x1, area.Top, x2, medio);
    }

    static Rectangle RegionMolinete(Esquina e, Rectangle area, Rectangle centro)
    {
        int izq = Math.Max(centro.Left, area.Left + AnchoMin), der = Math.Min(centro.Right, area.Right - AnchoMin);
        int arr = Math.Max(centro.Top, area.Top + AltoMin), aba = Math.Min(centro.Bottom, area.Bottom - AltoMin);
        return e switch
        {
            Esquina.ArribaIzq => Rectangle.FromLTRB(area.Left, area.Top, der, arr),
            Esquina.ArribaDer => Rectangle.FromLTRB(der, area.Top, area.Right, aba),
            Esquina.AbajoDer => Rectangle.FromLTRB(izq, aba, area.Right, area.Bottom),
            _ => Rectangle.FromLTRB(area.Left, arr, izq, area.Bottom),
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
