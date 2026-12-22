using System.Drawing;

namespace HyperWindows.Nucleo.Geometria;

/// <summary>Operaciones puras con rectángulos de pantalla. No guardan estado.</summary>
public static class Rectangulos
{
    /// <summary>Punto central del rectángulo.</summary>
    public static Point Medio(Rectangle r) => new(r.X + (r.Width / 2), r.Y + (r.Height / 2));

    /// <summary>Distancia al cuadrado entre dos puntos (para comparar, no hace falta la raíz).</summary>
    public static long Distancia(Point a, Point b) => ((long)(a.X - b.X) * (a.X - b.X)) + ((long)(a.Y - b.Y) * (a.Y - b.Y));

    /// <summary>Distancia al cuadrado de un punto a un rectángulo: 0 si está dentro.</summary>
    public static long Hasta(Point p, Rectangle r) =>
        Distancia(p, new Point(Math.Clamp(p.X, r.Left, r.Right - 1), Math.Clamp(p.Y, r.Top, r.Bottom - 1)));

    /// <summary>Superficie del rectángulo, sin desbordar.</summary>
    public static long Superficie(Rectangle r) => (long)r.Width * r.Height;

    /// <summary>¿Tiene superficie? Los rectángulos de ancho o alto cero o negativo no cuentan.</summary>
    public static bool TieneSuperficie(Rectangle r) => r.Width > 0 && r.Height > 0;

    /// <summary>Cuarta parte de la pantalla que corresponde a una esquina.</summary>
    public static Rectangle Cuadrante(Esquina e, Rectangle area)
    {
        int w = area.Width / 2, h = area.Height / 2;
        return new Rectangle(area.X + (EsDerecha(e) ? w : 0), area.Y + (EsAbajo(e) ? h : 0), w, h);
    }

    /// <summary>¿La esquina está en la mitad derecha?</summary>
    public static bool EsDerecha(Esquina e) => e is Esquina.ArribaDer or Esquina.AbajoDer;

    /// <summary>¿La esquina está en la mitad de abajo?</summary>
    public static bool EsAbajo(Esquina e) => e is Esquina.AbajoDer or Esquina.AbajoIzq;

    /// <summary>Si hay varias ventanas en la misma región, se la reparten por el lado largo: esta es la parte <paramref name="i"/> de <paramref name="n"/>, con <paramref name="separacion"/> píxeles entre una y otra.</summary>
    public static Rectangle Trozo(Rectangle r, int i, int n, int separacion = 0)
    {
        int Corte(int largo, int k) => (largo + separacion) * k / n;
        return r.Width >= r.Height
            ? Rectangle.FromLTRB(r.Left + Corte(r.Width, i), r.Top, r.Left + Corte(r.Width, i + 1) - separacion, r.Bottom)
            : Rectangle.FromLTRB(r.Left, r.Top + Corte(r.Height, i), r.Right, r.Top + Corte(r.Height, i + 1) - separacion);
    }

    /// <summary>Lo que se ve de una ventana cortada por el hueco, en rectángulos que no se pisan.</summary>
    public static IReadOnlyList<Rectangle> Trozos(Rectangle r, Rectangle hueco)
    {
        var h = Rectangle.Intersect(r, hueco);
        if (!TieneSuperficie(h))
        {
            return [r];
        }

        Rectangle[] partes =
        [
            Rectangle.FromLTRB(r.Left, r.Top, r.Right, h.Top), Rectangle.FromLTRB(r.Left, h.Bottom, r.Right, r.Bottom),
            Rectangle.FromLTRB(r.Left, h.Top, h.Left, h.Bottom), Rectangle.FromLTRB(h.Right, h.Top, r.Right, h.Bottom),
        ];
        return [.. partes.Where(TieneSuperficie)];
    }

