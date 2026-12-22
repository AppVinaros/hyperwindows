using HyperWindows.Nucleo.Bordes;
using HyperWindows.Nucleo.Configuracion;
using HyperWindows.Nucleo.Geometria;

namespace HyperWindows.Nucleo.Pruebas.Bordes;

/// <summary>El borde se ve entero, y con el mismo grosor, en los cuatro lados de cada ventana.</summary>
public sealed class MarcosPruebas
{
    const int Naranja = 0xFF8A1F, Gris = 0x202020;
    static readonly Rectangle Area = new(0, 0, 1920, 1032);

    static Rectangle R(int x1, int y1, int x2, int y2) => Rectangle.FromLTRB(x1, y1, x2, y2);

    static EstiloBorde Liso(int grosor, int radio = 8) => new() { Linea = Naranja, Fondo = Gris, Grosor = grosor, Radio = radio };

    /// <summary>Color de cada píxel del borde.</summary>
    static Dictionary<Point, int> Pintar(Cinta c, EstiloBorde e, double segundos = 0)
    {
        var tinta = new Tinta(e, c);
        tinta.Poner(segundos);
        var d = new Dictionary<Point, int>();
        foreach (var t in c.Tramos)
        {
            var px = new int[t.Zona.Width * t.Zona.Height];
            tinta.Pintar(t, px);
            for (int i = 0; i < px.Length; i++)
            {
                // Los trozos no se pisan: si no, la clave ya estaría.
                d.Add(new Point(t.Zona.X + (i % t.Zona.Width), t.Zona.Y + (i / t.Zona.Width)), px[i]);
            }
        }

        return d;
    }

    static int Grosor(Dictionary<Point, int> px, Point desde, Size paso)
    {
        int n = 0;
        for (int i = 0; i < 60; i++)
        {
            n += px.GetValueOrDefault(desde + (paso * i)) == unchecked((int)0xFF000000 | Naranja) ? 1 : 0;
        }

        return n;
    }

    public static TheoryData<Modo, int, int> Casos()
    {
        var d = new TheoryData<Modo, int, int>();
        foreach (var m in new[] { Modo.EnL, Modo.EnLGirada, Modo.Molinete, Modo.Columnas, Modo.Filas })
        {
            foreach (var (separacion, grosor) in new[] { (10, 2), (8, 4), (4, 6), (0, 3), (24, 12) })
            {
                d.Add(m, separacion, grosor);
            }
        }

        return d;
    }

    [Theory]
    [MemberData(nameof(Casos))]
    public void El_mismo_grosor_en_los_cuatro_lados_y_sin_salirse_de_la_pantalla(Modo modo, int separacion, int grosor)
    {
        var e = Liso(grosor);
        var d = new Distribucion { Separacion = separacion, MargenCentral = Marcos.MargenCentral(e, separacion) };
        var c = d.Apartada(Rectangulos.Centro(Area, Rectangulos.CentroHabitual(Area), modo), Area, modo);
        List<Rectangle> v = [.. Esquinas.Todas.Select(x => d.Region(x, Area, c, modo))];
        var cintas = Marcos.Vecinas(v, c, Area, separacion, e, 8);
        for (int i = 0; i < 4; i++)
        {
            var px = Pintar(cintas[i]!, e);
            Assert.All(px.Keys, p => Assert.True(Area.Contains(p)));

            // A 40 píxeles de la esquina de fuera, que nunca corta la central.
            bool izq = v[i].Left == 0, arr = v[i].Top == 0;
            int x = izq ? 40 : v[i].Right - 40, y = arr ? 40 : v[i].Bottom - 40;
            Assert.Equal(grosor, Grosor(px, new Point(x, v[i].Top - 12), new Size(0, 1)));
            Assert.Equal(grosor, Grosor(px, new Point(x, v[i].Bottom + 11), new Size(0, -1)));
            Assert.Equal(grosor, Grosor(px, new Point(v[i].Left - 12, y), new Size(1, 0)));
            Assert.Equal(grosor, Grosor(px, new Point(v[i].Right + 11, y), new Size(-1, 0)));
        }
    }

    [Theory]
    [InlineData(0, 0, 594, 154)] // la central le muerde unos píxeles por abajo
    [InlineData(0, 490, 594, 648)] // por arriba
    [InlineData(0, 0, 293, 400)] // por la derecha
    [InlineData(907, 0, 1200, 400)] // por la izquierda
    [InlineData(295, 0, 700, 400)] // le deja una tira a la izquierda
    [InlineData(0, 157, 594, 648)] // y encima
    public void Un_mordisco_de_nada_no_adelgaza_el_borde(int x1, int y1, int x2, int y2)
    {
        var centro = R(300, 162, 900, 486);
        var c = Marcos.Vecinas([R(x1, y1, x2, y2)], centro, R(0, 0, 1200, 648), 12, Liso(6), 8)[0]!;
        Assert.Equal(6, c.Grosor);
        Assert.DoesNotContain(c.Tiras, t => t.IntersectsWith(centro));
    }

