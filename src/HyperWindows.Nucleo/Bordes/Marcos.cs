using System.Drawing;
using HyperWindows.Nucleo.Geometria;

namespace HyperWindows.Nucleo.Bordes;

/// <summary>Dónde va el borde de cada ventana de un grupo.</summary>
/// <remarks>
/// El borde va por fuera de la ventana mientras quepa en su mitad de la separación; lo que no cabe entra en la ventana. En el canto
/// de la pantalla va siempre por dentro. Así se ve entero en los cuatro lados, toquen lo que toquen.
/// </remarks>
public static class Marcos
{
    /// <summary>Redondeo de las ventanas de Windows 11, a tamaño normal.</summary>
    public const int RadioWindows = 8;

    // Lo que puede montarse una ventana sobre otra por el redondeo de sus marcos y seguir contando como vecina de ese lado.
    const int Monta = 4;

    /// <summary>Redondeo del trozo que se le quita a cada ventana en L, para que no asome ni falte nada bajo el borde.</summary>
    public static int RadioCorte(EstiloBorde e, int separacion)
    {
        ArgumentNullException.ThrowIfNull(e);
        return Entrante(e, separacion) + e.Grosor;
    }

    /// <summary>Lo que ocupa el borde alrededor de la central. Donde ella llega al canto de la pantalla hay que dejárselo libre para que se vea.</summary>
    public static int MargenCentral(EstiloBorde e, int separacion)
    {
        ArgumentNullException.ThrowIfNull(e);
        return e.Central && e.Linea != null ? Math.Min(e.Grosor, separacion / 2) : 0;
    }

    /// <summary>Borde de cada una de las de alrededor. Null para las que no tienen sitio.</summary>
    /// <param name="vecinas">Las de alrededor de la central.</param>
    /// <param name="centro">La central.</param>
    /// <param name="area">Zona de trabajo.</param>
    /// <param name="separacion">Separación entre ventanas.</param>
    /// <param name="e">Estilo.</param>
    /// <param name="radioWindows">Redondeo que les pone Windows en esa pantalla.</param>
    public static IReadOnlyList<Cinta?> Vecinas(
        IReadOnlyList<Rectangle> vecinas, Rectangle centro, Rectangle area, int separacion, EstiloBorde e, int radioWindows)
    {
        ArgumentNullException.ThrowIfNull(vecinas);
        ArgumentNullException.ThrowIfNull(e);
        int medio = Math.Min(e.Grosor, separacion / 2);
        var hueco = Rectangle.Inflate(centro, separacion - medio, separacion - medio);
        // Las esquinas de la ventana son redondas: lo que el borde no tapa por dentro, lo rellena.
        int dentro = Math.Max(e.Radio, radioWindows - (3 * (e.Grosor - medio)));
        var redondeo = new Redondeo(e.Radio == 0 ? 0 : e.Radio + e.Grosor, dentro, Entrante(e, separacion));
        return
        [
            .. vecinas.Select((r, i) => Cinta.Crear(
                ContornoEnL.Vertices(SinEsquirlas(Crecer(r, [.. vecinas.Where((_, j) => j != i), centro], area, separacion, e.Grosor), hueco, 2 * e.Grosor), hueco), e.Grosor, redondeo)),
        ];
    }

    /// <summary>Borde de la central: por fuera, porque va encima de todo. Null si no hay separación donde ponerlo.</summary>
    /// <param name="centro">La central.</param>
    /// <param name="separacion">Separación entre ventanas.</param>
    /// <param name="e">Estilo.</param>
    /// <param name="radioWindows">Redondeo que le pone Windows; 0 si la ha acoplado.</param>
    public static Cinta? Central(Rectangle centro, int separacion, EstiloBorde e, int radioWindows)
    {
        int g = MargenCentral(e, separacion);
        return g > 0
            ? Cinta.Crear(ContornoEnL.Vertices(Rectangle.Inflate(centro, g, g), Rectangle.Empty), g, new Redondeo(FueraCentral(e.Radio, g, radioWindows), radioWindows, 0))
            : null;
    }

