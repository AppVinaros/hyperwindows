using System.Drawing;
using static HyperWindows.Nucleo.Geometria.Rectangulos;

namespace HyperWindows.Nucleo.Geometria;

/// <summary>Una ventana del reparto en L. Rígida: solo sabe ser un rectángulo (todas menos las terminales).</summary>
/// <param name="Cuarto">Esquina entera que le tocaría en L.</param>
/// <param name="Rigida">Si no sabe poner su contenido en L.</param>
/// <param name="Min">Tamaño mínimo útil.</param>
public sealed record Pieza(Rectangle Cuarto, bool Rigida, Size Min);

/// <summary>Resultado del reparto: el sitio de cada pieza y el lado de la central que le ha tocado.</summary>
/// <param name="Sitios">Rectángulo de cada pieza, en el mismo orden.</param>
/// <param name="Lados">Lado de cada pieza (ver <see cref="Encaje.EnteraEnL"/>).</param>
public sealed record Reparto(IReadOnlyList<Rectangle> Sitios, IReadOnlyList<int> Lados);

/// <summary>Reparte la pantalla sin dejar brazos de L vacíos: cada rígida se queda con un lado de la central y las vecinas crecen hasta ocupar el otro.</summary>
public sealed class Encaje(Distribucion distribucion)
{
    /// <summary>Lado de una pieza que se queda entera, en forma de L. Los demás: 0 izquierda, 1 derecha, 2 arriba, 3 abajo.</summary>
    public const int EnteraEnL = -1;

    // Repetir la elección de antes cuenta un 10 % más: así no bailan al mover un poco la central.
    const double PremioRepetir = 1.1, PesoTotal = 0.2;
    const int VueltasMax = 8;

    /// <summary>Busca el mejor reparto. <paramref name="antes"/> es el lado que tenía cada una: solo se cambia si se gana bastante.</summary>
    public Reparto Encajar(IReadOnlyList<Pieza> piezas, Rectangle area, Rectangle centro, IReadOnlyList<int>? antes)
    {
        var hueco = distribucion.Hueco(centro);
        var opciones = piezas.Select(p => Opciones(p, hueco)).ToArray();
        Reparto mejor = new([], []);
        double nota = -1;
        int total = opciones.Aggregate(1, (n, o) => n * o.Count);
        for (int k = 0; k < total; k++)
        {
            var (sitios, lados) = Combinacion(opciones, k);
            Crecer(sitios, lados, area, hueco);
            double n = Nota(piezas, sitios, hueco) * (antes != null && lados.SequenceEqual(antes) ? PremioRepetir : 1);
            if (n > nota)
            {
                (nota, mejor) = (n, new Reparto(sitios, lados));
            }
        }

        return mejor;
    }

    /// <summary>La combinación número <paramref name="k"/>: cada pieza con una de sus opciones.</summary>
    static (Rectangle[] Sitios, int[] Lados) Combinacion(IReadOnlyList<(int Lado, Rectangle Sitio)>[] opciones, int k)
    {
        var sitios = new Rectangle[opciones.Length];
        var lados = new int[opciones.Length];
        for (int i = 0, resto = k; i < opciones.Length; resto /= opciones[i].Count, i++)
        {
            (lados[i], sitios[i]) = opciones[i][resto % opciones[i].Count];
        }

        return (sitios, lados);
    }

    /// <summary>Gana el reparto que deja más sitio a la rígida que menos tiene; el total desempata.</summary>
    static double Nota(IReadOnlyList<Pieza> piezas, Rectangle[] sitios, Rectangle hueco)
    {
        var ve = sitios.Select(r => Trozos(r, hueco).Sum(t => (double)Superficie(t))).ToArray();
        return ve.Where((_, i) => piezas[i].Rigida).DefaultIfEmpty(0).Min() + (ve.Sum() * PesoTotal);
    }

