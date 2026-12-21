using System.Drawing;

namespace HyperWindows.Nucleo.Geometria;

/// <summary>Una línea entre dos vecinas que el usuario puede llevar a otro sitio.</summary>
public enum Divisor
{
    /// <summary>En L: la línea vertical que separa las de la izquierda de las de la derecha.</summary>
    CruceX,

    /// <summary>En L: la línea horizontal que separa las de arriba de las de abajo.</summary>
    CruceY,

    /// <summary>En columnas: la línea que parte la columna de la izquierda.</summary>
    MedioIzq,

    /// <summary>En columnas: la línea que parte la columna de la derecha.</summary>
    MedioDer,

    /// <summary>En filas: la línea que parte la fila de arriba.</summary>
    MedioArriba,

    /// <summary>En filas: la línea que parte la fila de abajo.</summary>
    MedioAbajo,
}

/// <summary>
/// Dónde ha dejado el usuario las líneas entre vecinas. Null: donde las pone el programa.
/// Se guardan en proporción, para que sigan en su sitio si la central se mueve o cambia de tamaño:
/// las del cruce respecto a la central (0 su borde izquierdo o de arriba, 1 el otro) y las de columnas y filas respecto a la pantalla.
/// </summary>
public readonly record struct Divisiones(double? CruceX, double? CruceY, double? MedioIzq, double? MedioDer, double? MedioArriba = null, double? MedioAbajo = null)
{
    /// <summary>Lleva la línea <paramref name="d"/> a la coordenada <paramref name="posicion"/> (x si es vertical, y si es horizontal).</summary>
    public Divisiones Con(Divisor d, int posicion, Rectangle area, Rectangle centro) => d switch
    {
        Divisor.CruceX => this with { CruceX = Fraccion(posicion, centro.Left, centro.Width) },
        Divisor.CruceY => this with { CruceY = Fraccion(posicion, centro.Top, centro.Height) },
        Divisor.MedioIzq => this with { MedioIzq = Fraccion(posicion, area.Top, area.Height) },
        Divisor.MedioDer => this with { MedioDer = Fraccion(posicion, area.Top, area.Height) },
        Divisor.MedioArriba => this with { MedioArriba = Fraccion(posicion, area.Left, area.Width) },
        _ => this with { MedioAbajo = Fraccion(posicion, area.Left, area.Width) },
    };

    /// <summary>Devuelve la línea <paramref name="d"/> a donde la pone el programa.</summary>
    public Divisiones Sin(Divisor d) => d switch
    {
        Divisor.CruceX => this with { CruceX = null },
        Divisor.CruceY => this with { CruceY = null },
        Divisor.MedioIzq => this with { MedioIzq = null },
        Divisor.MedioDer => this with { MedioDer = null },
        Divisor.MedioArriba => this with { MedioArriba = null },
        _ => this with { MedioAbajo = null },
    };

    static double Fraccion(int posicion, int inicio, int largo) =>
        largo <= 0 ? 0.5 : Math.Clamp((posicion - inicio) / (double)largo, 0, 1);
}

/// <summary>Una barra que se puede arrastrar: un borde de la central o una línea entre vecinas.</summary>
/// <param name="Linea">El tramo de la línea: un rectángulo de ancho 0 si es vertical, o de alto 0 si es horizontal.</param>
/// <param name="Borde">Si es un borde de la central, cuál.</param>
/// <param name="Divisor">Si es una línea entre vecinas, cuál.</param>
public sealed record Barra(Rectangle Linea, Borde? Borde, Divisor? Divisor)
{
    /// <summary>¿Va de arriba abajo? Entonces se arrastra en horizontal.</summary>
    public bool Vertical => Linea.Width == 0;

    /// <summary>Largo del tramo.</summary>
    public int Largo => Vertical ? Linea.Height : Linea.Width;

    /// <summary>Coordenada de la línea: la x si es vertical, la y si es horizontal.</summary>
    public int Posicion => Vertical ? Linea.X : Linea.Y;
}

/// <summary>Las barras de un grupo y cuál hay bajo el ratón.</summary>
public static class Barras
{
    // Un tramo más corto que esto no se ofrece: no se vería y estorbaría.
    const int TramoMinimo = 40;

    /// <summary>Largo del asa: el trozo del centro de la línea donde aparece la barra. El resto del borde queda para estirar solo esa ventana.</summary>
    public const int Asa = 160;

    /// <summary>El asa de la barra: un tramo corto en medio de la línea, sin llegar a <paramref name="punta"/> píxeles de los extremos.</summary>
    public static Rectangle AsaDe(Barra b, int punta)
    {
        int quita = Math.Max(punta, (b.Largo - Asa) / 2);
        return b.Vertical ? Rectangle.Inflate(b.Linea, 0, -quita) : Rectangle.Inflate(b.Linea, -quita, 0);
    }

