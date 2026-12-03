namespace HyperWindows;

enum Modo { Molinete, Columnas, EnL }
enum Esquina { ArribaIzq, ArribaDer, AbajoDer, AbajoIzq }

/// Geometría pura: qué rectángulo le toca a cada ventana alrededor de la central.
static class Distribucion
{
    // Por debajo de esto una ventana no sirve: se deja que la central la tape un poco.
    static int separacion = 8;
    /// Entre las ventanas en L, y entre ellas y la central.
    public static int Separacion { get => separacion; set { separacion = value; memoria = default; } }
    public const int AnchoMin = 320, AltoMin = 140;

    public static Rectangle Centro(Rectangle area, Rectangle libre, Modo modo) =>
        modo == Modo.Columnas ? new Rectangle(libre.X, area.Y, libre.Width, area.Height) : libre;

    public static Rectangle Region(Esquina e, Rectangle area, Rectangle centro, Modo modo)
    {
        if (modo == Modo.EnL)
        {
            // Cada una ocupa su esquina entera; se juntan bajo la central, que las corta por encima.
            int cx = Cruce(area, centro).Punto.X, cy = Cruce(area, centro).Punto.Y;
            return Cuarto(e, area, cx, cy);
        }
        int izq = Math.Max(centro.Left, area.Left + AnchoMin);
        int der = Math.Min(centro.Right, area.Right - AnchoMin);
        if (modo == Modo.Columnas)
        {
            int medio = area.Top + area.Height / 2;
            return e switch
            {
                Esquina.ArribaIzq => Rectangle.FromLTRB(area.Left, area.Top, izq, medio),
                Esquina.AbajoIzq => Rectangle.FromLTRB(area.Left, medio, izq, area.Bottom),
                Esquina.ArribaDer => Rectangle.FromLTRB(der, area.Top, area.Right, medio),
                _ => Rectangle.FromLTRB(der, medio, area.Right, area.Bottom),
            };
        }
        int arr = Math.Max(centro.Top, area.Top + AltoMin);
        int aba = Math.Min(centro.Bottom, area.Bottom - AltoMin);
        return e switch
        {
            Esquina.ArribaIzq => Rectangle.FromLTRB(area.Left, area.Top, der, arr),
            Esquina.ArribaDer => Rectangle.FromLTRB(der, area.Top, area.Right, aba),
            Esquina.AbajoDer => Rectangle.FromLTRB(izq, aba, area.Right, area.Bottom),
            _ => Rectangle.FromLTRB(area.Left, arr, izq, area.Bottom),
        };
    }

    static (Rectangle, Rectangle, (Point, long)) memoria;

    /// Punto donde se juntan las cuatro ventanas en L, y cuánto sitio útil le queda a la que menos (0 = no caben).
    static (Point Punto, long Util) Cruce(Rectangle area, Rectangle centro)
    {
        if (memoria.Item1 == area && memoria.Item2 == centro) return memoria.Item3;
        var m = Medio(centro);
        var p = new Point(Math.Clamp(m.X, area.Left + AnchoMin, area.Right - AnchoMin), Math.Clamp(m.Y, area.Top + AltoMin, area.Bottom - AltoMin));
        long util = DejaSitio(centro, area) ? 1 : 0;
        if (!EnZonaCentral(centro, area))
        {
            // Fuera del centro, juntarlas bajo la central dejaría a alguna sin sitio: se busca el reparto más equilibrado.
            var hueco = Rectangle.Inflate(centro, Separacion, Separacion);
            util = 0;
            double mejor = -1;
            for (int x = area.Left + 240; x <= area.Right - 240; x += 16)
                for (int y = area.Top + AltoMin; y <= area.Bottom - AltoMin; y += 16)
                {
                    long peor = long.MaxValue, suma = 0;
                    foreach (var e in Enum.GetValues<Esquina>())
                    {
                        var l = MayorLibre(Cuarto(e, area, x, y), hueco, new Size(240, AltoMin)) ?? Rectangle.Empty;
                        long a = (long)l.Width * l.Height;
                        peor = Math.Min(peor, a);
                        suma += a;
                    }
                    double nota = peor + suma * 0.05;
                    if (peor > 0 && nota > mejor) { mejor = nota; p = new Point(x, y); util = peor; }
                }
        }
        memoria = (area, centro, (p, util));
        return (p, util);
    }

    public static bool CabeEnL(Rectangle area, Rectangle centro) => Cruce(area, centro).Util > 0;

    static Rectangle Cuarto(Esquina e, Rectangle area, int cx, int cy)
    {
        bool d = e is Esquina.ArribaDer or Esquina.AbajoDer, b = e is Esquina.AbajoDer or Esquina.AbajoIzq;
        int m = Separacion / 2;
        return Rectangle.FromLTRB(d ? cx + m : area.Left, b ? cy + m : area.Top, d ? area.Right : cx - m, b ? area.Bottom : cy - m);
    }

