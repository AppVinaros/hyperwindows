using System.Drawing;

namespace HyperWindows.Nucleo.Geometria;

/// <summary>El sitio que queda libre entre las ventanas de un grupo cuando el usuario las ha estirado a su gusto.</summary>
public static class Huecos
{
    /// <summary>
    /// Los rectángulos libres que no se pueden agrandar por ningún lado, de mayor a menor. Pueden pisarse entre sí: un hueco
    /// en L da dos.
    /// </summary>
    /// <param name="area">Zona de trabajo.</param>
    /// <param name="ocupados">Dónde están las ventanas.</param>
    /// <param name="separacion">Lo que hay que dejar entre una ventana y otra.</param>
    /// <param name="minimo">Los más pequeños no cuentan.</param>
    public static IReadOnlyList<Rectangle> De(Rectangle area, IReadOnlyCollection<Rectangle> ocupados, int separacion, Size minimo)
    {
        List<Rectangle> tapado = [.. ocupados.Select(o => Rectangle.Inflate(o, separacion, separacion))];
        List<Rectangle> libres = [area];
        foreach (var t in tapado)
        {
            // Lo que queda de cada uno a cada lado de la ventana, entero: por eso se pisan.
            libres = [.. libres.SelectMany(l => Alrededor(l, t)).Where(l => l.Width >= minimo.Width && l.Height >= minimo.Height).Distinct()];
            libres = [.. libres.Where(l => !libres.Exists(o => o != l && o.Contains(l)))];
        }

        return [.. libres.OrderByDescending(Rectangulos.Superficie)];
    }

    static IEnumerable<Rectangle> Alrededor(Rectangle l, Rectangle t) => !l.IntersectsWith(t) ? [l] :
    [
        Rectangle.FromLTRB(l.Left, l.Top, t.Left, l.Bottom), Rectangle.FromLTRB(t.Right, l.Top, l.Right, l.Bottom),
        Rectangle.FromLTRB(l.Left, l.Top, l.Right, t.Top), Rectangle.FromLTRB(l.Left, t.Bottom, l.Right, l.Bottom),
    ];
}