    /// <summary>Lados de la central en los que cabe la pieza; si no cabe en ninguno, se queda en L.</summary>
    static List<(int Lado, Rectangle Sitio)> Opciones(Pieza p, Rectangle hueco)
    {
        var r = p.Cuarto;
        if (!p.Rigida || !r.IntersectsWith(hueco))
        {
            return [(EnteraEnL, r)];
        }

        Rectangle[] lados =
        [
            Rectangle.FromLTRB(r.Left, r.Top, Math.Min(r.Right, hueco.Left), r.Bottom), Rectangle.FromLTRB(Math.Max(r.Left, hueco.Right), r.Top, r.Right, r.Bottom),
            Rectangle.FromLTRB(r.Left, r.Top, r.Right, Math.Min(r.Bottom, hueco.Top)), Rectangle.FromLTRB(r.Left, Math.Max(r.Top, hueco.Bottom), r.Right, r.Bottom),
        ];
        int minW = Math.Max(1, p.Min.Width), minH = Math.Max(1, p.Min.Height);
        var caben = lados.Select((x, i) => (i, x)).Where(x => x.x.Width >= minW && x.x.Height >= minH).ToList();
        return caben.Count > 0 ? caben : [(EnteraEnL, r)];
    }

    /// <summary>Estira cada ventana hasta topar con otra. Las que se quedan en L pueden meterse bajo la central; las demás, no.</summary>
    void Crecer(Rectangle[] s, int[] lados, Rectangle area, Rectangle hueco)
    {
        int g = distribucion.Separacion / 2 * 2; // la misma separación que dejan los cuartos
        bool cambia = true;
        for (int vuelta = 0; cambia && vuelta < VueltasMax; vuelta++)
        {
            cambia = false;
            for (int i = 0; i < s.Length; i++)
            {
                var r = Estirar(s[i], Topes(s, i, lados[i], hueco, g), area);
                cambia |= r != s[i];
                s[i] = r;
            }
        }
    }

    /// <summary>Lo que frena a la pieza <paramref name="i"/>: lo que se ve de las demás, con su separación, y el hueco si no puede meterse debajo.</summary>
    static List<Rectangle> Topes(Rectangle[] s, int i, int lado, Rectangle hueco, int g)
    {
        var topes = s.Where((_, j) => j != i).SelectMany(r => Trozos(r, hueco)).Select(r => Rectangle.Inflate(r, g, g)).ToList();
        if (lado != EnteraEnL || !s[i].IntersectsWith(hueco))
        {
            topes.Add(hueco);
        }

        return topes;
    }

    /// <summary>Lleva cada borde hasta el tope más cercano que tenga enfrente, o hasta el borde de la pantalla.</summary>
    static Rectangle Estirar(Rectangle r, List<Rectangle> topes, Rectangle area)
    {
        int izq = topes.Where(t => EnAlto(t, r) && t.Right <= r.Left).Select(t => t.Right).Append(area.Left).Max();
        r = Rectangle.FromLTRB(izq, r.Top, r.Right, r.Bottom);
        int der = topes.Where(t => EnAlto(t, r) && t.Left >= r.Right).Select(t => t.Left).Append(area.Right).Min();
        r = Rectangle.FromLTRB(r.Left, r.Top, der, r.Bottom);
        int arr = topes.Where(t => EnAncho(t, r) && t.Bottom <= r.Top).Select(t => t.Bottom).Append(area.Top).Max();
        r = Rectangle.FromLTRB(r.Left, arr, r.Right, r.Bottom);
        int aba = topes.Where(t => EnAncho(t, r) && t.Top >= r.Bottom).Select(t => t.Top).Append(area.Bottom).Min();
        return Rectangle.FromLTRB(r.Left, r.Top, r.Right, aba);
    }

    static bool EnAlto(Rectangle t, Rectangle r) => t.Top < r.Bottom && t.Bottom > r.Top;

    static bool EnAncho(Rectangle t, Rectangle r) => t.Left < r.Right && t.Right > r.Left;
}