    /// Mayor rectángulo de «r» que no toca el hueco y llega al tamaño mínimo.
    public static Rectangle? MayorLibre(Rectangle r, Rectangle hueco, Size min)
    {
        var h = Rectangle.Intersect(r, hueco);
        Rectangle[] c = h.Width <= 0 || h.Height <= 0 ? [r] :
        [
            Rectangle.FromLTRB(r.Left, r.Top, h.Left, r.Bottom), Rectangle.FromLTRB(h.Right, r.Top, r.Right, r.Bottom),
            Rectangle.FromLTRB(r.Left, r.Top, r.Right, h.Top), Rectangle.FromLTRB(r.Left, h.Bottom, r.Right, r.Bottom),
        ];
        Rectangle? mejor = null;
        foreach (var x in c)
            if (x.Width >= min.Width && x.Height >= min.Height && (mejor is not { } b || (long)x.Width * x.Height > (long)b.Width * b.Height)) mejor = x;
        return mejor;
    }

    public static Rectangle Cuadrante(Esquina e, Rectangle a)
    {
        int w = a.Width / 2, h = a.Height / 2;
        bool der = e is Esquina.ArribaDer or Esquina.AbajoDer, aba = e is Esquina.AbajoDer or Esquina.AbajoIzq;
        return new Rectangle(a.X + (der ? w : 0), a.Y + (aba ? h : 0), w, h);
    }

    /// Si hay varias ventanas en la misma región, se la reparten por el lado largo.
    public static Rectangle Trozo(Rectangle r, int i, int n)
    {
        if (r.Width >= r.Height)
            return Rectangle.FromLTRB(r.Left + r.Width * i / n, r.Top, r.Left + r.Width * (i + 1) / n, r.Bottom);
        return Rectangle.FromLTRB(r.Left, r.Top + r.Height * i / n, r.Right, r.Top + r.Height * (i + 1) / n);
    }

    /// Cada ventana a su esquina más cercana, sin amontonar.
    public static Dictionary<nint, Esquina> Asignar(Dictionary<nint, Rectangle> ventanas, Rectangle area)
    {
        int cupo = (ventanas.Count + 3) / 4;
        var res = new Dictionary<nint, Esquina>();
        var pares = from v in ventanas
                    from e in Enum.GetValues<Esquina>()
                    orderby Distancia(Medio(v.Value), Medio(Cuadrante(e, area)))
                    select (v.Key, e);
        foreach (var (h, e) in pares)
            if (!res.ContainsKey(h) && res.Values.Count(x => x == e) < cupo) res[h] = e;
        return res;
    }

    public static bool EnZonaCentral(Rectangle r, Rectangle area)
    {
        var m = Medio(r);
        return Math.Abs(m.X - Medio(area).X) <= area.Width / 5 && Math.Abs(m.Y - Medio(area).Y) <= area.Height / 5;
    }

    public static bool DejaSitio(Rectangle r, Rectangle area) =>
        r.Width <= area.Width - 2 * AnchoMin && r.Height <= area.Height - 2 * AltoMin;

    public static bool CuatroEsquinasOcupadas(IEnumerable<Rectangle> ventanas, Rectangle a)
    {
        const int tol = 48;
        var l = ventanas.Where(r => r.Width <= a.Width * 3 / 4 && r.Height <= a.Height * 3 / 4).ToList();
        bool Hay(Func<Rectangle, int> x, int ax, Func<Rectangle, int> y, int ay) =>
            l.Any(r => Math.Abs(x(r) - ax) <= tol && Math.Abs(y(r) - ay) <= tol);
        return Hay(r => r.Left, a.Left, r => r.Top, a.Top) && Hay(r => r.Right, a.Right, r => r.Top, a.Top)
            && Hay(r => r.Left, a.Left, r => r.Bottom, a.Bottom) && Hay(r => r.Right, a.Right, r => r.Bottom, a.Bottom);
    }

    public static Rectangle CentroHabitual(Rectangle a) => new(a.X + a.Width / 4, a.Y + a.Height / 4, a.Width / 2, a.Height / 2);

    /// Distancia de un punto a un rectángulo (0 si está dentro).
    public static long Hasta(Point p, Rectangle r) =>
        Distancia(p, new Point(Math.Clamp(p.X, r.Left, r.Right - 1), Math.Clamp(p.Y, r.Top, r.Bottom - 1)));

    public static Point Medio(Rectangle r) => new(r.X + r.Width / 2, r.Y + r.Height / 2);
    public static long Distancia(Point a, Point b) => (long)(a.X - b.X) * (a.X - b.X) + (long)(a.Y - b.Y) * (a.Y - b.Y);
}