    /// <summary>Todas las barras que se pueden arrastrar en el grupo. Primero los bordes de la central.</summary>
    /// <param name="d">Distribución.</param>
    /// <param name="area">Zona de trabajo del monitor.</param>
    /// <param name="centro">Rectángulo de la central.</param>
    /// <param name="modo">Modo del grupo.</param>
    /// <param name="div">Líneas que el usuario ha movido.</param>
    /// <param name="ocupadas">Esquinas con ventana. Una línea que cae dentro de una sola ventana no se ofrece. Null: las cuatro.</param>
    public static IReadOnlyList<Barra> De(Distribucion d, Rectangle area, Rectangle centro, Modo modo, Divisiones div, IReadOnlySet<Esquina>? ocupadas = null)
    {
        var todas = ocupadas ?? new HashSet<Esquina>();
        var l = new List<Barra>(Bordes(area, centro, modo, todas));
        if (Distribuciones.Encima(modo))
        {
            l.AddRange(Cruce(d, area, centro, div, todas, modo));
        }
        else if (modo == Modo.Columnas)
        {
            l.AddRange(Medios(d, area, centro, div, todas));
        }
        else if (modo == Modo.Filas)
        {
            l.AddRange(MediosFilas(d, area, centro, div, todas));
        }

        return [.. l.Where(b => b.Largo >= TramoMinimo)];
    }

    /// <summary>La barra cuya asa está junto al punto, o null. Las esquinas de la central se dejan libres: ahí Windows ya deja estirar en diagonal.</summary>
    public static Barra? Bajo(IEnumerable<Barra> barras, Point p, Rectangle centro, int alcance, int punta)
    {
        if (CercaDeEsquina(p, centro, punta))
        {
            return null;
        }

        return barras.FirstOrDefault(b => Junto(b, p, alcance, punta));
    }

    /// <summary>Entre <paramref name="barras"/>, la que corresponde a <paramref name="antes"/> tras moverse: la misma línea, en el tramo más cercano al punto.</summary>
    public static Barra? Misma(IEnumerable<Barra> barras, Barra antes, Point p) =>
        barras.Where(b => b.Borde == antes.Borde && b.Divisor == antes.Divisor)
            .OrderBy(b => b.Vertical ? Distancia(p.Y, b.Linea.Top, b.Linea.Bottom) : Distancia(p.X, b.Linea.Left, b.Linea.Right))
            .FirstOrDefault();

    static bool Junto(Barra b, Point p, int alcance, int punta)
    {
        var asa = AsaDe(b, punta);
        return b.Vertical
            ? Math.Abs(p.X - asa.X) <= alcance && p.Y > asa.Top && p.Y < asa.Bottom
            : Math.Abs(p.Y - asa.Y) <= alcance && p.X > asa.Left && p.X < asa.Right;
    }

    static bool CercaDeEsquina(Point p, Rectangle c, int punta) =>
        Math.Min(Math.Abs(p.X - c.Left), Math.Abs(p.X - c.Right)) <= punta && Math.Min(Math.Abs(p.Y - c.Top), Math.Abs(p.Y - c.Bottom)) <= punta;

    static int Distancia(int v, int inicio, int fin) => v < inicio ? inicio - v : v > fin ? v - fin : 0;

    static Barra Vertical(int x, int arriba, int abajo, Borde? b, Divisor? d) => new(Rectangle.FromLTRB(x, arriba, x, abajo), b, d);

    static Barra Horizontal(int y, int izq, int der, Borde? b, Divisor? d) => new(Rectangle.FromLTRB(izq, y, der, y), b, d);

    /// <summary>Los bordes de la central. En molinete y columnas siguen hasta el borde de la pantalla: son también la línea entre dos vecinas.</summary>
    static IEnumerable<Barra> Bordes(Rectangle a, Rectangle c, Modo modo, IReadOnlySet<Esquina> ocupadas) => modo switch
    {
        Modo.Filas => [Horizontal(c.Top, a.Left, a.Right, Borde.Arriba, null), Horizontal(c.Bottom, a.Left, a.Right, Borde.Abajo, null)],
        Modo.Abanico =>
        [
            Vertical(c.Left, a.Top, a.Bottom, Borde.Izq, null), Vertical(c.Right, a.Top, a.Bottom, Borde.Der, null),
            Horizontal(c.Top, c.Left, c.Right, Borde.Arriba, null),
        ],
        Modo.AlLado => ocupadas.Any(e => !Rectangulos.EsDerecha(e))
            ? [Vertical(c.Left, a.Top, a.Bottom, Borde.Izq, null)]
            : [Vertical(c.Right, a.Top, a.Bottom, Borde.Der, null)],
        Modo.Molinete =>
        [
            Vertical(c.Left, c.Top, a.Bottom, Borde.Izq, null), Vertical(c.Right, a.Top, c.Bottom, Borde.Der, null),
            Horizontal(c.Top, a.Left, c.Right, Borde.Arriba, null), Horizontal(c.Bottom, c.Left, a.Right, Borde.Abajo, null),
        ],
        Modo.Columnas => [Vertical(c.Left, a.Top, a.Bottom, Borde.Izq, null), Vertical(c.Right, a.Top, a.Bottom, Borde.Der, null)],
        _ =>
        [
            Vertical(c.Left, c.Top, c.Bottom, Borde.Izq, null), Vertical(c.Right, c.Top, c.Bottom, Borde.Der, null),
            Horizontal(c.Top, c.Left, c.Right, Borde.Arriba, null), Horizontal(c.Bottom, c.Left, c.Right, Borde.Abajo, null),
        ],
    };

