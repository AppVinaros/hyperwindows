using System.Drawing;

namespace HyperWindows.Nucleo.Geometria;

/// <summary>Contorno de una ventana a la que el hueco de la central le quita un trozo.</summary>
public static class ContornoEnL
{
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
}
