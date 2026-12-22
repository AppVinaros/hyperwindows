using System.Drawing;

namespace HyperWindows.Nucleo.Bordes;

/// <summary>Un trozo rectangular del borde (un lado o una esquina), con lo que hay que saber de cada uno de sus píxeles.</summary>
public sealed class Tramo
{
    internal Tramo(Rectangle zona, bool esquina)
    {
        (Zona, Esquina) = (zona, esquina);
        int n = zona.Width * zona.Height;
        (Recorrido, Fondo, Cobertura) = (new float[n], new byte[n], new byte[n]);
    }

    /// <summary>Dónde va.</summary>
    public Rectangle Zona { get; }

    /// <summary>¿Es una esquina? Si no, un lado.</summary>
    public bool Esquina { get; }

    /// <summary>Distancia, en píxeles, desde el principio del borde siguiendo la línea.</summary>
    internal float[] Recorrido { get; }

    /// <summary>De 0 (el canto de fuera) a 255 (el de dentro).</summary>
    internal byte[] Fondo { get; }

    /// <summary>Cuánto tapa el borde ese píxel: 0 nada, 255 entero. En medio, el suavizado de las curvas.</summary>
    internal byte[] Cobertura { get; }
}

/// <summary>Redondeo de cada clase de esquina del borde.</summary>
/// <param name="Fuera">Canto de fuera de las esquinas que salen.</param>
/// <param name="Dentro">Canto de dentro de las esquinas que salen.</param>
/// <param name="Entrante">Canto de fuera de las esquinas que entran: las del mordisco de la central en una L.</param>
public readonly record struct Redondeo(int Fuera, int Dentro, int Entrante);

/// <summary>El borde de una ventana, con la misma anchura en todos los lados, como una cinta que la recorre en el sentido del reloj.</summary>
public sealed class Cinta
{
    /// <summary>Esquina del contorno. <c>Antes</c> y <c>Despues</c>: hacia dónde va el lado que llega y el que sale. <c>Largo</c>: lo que ocupa de cada lado.</summary>
    readonly record struct Vertice(Point P, Size Antes, Size Despues, bool Sale, int Fuera, int Dentro, int Largo);

    readonly List<Tramo> tramos = [];
    readonly List<Rectangle> esquinas = [], tiras = [];

    Cinta(int grosor) => Grosor = grosor;

    /// <summary>Anchura, en píxeles.</summary>
    public int Grosor { get; }

    /// <summary>Longitud de la vuelta entera, en píxeles.</summary>
    public float Largo { get; private set; }

    /// <summary>Lados y esquinas. No se pisan.</summary>
    public IReadOnlyList<Tramo> Tramos => tramos;

    /// <summary>Contorno del interior con las esquinas en ángulo recto.</summary>
    public IReadOnlyList<Point> Interior { get; private set; } = [];

    /// <summary>Cuadros de las esquinas: ahí el interior no es el de <see cref="Interior"/>, sino el de <see cref="Tiras"/>.</summary>
    public IReadOnlyList<Rectangle> Esquinas => esquinas;

    /// <summary>El interior dentro de los cuadros de las esquinas, en tiras de un píxel de alto.</summary>
    public IReadOnlyList<Rectangle> Tiras => tiras;

    /// <summary>Borde por dentro del contorno <paramref name="vertices"/>, en el sentido del reloj. Null si no cabe.</summary>
    public static Cinta? Crear(IReadOnlyList<Point> vertices, int grosor, Redondeo redondeo)
    {
        var v = SinRepetir(vertices);
        if (v.Count < 4)
        {
            return null;
        }

        int menor = Enumerable.Range(0, v.Count).Min(k => Distancia(v[k], v[(k + 1) % v.Count]));
        int g = Math.Min(grosor, menor / 2);
        if (g < 1)
        {
            return null;
        }

        var c = new Cinta(g);
        c.Trazar([.. Enumerable.Range(0, v.Count).Select(k => c.Esquina(v[(k + v.Count - 1) % v.Count], v[k], v[(k + 1) % v.Count], redondeo))]);
        return c;
    }

    static List<Point> SinRepetir(IReadOnlyList<Point> v) => [.. v.Where((p, i) => p != v[(i + 1) % v.Count])];

