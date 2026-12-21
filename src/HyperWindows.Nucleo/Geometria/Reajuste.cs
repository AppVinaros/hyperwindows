using System.Drawing;
using static HyperWindows.Nucleo.Geometria.Rectangulos;

namespace HyperWindows.Nucleo.Geometria;

/// <summary>Al estirar una ventana, las que tocan el borde que se ha movido lo siguen. Las demás no se mueven.</summary>
public static class Reajuste
{
    /// <summary>Lo menos que se deja a una ventana que se aparta, aunque ella admita menos.</summary>
    public static readonly Size Minimo = new(160, 100);

    const int Redondeo = 2; // de los marcos

    /// <summary>Dónde queda cada ventana cuando el usuario deja la número <paramref name="cual"/> en <paramref name="ahora"/>.</summary>
    /// <param name="sitios">Dónde estaban todas.</param>
    /// <param name="cual">La que ha estirado.</param>
    /// <param name="ahora">Cómo la ha dejado.</param>
    /// <param name="minimos">Tamaño mínimo de cada una: el borde se para antes de dejar a otra por debajo.</param>
    /// <param name="separacion">Separación entre ventanas.</param>
    public static IReadOnlyList<Rectangle> Estirar(IReadOnlyList<Rectangle> sitios, int cual, Rectangle ahora, IReadOnlyList<Size> minimos, int separacion)
    {
        Rectangle[] r = [.. sitios];
        foreach (var b in Enum.GetValues<Borde>())
        {
            // Se gira todo para que el borde que se mueve sea siempre el derecho.
            Rectangle[] girados = [.. r.Select(x => Girar(x, b))];
            int hasta = Girar(ahora, b).Right;
            if (girados[cual].Right != hasta)
            {
                int[] anchos = [.. minimos.Select(m => b is Borde.Izq or Borde.Der ? Math.Max(m.Width, Minimo.Width) : Math.Max(m.Height, Minimo.Height))];
                MoverDerecho(girados, cual, hasta, anchos, separacion);
                r = [.. girados.Select(x => Girar(x, b))];
            }
        }

        return r;
    }

    /// <summary>
    /// Da a cada ventana al menos el tamaño que admite su aplicación, a costa de las que la tocan: si no, se quedaría más grande
    /// que su sitio y unas taparían a otras. Si no caben todas, se acerca lo que puede.
    /// </summary>
    /// <param name="sitios">Dónde irían.</param>
    /// <param name="minimos">Tamaño mínimo de cada una.</param>
    /// <param name="area">Zona de trabajo: crecen hacia dentro.</param>
    /// <param name="separacion">Separación entre ventanas.</param>
    public static IReadOnlyList<Rectangle> Respetar(IReadOnlyList<Rectangle> sitios, IReadOnlyList<Size> minimos, Rectangle area, int separacion)
    {
        var r = sitios;
        for (int i = 0; i < r.Count; i++)
        {
            var ahora = Crecer(r[i], minimos[i], area);
            r = ahora == r[i] ? r : Estirar(r, i, ahora, minimos, separacion);
        }

        return r;
    }

    static Rectangle Crecer(Rectangle r, Size minimo, Rectangle area)
    {
        int ancho = Math.Max(r.Width, minimo.Width), alto = Math.Max(r.Height, minimo.Height);
        return new Rectangle(r.Right >= area.Right ? r.Right - ancho : r.Left, r.Bottom >= area.Bottom ? r.Bottom - alto : r.Top, ancho, alto);
    }

    /// <summary>La central sin lo que pisa de las demás: cada una le quita por el lado por el que menos entra.</summary>
    public static Rectangle SinPisar(Rectangle centro, IEnumerable<Rectangle> otras)
    {
        foreach (var o in otras.Where(o => TieneSuperficie(Rectangle.Intersect(centro, o))))
        {
            Rectangle[] quedan =
            [
                Rectangle.FromLTRB(o.Right, centro.Top, centro.Right, centro.Bottom), Rectangle.FromLTRB(centro.Left, centro.Top, o.Left, centro.Bottom),
                Rectangle.FromLTRB(centro.Left, o.Bottom, centro.Right, centro.Bottom), Rectangle.FromLTRB(centro.Left, centro.Top, centro.Right, o.Top),
            ];
            centro = quedan.Where(TieneSuperficie).DefaultIfEmpty(centro).MaxBy(Superficie);
        }

        return centro;
    }

