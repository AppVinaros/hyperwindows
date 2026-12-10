using System.Drawing;

namespace HyperWindows.Nucleo.Geometria;

/// <summary>Curva de Bézier de una esquina redondeada: va de <see cref="Desde"/> a <see cref="Hasta"/>.</summary>
/// <param name="Desde">Punto donde empieza la curva.</param>
/// <param name="Control1">Primer punto de control.</param>
/// <param name="Control2">Segundo punto de control.</param>
/// <param name="Hasta">Punto donde acaba la curva.</param>
public readonly record struct Curva(PointF Desde, PointF Control1, PointF Control2, PointF Hasta);

/// <summary>Contorno de una ventana a la que el hueco de la central le quita un trozo.</summary>
public static class ContornoEnL
{
    /// <summary>Radio de las esquinas redondeadas.</summary>
    public const float Radio = 8;

    // Constante para aproximar un cuarto de círculo con una curva de Bézier.
    const float Kappa = .5523f;

    // Lados de la ventana que toca el hueco, como bits.
    const int Izq = 1, Arr = 2, Der = 4, Aba = 8;

    delegate Point[] Forma(Rectangle r, Rectangle h);

    // Una forma por cada combinación de lados tocados. Cuando el hueco toca tres lados, la ventana sigue siendo un rectángulo, más pequeño.
    static readonly Forma[] Formas =
    [
        (r, _) => Caja(r.Left, r.Top, r.Right, r.Bottom),                 // ninguno: el hueco está dentro
        CIzquierda,                                                        // izq
        CArriba,                                                           // arr
        (r, h) => [new(h.Right, r.Top), new(r.Right, r.Top), new(r.Right, r.Bottom), new(r.Left, r.Bottom), new(r.Left, h.Bottom), new(h.Right, h.Bottom)], // izq y arr
        CDerecha,                                                          // der
        CDerecha,                                                          // izq y der
        (r, h) => [new(r.Left, r.Top), new(h.Left, r.Top), new(h.Left, h.Bottom), new(r.Right, h.Bottom), new(r.Right, r.Bottom), new(r.Left, r.Bottom)], // arr y der
        (r, h) => Caja(r.Left, h.Bottom, r.Right, r.Bottom),              // izq, arr y der
        CAbajo,                                                            // aba
        (r, h) => [new(r.Left, r.Top), new(r.Right, r.Top), new(r.Right, r.Bottom), new(h.Right, r.Bottom), new(h.Right, h.Top), new(r.Left, h.Top)], // izq y aba
        CAbajo,                                                            // arr y aba
        (r, h) => Caja(h.Right, r.Top, r.Right, r.Bottom),                // izq, arr y aba
        (r, h) => [new(r.Left, r.Top), new(r.Right, r.Top), new(r.Right, h.Top), new(h.Left, h.Top), new(h.Left, r.Bottom), new(r.Left, r.Bottom)], // der y aba
        (r, h) => Caja(r.Left, r.Top, r.Right, h.Top),                    // izq, der y aba
        (r, h) => Caja(r.Left, r.Top, h.Left, r.Bottom),                  // arr, der y aba
        (r, h) => Caja(r.Left, r.Top, h.Left, r.Bottom),                  // los cuatro
    ];

    /// <summary>Vértices, en el sentido de las agujas del reloj, de la ventana <paramref name="r"/> menos el hueco.</summary>
    public static IReadOnlyList<Point> Vertices(Rectangle r, Rectangle hueco)
    {
        var h = Rectangle.Intersect(r, hueco);
        if (!Rectangulos.TieneSuperficie(h))
        {
            return Caja(r.Left, r.Top, r.Right, r.Bottom);
        }

        int lados = (h.Left == r.Left ? Izq : 0) | (h.Top == r.Top ? Arr : 0) | (h.Right == r.Right ? Der : 0) | (h.Bottom == r.Bottom ? Aba : 0);
        return Formas[lados](r, h);
    }

    // Mordisco en mitad de un lado (varias ventanas en la misma esquina): en forma de C.
    static Point[] CAbajo(Rectangle r, Rectangle h) =>
        [new(r.Left, r.Top), new(r.Right, r.Top), new(r.Right, r.Bottom), new(h.Right, r.Bottom), new(h.Right, h.Top), new(h.Left, h.Top), new(h.Left, r.Bottom), new(r.Left, r.Bottom)];

    static Point[] CArriba(Rectangle r, Rectangle h) =>
        [new(r.Left, r.Top), new(h.Left, r.Top), new(h.Left, h.Bottom), new(h.Right, h.Bottom), new(h.Right, r.Top), new(r.Right, r.Top), new(r.Right, r.Bottom), new(r.Left, r.Bottom)];

    static Point[] CDerecha(Rectangle r, Rectangle h) =>
        [new(r.Left, r.Top), new(r.Right, r.Top), new(r.Right, h.Top), new(h.Left, h.Top), new(h.Left, h.Bottom), new(r.Right, h.Bottom), new(r.Right, r.Bottom), new(r.Left, r.Bottom)];

    static Point[] CIzquierda(Rectangle r, Rectangle h) =>
        [new(r.Left, r.Top), new(r.Right, r.Top), new(r.Right, r.Bottom), new(r.Left, r.Bottom), new(r.Left, h.Bottom), new(h.Right, h.Bottom), new(h.Right, h.Top), new(r.Left, h.Top)];

    static Point[] Caja(int x1, int y1, int x2, int y2) => [new(x1, y1), new(x2, y1), new(x2, y2), new(x1, y2)];

    /// <summary>Contorno redondeado: una curva por vértice, metido <paramref name="dentro"/> píxeles hacia el interior.</summary>
    /// <remarks>Entre una curva y la siguiente se traza una recta.</remarks>
    public static IReadOnlyList<Curva> Redondear(IReadOnlyList<Point> v, int dentro)
    {
        int n = v.Count;
        var q = new PointF[n];
        for (int k = 0; k < n; k++)
        {
            Point a = v[(k + n - 1) % n], p = v[k], s = v[(k + 1) % n];
            // En sentido horario, el interior queda a la derecha de cada lado: normal (-dy, dx).
            int nx = -Math.Sign(p.Y - a.Y) - Math.Sign(s.Y - p.Y), ny = Math.Sign(p.X - a.X) + Math.Sign(s.X - p.X);
            q[k] = new PointF(p.X + ((float)nx * dentro), p.Y + ((float)ny * dentro));
        }

        var curvas = new Curva[n];
        for (int k = 0; k < n; k++)
        {
            PointF a = q[(k + n - 1) % n], p = q[k], s = q[(k + 1) % n];
            PointF e = Hacia(p, a, Radio), f = Hacia(p, s, Radio);
            curvas[k] = new Curva(e, Mezcla(e, p), Mezcla(f, p), f);
        }

        return curvas;
    }

    static PointF Hacia(PointF p, PointF o, float r)
    {
        float dx = o.X - p.X, dy = o.Y - p.Y, l = Math.Max(1, Math.Abs(dx) + Math.Abs(dy));
        r = Math.Min(r, l / 2);
        return new PointF(p.X + (dx / l * r), p.Y + (dy / l * r));
    }

    static PointF Mezcla(PointF a, PointF p) => new(a.X + ((p.X - a.X) * Kappa), a.Y + ((p.Y - a.Y) * Kappa));
}
