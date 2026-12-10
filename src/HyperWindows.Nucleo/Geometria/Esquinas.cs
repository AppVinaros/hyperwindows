using System.Drawing;
using static HyperWindows.Nucleo.Geometria.Rectangulos;

namespace HyperWindows.Nucleo.Geometria;

/// <summary>Reparto de ventanas sueltas entre las cuatro esquinas.</summary>
public static class Esquinas
{
    /// <summary>Margen para dar por buena una ventana pegada a una esquina.</summary>
    public const int Tolerancia = 48;

    /// <summary>Todas las esquinas, en orden.</summary>
    public static IReadOnlyList<Esquina> Todas { get; } = Enum.GetValues<Esquina>();

    /// <summary>Cada ventana a su esquina más cercana, sin amontonar: como mucho una cuarta parte del total en cada una.</summary>
    public static Dictionary<TClave, Esquina> Asignar<TClave>(IReadOnlyDictionary<TClave, Rectangle> ventanas, Rectangle area)
        where TClave : notnull
    {
        int cupo = (ventanas.Count + 3) / 4;
        var res = new Dictionary<TClave, Esquina>();
        var pares = from v in ventanas
                    from e in Todas
                    orderby Distancia(Medio(v.Value), Medio(Cuadrante(e, area)))
                    select (v.Key, e);
        foreach (var (h, e) in pares.Where(p => !res.ContainsKey(p.Key)))
        {
            if (res.Values.Count(x => x == e) < cupo)
            {
                res[h] = e;
            }
        }

        return res;
    }

    /// <summary>¿Hay una ventana pegada a cada una de las cuatro esquinas? Las que ocupan casi toda la pantalla no cuentan.</summary>
    public static bool CuatroOcupadas(IEnumerable<Rectangle> ventanas, Rectangle a)
    {
        var l = ventanas.Where(r => r.Width <= a.Width * 3 / 4 && r.Height <= a.Height * 3 / 4).ToList();
        return Todas.All(e => l.Any(r => Pegada(r, e, a)));
    }

    /// <summary>¿Toca la ventana esa esquina de la pantalla, con margen?</summary>
    public static bool Pegada(Rectangle r, Esquina e, Rectangle a)
    {
        int x = EsDerecha(e) ? r.Right - a.Right : r.Left - a.Left;
        int y = EsAbajo(e) ? r.Bottom - a.Bottom : r.Top - a.Top;
        return Math.Abs(x) <= Tolerancia && Math.Abs(y) <= Tolerancia;
    }

    /// <summary>La esquina de la región más cercana al punto.</summary>
    public static Esquina MasCercana(Point p, Func<Esquina, Rectangle> region) =>
        Todas.MinBy(e => Hasta(p, region(e)));
}
