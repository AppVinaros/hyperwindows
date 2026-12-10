using System.Drawing;

namespace HyperWindows.Nucleo.Geometria;

/// <summary>Zona de un dibujo en miniatura de una distribución y el hueco al que corresponde (null: el centro).</summary>
/// <param name="Zona">Rectángulo dentro del dibujo.</param>
/// <param name="Hueco">Esquina que representa, o null si es la central.</param>
public readonly record struct ZonaDibujo(Rectangle Zona, Esquina? Hueco);

/// <summary>Dibujo en miniatura de las distribuciones, como los del panel del botón de maximizar.</summary>
public static class DibujoDistribucion
{
    /// <summary>Las distribuciones con cuatro ventanas, en el orden en que se enseñan.</summary>
    public static IReadOnlyList<Modo> Modos => Distribuciones.Completas;

    /// <summary>Nombre corto de una distribución con cuatro ventanas.</summary>
    public static string Nombre(Modo m) => Distribuciones.Nombre(m);

    /// <summary>Nombre corto de un hueco.</summary>
    public static string Nombre(Esquina? e) => e switch
    {
        null => "Centro",
        Esquina.ArribaIzq => "Arriba izq.",
        Esquina.ArribaDer => "Arriba der.",
        Esquina.AbajoDer => "Abajo der.",
        _ => "Abajo izq.",
    };

    /// <summary>
    /// Esquinas que se dibujan: las de los puestos fijos de la distribución (abanico), las del grupo si se dan,
    /// o las cuatro. Al lado, si el grupo no dice dónde está la otra, a la derecha.
    /// </summary>
    public static IReadOnlySet<Esquina> Ocupadas(Modo m, IReadOnlySet<Esquina>? grupo)
    {
        if (Distribuciones.Puestos(m) is { } puestos)
        {
            return puestos.ToHashSet();
        }

        if (m == Modo.AlLado && grupo is not { Count: 1 })
        {
            return new HashSet<Esquina> { Esquina.AbajoDer };
        }

        return grupo is { Count: > 0 } g ? g : Esquinas.Todas.ToHashSet();
    }

    /// <summary>La central del dibujo: un 40 % del tamaño, centrada, estirada como la estire la distribución.</summary>
    public static Rectangle Centro(Rectangle d, Modo m, IReadOnlySet<Esquina>? grupo = null)
    {
        int w = d.Width * 4 / 10, h = d.Height * 4 / 10;
        var libre = new Rectangle(d.X + ((d.Width - w) / 2), d.Y + ((d.Height - h) / 2), w, h);
        return Rectangulos.Centro(d, libre, m, Ocupadas(m, grupo));
    }

    /// <summary>Las zonas de alrededor de la central <paramref name="c"/> en el dibujo <paramref name="a"/>: una por ventana, con la forma que toma según cuántas haya.</summary>
    public static IReadOnlyList<ZonaDibujo> Zonas(Rectangle a, Rectangle c, Modo m, IReadOnlySet<Esquina>? grupo = null)
    {
        var ocupadas = Ocupadas(m, grupo);
        return
        [
            .. Esquinas.Todas.Where(ocupadas.Contains)
                .Select(e => new ZonaDibujo(Formas.DeLa(e, ocupadas, m).Select(x => Trozo(x, a, c, m)).Where(Rectangulos.TieneSuperficie).DefaultIfEmpty().Aggregate(Rectangle.Union), e))
                .Where(z => Rectangulos.TieneSuperficie(z.Zona)),
        ];
    }

    /// <summary>Hueco del dibujo bajo el punto: la central si está dentro de ella; si no, la zona más cercana.</summary>
    public static Esquina? HuecoEn(Point p, Rectangle dibujo, Modo m, IReadOnlySet<Esquina>? grupo = null)
    {
        var c = Centro(dibujo, m, grupo);
        if (p.Y >= dibujo.Bottom || c.Contains(p))
        {
            return null; // lo de debajo del dibujo cuenta como el centro
        }

        return Zonas(dibujo, c, m, grupo).MinBy(z => Rectangulos.Hasta(p, z.Zona)).Hueco;
    }

    /// <summary>El trozo de una esquina en el dibujo, antes de repartir las vacías.</summary>
    static Rectangle Trozo(Esquina e, Rectangle a, Rectangle c, Modo m)
    {
        bool d = Rectangulos.EsDerecha(e), b = Rectangulos.EsAbajo(e);
        int medioY = a.Top + (a.Height / 2), medioX = a.Left + (a.Width / 2);
        return m switch
        {
            Modo.Columnas => Rectangle.FromLTRB(d ? c.Right : a.Left, b ? medioY : a.Top, d ? a.Right : c.Left, b ? a.Bottom : medioY),
            Modo.Filas => Rectangle.FromLTRB(d ? medioX : a.Left, b ? c.Bottom : a.Top, d ? a.Right : medioX, b ? a.Bottom : c.Top),
            Modo.Molinete => e switch
            {
                Esquina.ArribaIzq => Rectangle.FromLTRB(a.Left, a.Top, c.Right, c.Top),
                Esquina.ArribaDer => Rectangle.FromLTRB(c.Right, a.Top, a.Right, c.Bottom),
                Esquina.AbajoDer => Rectangle.FromLTRB(c.Left, c.Bottom, a.Right, a.Bottom),
                _ => Rectangle.FromLTRB(a.Left, c.Top, c.Left, a.Bottom),
            },
            Modo.Abanico => e switch
            {
                Esquina.ArribaIzq => Rectangle.FromLTRB(a.Left, a.Top, c.Left, a.Bottom),
                Esquina.ArribaDer => Rectangle.FromLTRB(c.Left, a.Top, c.Right, c.Top),
                Esquina.AbajoDer => Rectangle.FromLTRB(c.Right, a.Top, a.Right, a.Bottom),
                _ => Rectangle.Empty,
            },
            Modo.AlLado => d ? Rectangle.FromLTRB(c.Right, a.Top, a.Right, a.Bottom) : Rectangle.FromLTRB(a.Left, a.Top, c.Left, a.Bottom),
            _ => Rectangulos.Cuadrante(e, a),
        };
    }
}
