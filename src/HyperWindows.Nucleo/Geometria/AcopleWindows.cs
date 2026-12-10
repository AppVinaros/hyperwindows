using System.Drawing;
using System.Globalization;

namespace HyperWindows.Nucleo.Geometria;

/// <summary>Una ventana que se le pide a Windows que acople, para que forme parte de un grupo suyo.</summary>
/// <param name="Ventana">Manejador de la ventana.</param>
/// <param name="Zona">Rectángulo que se le pide a Windows: el sitio de la ventana, llevado hasta los bordes de la pantalla.</param>
/// <param name="Exacto">Sitio donde la deja HyperWindows: se vuelve a poner ahí después de acoplarla.</param>
public sealed record Acople(long Ventana, Rectangle Zona, Rectangle Exacto);

/// <summary>Cuentas para meter un grupo de HyperWindows en un grupo de Windows.</summary>
/// <remarks>
/// Windows solo agrupa ventanas acopladas que tocan al menos dos bordes de la pantalla. Por eso la central en L y en molinete,
/// que flota en medio, se queda fuera; en columnas, que va de arriba abajo, entra.
/// </remarks>
public static class AcopleWindows
{
    /// <summary>Distancia máxima a un borde para considerar que lo toca (la separación entre ventanas).</summary>
    public const int Tolerancia = Distribucion.SeparacionMax + 2;

    /// <summary>
    /// La zona que se le pide a Windows para una ventana con este marco: cada lado que está cerca de un borde del área llega hasta él.
    /// Null si no toca al menos dos bordes.
    /// </summary>
    public static Rectangle? Zona(Rectangle marco, Rectangle area)
    {
        var (izq, a) = Llevar(marco.Left, area.Left);
        var (arriba, b) = Llevar(marco.Top, area.Top);
        var (der, c) = Llevar(marco.Right, area.Right);
        var (abajo, d) = Llevar(marco.Bottom, area.Bottom);
        return a + b + c + d >= 2 && marco.Width > 0 && marco.Height > 0 ? Rectangle.FromLTRB(izq, arriba, der, abajo) : null;
    }

    /// <summary>El lado, llevado al borde si está cerca, y 1 si lo toca.</summary>
    static (int Lado, int Toca) Llevar(int lado, int borde) => Math.Abs(lado - borde) <= Tolerancia ? (borde, 1) : (lado, 0);

    /// <summary>Los acoples de un grupo: cada ventana que toca dos bordes, con su zona y su sitio.</summary>
    public static IReadOnlyList<Acople> De(IEnumerable<(long Ventana, Rectangle Marco)> ventanas, Rectangle area) =>
        [.. ventanas.Where(v => v.Ventana != 0).Select(v => (v, z: Zona(v.Marco, area))).Where(x => x.z != null).Select(x => new Acople(x.v.Ventana, x.z!.Value, x.v.Marco))];

    /// <summary>Los argumentos para el proceso que acopla: el área y, por cada ventana, «ventana,zona,exacto».</summary>
    public static IReadOnlyList<string> Argumentos(Rectangle area, IEnumerable<Acople> acoples)
    {
        ArgumentNullException.ThrowIfNull(acoples);
        return [Texto(area), .. acoples.Select(a => FormattableString.Invariant($"{a.Ventana},{Texto(a.Zona)},{Texto(a.Exacto)}"))];
    }

    /// <summary>Lee lo que escribe <see cref="Argumentos"/>. Null si algo no se entiende.</summary>
    public static (Rectangle Area, IReadOnlyList<Acople> Acoples)? Leer(IReadOnlyList<string> a)
    {
        ArgumentNullException.ThrowIfNull(a);
        if (a.Count < 2 || Rect(a[0].Split(',')) is not { } area)
        {
            return null;
        }

        var acoples = new List<Acople>();
        foreach (var t in a.Skip(1))
        {
            var p = t.Split(',');
            if (p.Length != 9 || !long.TryParse(p[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out var h)
                || Rect(p[1..5]) is not { } zona || Rect(p[5..9]) is not { } exacto)
            {
                return null;
            }

            acoples.Add(new Acople(h, zona, exacto));
        }

        return (area, acoples);
    }

    /// <summary>Huella de un grupo: si cambia, hay que volver a acoplarlo.</summary>
    public static string Huella(Rectangle area, IEnumerable<Acople> acoples) => string.Join(' ', Argumentos(area, acoples.OrderBy(a => a.Ventana)));

    static string Texto(Rectangle r) => FormattableString.Invariant($"{r.X},{r.Y},{r.Width},{r.Height}");

    static Rectangle? Rect(string[] p)
    {
        if (p.Length != 4)
        {
            return null;
        }

        var n = new int[4];
        for (int i = 0; i < 4; i++)
        {
            if (!int.TryParse(p[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out n[i]))
            {
                return null;
            }
        }

        return n[2] > 0 && n[3] > 0 ? new Rectangle(n[0], n[1], n[2], n[3]) : null;
    }
}