    /// <summary>Si la ventana tiene las esquinas rectas, el borde se redondea por fuera hasta donde aún la rodea entera.</summary>
    static int FueraCentral(int radio, int grosor, int radioWindows) =>
        radio == 0 ? 0 : Math.Min(radio + grosor, radioWindows == 0 ? 2 * grosor : radioWindows + grosor);

    /// <summary>La curva del mordisco sigue a la de la central, a la distancia de la separación.</summary>
    static int Entrante(EstiloBorde e, int separacion) =>
        e.Radio == 0 ? 0 : Math.Min(e.Radio, RadioWindows) + separacion - Math.Min(e.Grosor, separacion / 2);

    /// <summary>
    /// Si la central solo muerde unos píxeles de la ventana, o le deja una tira en la que no cabe el borde, se pierde esa tira
    /// (la tapa la separación) y el borde sigue con su grosor.
    /// </summary>
    static Rectangle SinEsquirlas(Rectangle r, Rectangle hueco, int minimo)
    {
        var m = Rectangle.Intersect(r, hueco);
        if (!Rectangulos.TieneSuperficie(m))
        {
            return r;
        }

        // Mordisco en medio de un lado: se quita la tira que no llega.
        var (izq, der) = SinTiras(r.Left, r.Right, m.Left, m.Right, minimo);
        var (arr, aba) = SinTiras(r.Top, r.Bottom, m.Top, m.Bottom, minimo);
        r = Rectangle.FromLTRB(izq, arr, der, aba);
        if (Poco(m.Height, minimo) || Poco(r.Width - m.Width, minimo))
        {
            return m.Top > r.Top ? r with { Height = m.Top - r.Top } : Rectangle.FromLTRB(r.Left, m.Bottom, r.Right, r.Bottom);
        }

        if (Poco(m.Width, minimo) || Poco(r.Height - m.Height, minimo))
        {
            return m.Left > r.Left ? r with { Width = m.Left - r.Left } : Rectangle.FromLTRB(m.Right, r.Top, r.Right, r.Bottom);
        }

        return r;
    }

    static bool Poco(int n, int minimo) => n > 0 && n < minimo;

    static (int Ini, int Fin) SinTiras(int ini, int fin, int desde, int hasta, int minimo) => desde > ini && hasta < fin
        ? (Poco(desde - ini, minimo) ? desde : ini, Poco(fin - hasta, minimo) ? hasta : fin)
        : (ini, fin);

    /// <summary>La ventana más lo que sale el borde por cada lado.</summary>
    static Rectangle Crecer(Rectangle r, IReadOnlyList<Rectangle> otras, Rectangle area, int separacion, int grosor)
    {
        int tope = Math.Min(grosor, separacion);
        int Sale(int hastaPantalla, IEnumerable<int> hastaOtras) =>
            Math.Clamp(Math.Min(hastaPantalla, hastaOtras.Where(d => d >= -Monta).Select(d => d / 2).DefaultIfEmpty(tope).Min()), 0, tope);
        var enFila = otras.Where(o => o.Top < r.Bottom && o.Bottom > r.Top).ToList();
        var enColumna = otras.Where(o => o.Left < r.Right && o.Right > r.Left).ToList();
        return Rectangle.FromLTRB(
            r.Left - Sale(r.Left - area.Left, enFila.Select(o => r.Left - o.Right)),
            r.Top - Sale(r.Top - area.Top, enColumna.Select(o => r.Top - o.Bottom)),
            r.Right + Sale(area.Right - r.Right, enFila.Select(o => o.Left - r.Right)),
            r.Bottom + Sale(area.Bottom - r.Bottom, enColumna.Select(o => o.Top - r.Bottom)));
    }
}