    /// <summary>Lleva el borde <paramref name="b"/> a la derecha. Aplicado dos veces, lo deja como estaba.</summary>
    static Rectangle Girar(Rectangle r, Borde b) => b switch
    {
        Borde.Izq => Rectangle.FromLTRB(-r.Right, r.Top, -r.Left, r.Bottom),
        Borde.Arriba => Rectangle.FromLTRB(-r.Bottom, -r.Right, -r.Top, -r.Left),
        Borde.Abajo => Rectangle.FromLTRB(r.Top, r.Left, r.Bottom, r.Right),
        _ => r,
    };

    static void MoverDerecho(Rectangle[] r, int cual, int hasta, int[] minimos, int separacion)
    {
        int desde = r[cual].Right;
        var (antes, despues) = Pegadas(r, cual, separacion + Redondeo);
        int d = Limitar(hasta - desde, r, minimos, hasta > desde ? despues : antes.Where(i => i != cual));
        foreach (int i in antes)
        {
            r[i].Width += d;
        }

        foreach (int i in despues)
        {
            r[i] = Rectangle.FromLTRB(r[i].Left + d, r[i].Top, r[i].Right, r[i].Bottom);
        }

        foreach (int i in Enumerable.Range(0, r.Length).Where(i => !antes.Contains(i) && !despues.Contains(i) && r[i].Left >= desde))
        {
            r[i] = Apartar(r[i], r[cual], minimos[i], separacion);
        }
    }

    /// <summary>Si había un hueco y la estirada alcanza ahora a la otra, la aparta. Si no le quedaría sitio, la tapa.</summary>
    static Rectangle Apartar(Rectangle r, Rectangle estirada, int minimo, int separacion)
    {
        int borde = estirada.Right + separacion;
        bool alcanzada = r.Left < estirada.Right && Comparten(estirada, r, separacion + Redondeo);
        return alcanzada && r.Right - borde >= minimo ? Rectangle.FromLTRB(borde, r.Top, r.Right, r.Bottom) : r;
    }

    /// <summary>Ventanas a un lado y a otro de la línea que se mueve: las que tocan a la estirada, las que tocan a esas, etcétera.</summary>
    static (HashSet<int> Antes, HashSet<int> Despues) Pegadas(Rectangle[] r, int cual, int alcance)
    {
        int linea = r[cual].Right;
        HashSet<int> antes = [cual], despues = [];
        int habia;
        do
        {
            habia = antes.Count + despues.Count;
            for (int i = 0; i < r.Length; i++)
            {
                if (Math.Abs(r[i].Left - linea) <= alcance && antes.Any(x => Comparten(r[x], r[i], alcance)))
                {
                    despues.Add(i);
                }
                else if (Math.Abs(r[i].Right - linea) <= alcance && despues.Any(x => Comparten(r[x], r[i], alcance)))
                {
                    antes.Add(i);
                }
            }
        }
        while (antes.Count + despues.Count > habia);
        return (antes, despues);
    }

    /// <summary>¿Están una al lado de la otra en un buen tramo, no solo por la esquina?</summary>
    static bool Comparten(Rectangle a, Rectangle b, int alcance) => Math.Min(a.Bottom, b.Bottom) - Math.Max(a.Top, b.Top) > alcance;

    /// <summary>Recorta el movimiento para que ninguna de las que encogen baje de su mínimo.</summary>
    static int Limitar(int d, Rectangle[] r, int[] minimos, IEnumerable<int> encogen)
    {
        int tope = encogen.Select(i => Math.Max(0, r[i].Width - minimos[i])).DefaultIfEmpty(int.MaxValue).Min();
        return Math.Sign(d) * Math.Min(Math.Abs(d), tope);
    }
}
