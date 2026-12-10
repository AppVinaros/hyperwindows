using System.Drawing;

namespace HyperWindows.Nucleo.Geometria;

/// <summary>Zona de un dibujo en miniatura de una distribución y el hueco al que corresponde (null: el centro).</summary>
/// <param name="Zona">Rectángulo dentro del dibujo.</param>
/// <param name="Hueco">Esquina que representa, o null si es la central.</param>
public readonly record struct ZonaDibujo(Rectangle Zona, Esquina? Hueco);

/// <summary>Dibujo en miniatura de las distribuciones, como los del panel del botón de maximizar.</summary>
public static class DibujoDistribucion
{
    /// <summary>Las distribuciones, en el orden en que se enseñan.</summary>
    public static IReadOnlyList<Modo> Modos { get; } = [Modo.EnL, Modo.Molinete, Modo.Columnas];

    /// <summary>Nombre corto de una distribución.</summary>
    public static string Nombre(Modo m) => m == Modo.EnL ? "En L" : m.ToString();

    /// <summary>Nombre corto de un hueco.</summary>
    public static string Nombre(Esquina? e) => e switch
    {
        null => "Centro",
        Esquina.ArribaIzq => "Arriba izq.",
        Esquina.ArribaDer => "Arriba der.",
        Esquina.AbajoDer => "Abajo der.",
        _ => "Abajo izq.",
    };

    /// <summary>La central del dibujo: un 40 % del tamaño, centrada.</summary>
    public static Rectangle Centro(Rectangle d, Modo m) =>
        Rectangulos.Centro(d, new Rectangle(d.X + (d.Width * 3 / 10), d.Y + (d.Height * 3 / 10), d.Width * 4 / 10, d.Height * 4 / 10), m);

    /// <summary>Las cuatro zonas de alrededor de la central <paramref name="c"/> en el dibujo <paramref name="a"/>.</summary>
    public static IReadOnlyList<ZonaDibujo> Zonas(Rectangle a, Rectangle c, Modo m)
    {
        int medio = a.Top + (a.Height / 2);
        return m switch
        {
            Modo.EnL => [.. Esquinas.Todas.Select(e => new ZonaDibujo(Rectangulos.Cuadrante(e, a), e))],
            Modo.Columnas =>
            [
                new(Rectangle.FromLTRB(a.Left, a.Top, c.Left, medio), Esquina.ArribaIzq), new(Rectangle.FromLTRB(a.Left, medio, c.Left, a.Bottom), Esquina.AbajoIzq),
                new(Rectangle.FromLTRB(c.Right, a.Top, a.Right, medio), Esquina.ArribaDer), new(Rectangle.FromLTRB(c.Right, medio, a.Right, a.Bottom), Esquina.AbajoDer),
            ],
            _ =>
            [
                new(Rectangle.FromLTRB(a.Left, a.Top, c.Right, c.Top), Esquina.ArribaIzq), new(Rectangle.FromLTRB(c.Right, a.Top, a.Right, c.Bottom), Esquina.ArribaDer),
                new(Rectangle.FromLTRB(c.Left, c.Bottom, a.Right, a.Bottom), Esquina.AbajoDer), new(Rectangle.FromLTRB(a.Left, c.Top, c.Left, a.Bottom), Esquina.AbajoIzq),
            ],
        };
    }

    /// <summary>Hueco del dibujo bajo el punto: la central si está dentro de ella; si no, la zona más cercana.</summary>
    public static Esquina? HuecoEn(Point p, Rectangle dibujo, Modo m)
    {
        var c = Centro(dibujo, m);
        if (p.Y >= dibujo.Bottom || c.Contains(p))
        {
            return null; // el rótulo de debajo cuenta como el centro
        }

        return Zonas(dibujo, c, m).MinBy(z => Rectangulos.Hasta(p, z.Zona)).Hueco;
    }
}