    /// <summary>En L: la cruz donde se juntan las cuatro, a los dos lados de la central (o entera, si no pasa por debajo de ella).</summary>
    /// <remarks>Con el grupo a medias, solo los tramos que separan dos ventanas distintas.</remarks>
    static IEnumerable<Barra> Cruce(Distribucion d, Rectangle a, Rectangle c, Divisiones div, IReadOnlySet<Esquina> ocupadas, Modo modo)
    {
        var p = d.PuntoCruce(a, c, div);
        var h = d.Hueco(c);
        bool Separa(Esquina x, Esquina y) => Formas.Separa(x, y, ocupadas, modo);
        bool arriba = Separa(Esquina.ArribaIzq, Esquina.ArribaDer), abajo = Separa(Esquina.AbajoIzq, Esquina.AbajoDer);
        bool izq = Separa(Esquina.ArribaIzq, Esquina.AbajoIzq), der = Separa(Esquina.ArribaDer, Esquina.AbajoDer);
        IEnumerable<Barra> verticales = p.X > h.Left && p.X < h.Right
            ? [.. Si(arriba, Vertical(p.X, a.Top, h.Top, null, Divisor.CruceX)), .. Si(abajo, Vertical(p.X, h.Bottom, a.Bottom, null, Divisor.CruceX))]
            : Si(arriba || abajo, Vertical(p.X, a.Top, a.Bottom, null, Divisor.CruceX));
        IEnumerable<Barra> horizontales = p.Y > h.Top && p.Y < h.Bottom
            ? [.. Si(izq, Horizontal(p.Y, a.Left, h.Left, null, Divisor.CruceY)), .. Si(der, Horizontal(p.Y, h.Right, a.Right, null, Divisor.CruceY))]
            : Si(izq || der, Horizontal(p.Y, a.Left, a.Right, null, Divisor.CruceY));
        return verticales.Concat(horizontales);
    }

    static IEnumerable<Barra> Si(bool hay, Barra b) => hay ? [b] : [];

    /// <summary>En columnas: la línea que parte cada columna en dos, si hay dos ventanas en ella.</summary>
    static IEnumerable<Barra> Medios(Distribucion d, Rectangle a, Rectangle c, Divisiones div, IReadOnlySet<Esquina> ocupadas)
    {
        var h = d.Hueco(c);
        return
        [
            .. Si(Formas.Separa(Esquina.ArribaIzq, Esquina.AbajoIzq, ocupadas, Modo.Columnas), Horizontal(Distribucion.Particion(a, div.MedioIzq), a.Left, h.Left, null, Divisor.MedioIzq)),
            .. Si(Formas.Separa(Esquina.ArribaDer, Esquina.AbajoDer, ocupadas, Modo.Columnas), Horizontal(Distribucion.Particion(a, div.MedioDer), h.Right, a.Right, null, Divisor.MedioDer)),
        ];
    }

    /// <summary>En filas: la línea que parte cada fila en dos, si hay dos ventanas en ella.</summary>
    static IEnumerable<Barra> MediosFilas(Distribucion d, Rectangle a, Rectangle c, Divisiones div, IReadOnlySet<Esquina> ocupadas)
    {
        var h = d.Hueco(c);
        return
        [
            .. Si(Formas.Separa(Esquina.ArribaIzq, Esquina.ArribaDer, ocupadas, Modo.Filas), Vertical(Distribucion.ParticionFila(a, div.MedioArriba), a.Top, h.Top, null, Divisor.MedioArriba)),
            .. Si(Formas.Separa(Esquina.AbajoIzq, Esquina.AbajoDer, ocupadas, Modo.Filas), Vertical(Distribucion.ParticionFila(a, div.MedioAbajo), h.Bottom, a.Bottom, null, Divisor.MedioAbajo)),
        ];
    }
}