    /// <summary>Mayor rectángulo de <paramref name="r"/> que no toca el hueco y llega al tamaño mínimo; null si ninguno llega.</summary>
    public static Rectangle? MayorLibre(Rectangle r, Rectangle hueco, Size min)
    {
        var h = Rectangle.Intersect(r, hueco);
        Rectangle[] candidatos = !TieneSuperficie(h) ? [r] :
        [
            Rectangle.FromLTRB(r.Left, r.Top, h.Left, r.Bottom), Rectangle.FromLTRB(h.Right, r.Top, r.Right, r.Bottom),
            Rectangle.FromLTRB(r.Left, r.Top, r.Right, h.Top), Rectangle.FromLTRB(r.Left, h.Bottom, r.Right, r.Bottom),
        ];
        Rectangle? mejor = null;
        foreach (var c in candidatos.Where(c => c.Width >= min.Width && c.Height >= min.Height))
        {
            if (mejor is not { } m || Superficie(c) > Superficie(m))
            {
                mejor = c;
            }
        }

        return mejor;
    }

    /// <summary>¿El centro del rectángulo cae en la zona central de la pantalla (un quinto a cada lado del medio)?</summary>
    public static bool EnZonaCentral(Rectangle r, Rectangle area)
    {
        Point m = Medio(r), c = Medio(area);
        return Math.Abs(m.X - c.X) <= area.Width / 5 && Math.Abs(m.Y - c.Y) <= area.Height / 5;
    }

    /// <summary>Centro que se usa cuando el usuario no ha dado uno: la mitad de la pantalla, centrada.</summary>
    public static Rectangle CentroHabitual(Rectangle area) =>
        new(area.X + (area.Width / 4), area.Y + (area.Height / 4), area.Width / 2, area.Height / 2);

    /// <summary>
    /// Rectángulo de la ventana central según la distribución: en columnas, todo el alto; en filas, todo el ancho; en abanico,
    /// hasta abajo; al lado, todo el alto pegada al lado contrario de la otra ventana (la de la derecha si no se dice).
    /// </summary>
    /// <param name="area">Zona de trabajo.</param>
    /// <param name="libre">Rectángulo que el usuario dio a la central.</param>
    /// <param name="modo">Distribución.</param>
    /// <param name="ocupadas">Esquinas con ventana. Solo cuenta al lado.</param>
    public static Rectangle Centro(Rectangle area, Rectangle libre, Modo modo, IReadOnlySet<Esquina>? ocupadas = null) => modo switch
    {
        Modo.Columnas => new Rectangle(libre.X, area.Y, libre.Width, area.Height),
        Modo.Filas => new Rectangle(area.X, libre.Y, area.Width, libre.Height),
        Modo.Abanico => Rectangle.FromLTRB(libre.Left, libre.Top, libre.Right, area.Bottom),
        Modo.AlLado => AlLado(area, libre, ocupadas?.Any(e => !EsDerecha(e)) == true),
        _ => libre,
    };

    static Rectangle AlLado(Rectangle area, Rectangle libre, bool otraALaIzquierda)
    {
        // Por mucho que se estire, a la otra le queda sitio (un cuarto en los dibujos pequeños).
        int ancho = Math.Min(libre.Width, area.Width - Math.Min(Distribucion.AnchoMin, area.Width / 4));
        return new Rectangle(otraALaIzquierda ? area.Right - ancho : area.Left, area.Y, ancho, area.Height);
    }

    /// <summary>
    /// Lo que se apunta como rectángulo de la central cuando el usuario la estira o la mueve: lo que la distribución le impone
    /// (todo el alto, todo el ancho…) no cuenta, para que al soltar el grupo vuelva al tamaño que tenía.
    /// </summary>
    public static Rectangle Libre(Modo modo, Rectangle ahora, Rectangle antes) => modo switch
    {
        Modo.Columnas => new Rectangle(ahora.X, antes.Y, ahora.Width, antes.Height),
        Modo.Filas => new Rectangle(antes.X, ahora.Y, antes.Width, ahora.Height),
        Modo.Abanico => new Rectangle(ahora.X, ahora.Y, ahora.Width, antes.Height),
        Modo.AlLado => antes with { Width = ahora.Width },
        _ => ahora,
    };
}