    [Theory]
    [InlineData(Modo.EnL)]
    [InlineData(Modo.Molinete)]
    [InlineData(Modo.Columnas)]
    public void Los_bordes_de_dos_ventanas_no_se_pisan(Modo modo)
    {
        var e = Liso(8);
        var d = new Distribucion { Separacion = 10 };
        var c = Rectangulos.Centro(Area, Rectangulos.CentroHabitual(Area), modo);
        List<Rectangle> v = [.. Esquinas.Todas.Select(x => d.Region(x, Area, c, modo))];
        var pintado = Marcos.Vecinas(v, c, Area, 10, e, 8).Append(Marcos.Central(c, 10, e, 8))
            .SelectMany(x => Pintar(x!, e).Where(p => p.Value == unchecked((int)0xFF000000 | Naranja)).Select(p => p.Key)).ToList();
        Assert.Equal(pintado.Distinct().Count(), pintado.Count);
    }

    [Fact]
    public void La_central_lo_lleva_por_fuera_y_solo_si_cabe()
    {
        var c = R(480, 258, 1440, 774);
        var px = Pintar(Marcos.Central(c, 10, Liso(3), 8)!, Liso(3));
        Assert.Equal(3, Grosor(px, new Point(900, 250), new Size(0, 1)));
        Assert.DoesNotContain(px, p => (uint)p.Value >> 24 != 0 && R(488, 266, 1432, 766).Contains(p.Key));
        Assert.Null(Marcos.Central(c, 0, Liso(3), 8));
        Assert.Null(Marcos.Central(c, 10, Liso(3) with { Central = false }, 8));
        Assert.Equal(5, Marcos.Central(c, 10, Liso(12), 8)!.Grosor); // no pasa de la mitad de la separación
        Assert.Equal((3, 0, 0), (Marcos.MargenCentral(Liso(3), 10), Marcos.MargenCentral(Liso(3) with { Central = false }, 10), Marcos.MargenCentral(Liso(3) with { Linea = null }, 10)));
    }

    [Fact]
    public void Si_Windows_deja_la_central_en_angulo_recto_el_borde_la_rodea_entera()
    {
        var c = R(480, 258, 1440, 774);
        var px = Pintar(Marcos.Central(c, 10, Liso(3), 0)!, Liso(3));
        Assert.Equal(unchecked((int)0xFF000000 | Gris), px[new Point(477, 255)]); // redondo por fuera
        Assert.Equal(unchecked((int)0xFF000000 | Naranja), px[new Point(479, 257)]); // y sin hueco junto a la esquina
    }

    [Fact]
    public void El_corte_de_la_ventana_no_asoma_por_la_curva_del_mordisco()
    {
        Assert.Equal(8 + 10 - 2 + 2, Marcos.RadioCorte(Liso(2, 32), 10));
        Assert.Equal(2, Marcos.RadioCorte(Liso(2, 0), 10));
        Assert.Equal(4 + 4 - 2 + 6, Marcos.RadioCorte(Liso(6, 4), 4));
    }

    [Fact]
    public void La_central_se_aparta_del_canto_solo_donde_llega_hasta_el()
    {
        var d = new Distribucion { MargenCentral = 3 };
        Assert.Equal(R(480, 3, 1440, 1029), d.Apartada(R(480, 0, 1440, 1032), Area, Modo.Columnas));
        Assert.Equal(R(0, 0, 900, 600), d.Apartada(R(0, 0, 900, 600), Area, Modo.EnL)); // en L la pone el usuario
    }

    [Fact]
    public void Redondeado_deja_fuera_la_esquina_y_el_interior_es_el_de_la_ventana()
    {
        var e = Liso(4, 20);
        var c = Marcos.Vecinas([Area], Rectangle.Empty, Area, 0, e, 8)[0]!;
        var px = Pintar(c, e);
        Assert.Equal(unchecked((int)0xFF000000 | Gris), px[new Point(0, 0)]);
        Assert.Equal(Gris, px[new Point(20, 20)]); // dentro de la ventana no se pinta
        Assert.Contains(px, p => (uint)p.Value >> 24 != 0 && (p.Value & 0xFFFFFF) is not (Naranja or Gris)); // canto suavizado
        Assert.Equal([new Point(4, 4), new Point(1916, 4), new Point(1916, 1028), new Point(4, 1028)], c.Interior);
        Assert.Equal(4, c.Esquinas.Count);
        var tiras = c.Tiras.Where(t => t.X < 100 && t.Y < 100).ToList();
        Assert.True(tiras[0].Width < tiras[^1].Width); // la curva: cada fila, más ancha que la anterior
        Assert.All(px.Where(p => p.Value == Gris), p => Assert.Contains(c.Tiras, t => t.Contains(p.Key)));
        Assert.All(c.Tiras, t => Assert.Equal(Gris, px[t.Location]));
    }

    [Fact]
    public void Sin_sitio_no_hay_borde()
    {
        Assert.Null(Cinta.Crear([], 2, default));
        Assert.Null(Cinta.Crear([new(0, 0), new(1, 0), new(1, 9), new(0, 9)], 2, default));
        Assert.Equal(5, Cinta.Crear([new(0, 0), new(10, 0), new(10, 50), new(0, 50)], 12, new Redondeo(40, 40, 0))!.Grosor);
    }
}