    static int Distancia(Point a, Point b) => Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y);

    static Size Direccion(Point a, Point b) => new(Math.Sign(b.X - a.X), Math.Sign(b.Y - a.Y));

    /// <summary>En el sentido del reloj, el interior queda a la derecha.</summary>
    static Size HaciaDentro(Size d) => new(-d.Height, d.Width);

    Vertice Esquina(Point a, Point p, Point s, Redondeo r)
    {
        Size antes = Direccion(a, p), despues = Direccion(p, s);
        int tope = Math.Min(Distancia(a, p), Distancia(p, s)) / 2;
        if ((antes.Width * despues.Height) - (antes.Height * despues.Width) > 0)
        {
            int fuera = Math.Min(r.Fuera, tope), dentro = Math.Min(r.Dentro, tope - Grosor);
            return new Vertice(p, antes, despues, true, fuera, dentro, Math.Max(fuera, Grosor + dentro));
        }

        int entra = Math.Min(r.Entrante, tope);
        return new Vertice(p, antes, despues, false, entra, entra + Grosor, entra);
    }

    void Trazar(List<Vertice> v)
    {
        Interior = [.. v.Select(x => x.P + (HaciaDentro(x.Antes) * Grosor) + (HaciaDentro(x.Despues) * Grosor))];
        float s = 0;
        for (int k = 0; k < v.Count; k++)
        {
            float largo = LargoDe(v[k]);
            tramos.Add(Curvar(v[k], s, largo));
            s += largo;
            Vertice a = v[k], b = v[(k + 1) % v.Count];
            int recta = Distancia(a.P, b.P) - a.Largo - b.Largo;
            if (recta > 0)
            {
                tramos.Add(Lado(a, recta, s));
                s += recta;
            }
        }

        Largo = s;
    }

    /// <summary>Lo que mide la línea del medio al dar la vuelta a la esquina.</summary>
    float LargoDe(Vertice v)
    {
        float medio = Grosor / 2f;
        if (!v.Sale)
        {
            return MathF.PI / 2 * (v.Fuera + medio);
        }

        float radio = Math.Max(v.Fuera - medio, 0);
        return (2 * (v.Largo - medio - radio)) + (MathF.PI / 2 * radio);
    }

    static Rectangle Caja(Point a, Point b) => Rectangle.FromLTRB(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Max(a.X, b.X), Math.Max(a.Y, b.Y));

    static float A(PointF p, Size d) => (p.X * d.Width) + (p.Y * d.Height);

    Tramo Lado(Vertice v, int recta, float s)
    {
        var inicio = v.P + (v.Despues * v.Largo);
        var dentro = HaciaDentro(v.Despues);
        var t = new Tramo(Caja(inicio, inicio + (v.Despues * recta) + (dentro * Grosor)), false);
        for (int i = 0; i < t.Recorrido.Length; i++)
        {
            var p = Pixel(t.Zona, i, inicio);
            t.Recorrido[i] = s + A(p, v.Despues);
            t.Fondo[i] = Profundidad(A(p, dentro));
            t.Cobertura[i] = 255;
        }

        return t;
    }

    /// <summary>Centro del píxel <paramref name="i"/> de la zona, visto desde <paramref name="origen"/>.</summary>
    static PointF Pixel(Rectangle zona, int i, Point origen) =>
        new(zona.X + (i % zona.Width) + .5f - origen.X, zona.Y + (i / zona.Width) + .5f - origen.Y);

    byte Profundidad(float d) => (byte)Math.Clamp(d / Grosor * 255, 0, 255);

    Tramo Curvar(Vertice v, float s, float largo)
    {
        // Los ejes de la esquina: hacia atrás por el lado que llega y hacia delante por el que sale.
        Size atras = v.Antes * -1, delante = v.Despues;
        int desde = v.Sale ? 0 : -Grosor;
        var t = new Tramo(Caja(v.P + (atras * desde) + (delante * desde), v.P + (atras * v.Largo) + (delante * v.Largo)), true);
        esquinas.Add(t.Zona);
        var interior = new bool[t.Recorrido.Length];
        for (int i = 0; i < interior.Length; i++)
        {
            var p = Pixel(t.Zona, i, v.P);
            float a = A(p, atras), b = A(p, delante);
            float d = v.Sale ? DesdeFuera(a, b, v.Fuera) : DesdeEntrante(a, b, v.Fuera);
            interior[i] = v.Sale ? EsInterior(a, b, v.Dentro) : d > Grosor;
            t.Recorrido[i] = s + (MathF.Atan2(v.Largo - a, v.Largo - b) / (MathF.PI / 2) * largo);
            t.Fondo[i] = Profundidad(d);
            t.Cobertura[i] = interior[i] ? (byte)0 : (byte)(Math.Clamp(d + .5f, 0, 1) * 255);
        }

        AnotarTiras(t.Zona, interior);
        return t;
    }

    static float DesdeFuera(float a, float b, int radio) =>
        a < radio && b < radio ? radio - Hipotenusa(radio - a, radio - b) : Math.Min(a, b);

    /// <summary>En una esquina que entra, el centro de la curva está fuera. Sin redondeo, en ángulo recto.</summary>
    static float DesdeEntrante(float a, float b, int radio) =>
        radio == 0 ? Math.Max(-a, -b) : Hipotenusa(radio - a, radio - b) - radio;

    bool EsInterior(float a, float b, int radio)
    {
        int c = Grosor + radio;
        return a < c && b < c ? Hipotenusa(c - a, c - b) < radio : Math.Min(a, b) > Grosor;
    }

    static float Hipotenusa(float a, float b) => MathF.Sqrt((a * a) + (b * b));

    void AnotarTiras(Rectangle zona, bool[] interior)
    {
        for (int y = 0; y < zona.Height; y++)
        {
            int desde = Array.IndexOf(interior, true, y * zona.Width, zona.Width);
            if (desde >= 0)
            {
                int hasta = Array.LastIndexOf(interior, true, ((y + 1) * zona.Width) - 1, zona.Width);
                tiras.Add(new Rectangle(zona.X + (desde % zona.Width), zona.Y + y, hasta - desde + 1, 1));
            }
        }
    }
}
