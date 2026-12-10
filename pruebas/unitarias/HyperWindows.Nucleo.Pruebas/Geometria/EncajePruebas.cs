using HyperWindows.Nucleo.Geometria;
using static HyperWindows.Nucleo.Geometria.Rectangulos;

namespace HyperWindows.Nucleo.Pruebas.Geometria;

/// <summary>Reparto en L con todas las mezclas de terminales y aplicaciones rectangulares.</summary>
public class EncajePruebas
{
    static readonly Rectangle Area = new(1920, 0, 1920, 1032);

    public static TheoryData<string, Rectangle, bool> Centrales => new()
    {
        { "centro habitual", CentroHabitual(Area), true },
        { "central pequeña", new Rectangle(1920 + 539, 317, 844, 438), true },
        { "descentrada", new Rectangle(1920 + 600, 200, 900, 516), false },
        { "esquina", new Rectangle(1920, 0, 960, 516), false },
        { "mitad izquierda", new Rectangle(1920, 0, 960, 1032), false },
        { "pegada arriba", new Rectangle(1920 + 400, 0, 1000, 500), false },
    };

    public static TheoryData<string, Rectangle, bool, int, int> Casos()
    {
        var datos = new TheoryData<string, Rectangle, bool, int, int>();
        foreach (var c in Centrales)
        {
            foreach (int min in new[] { 400, 500 })
            {
                foreach (int sep in new[] { 0, 7, 8, 16 })
                {
                    datos.Add((string)c[0], (Rectangle)c[1], (bool)c[2], min, sep);
                }
            }
        }

        return datos;
    }

    [Theory]
    [MemberData(nameof(Casos))]
    public void Ningun_reparto_se_sale_ni_se_pisa_ni_tapa_a_las_rigidas(string nombre, Rectangle c, bool centrada, int minAncho, int sep)
    {
        var d = new Distribucion { Separacion = sep };
        var min = new Size(minAncho, minAncho == 400 ? 200 : 240);
        for (int mezcla = 0; mezcla < 16; mezcla++)
        {
            var piezas = Esquinas.Todas.Select((e, i) => new Pieza(d.Region(e, Area, c, Modo.EnL), (mezcla >> i & 1) == 1, min)).ToList();
            var reparto = new Encaje(d).Encajar(piezas, Area, c, null);
            string t = $"{nombre}, mínimo {min.Width}, separación {sep}, rígidas {mezcla}";

            Assert.True(reparto.Sitios.All(Area.Contains), "dentro de la pantalla: " + t);
            NoSePisan(reparto, d.Hueco(c), sep, t);
            for (int i = 0; i < 4; i++)
            {
                CadaPiezaEnSuSitio(piezas[i], reparto.Sitios[i], reparto.Lados[i], d.Hueco(c), t);
            }

            if (mezcla == 0)
            {
                Assert.Equal(piezas.Select(p => p.Cuarto), reparto.Sitios);
            }

            if (centrada && min.Width == 400)
            {
                SinHuecosYEstable(d, piezas, reparto, c, t);
            }
        }
    }

    static void NoSePisan(Reparto reparto, Rectangle hueco, int sep, string t)
    {
        var ve = reparto.Sitios.Select(r => Trozos(r, hueco)).ToList();
        int g = sep / 2 * 2;
        for (int i = 0; i < 4; i++)
        {
            for (int j = i + 1; j < 4; j++)
            {
                Assert.False(ve[i].Any(a => ve[j].Any(b => Rectangle.Inflate(a, g, g).IntersectsWith(b))), $"no se pisan {i} y {j}: {t}");
            }
        }
    }

    static void CadaPiezaEnSuSitio(Pieza p, Rectangle sitio, int lado, Rectangle hueco, string t)
    {
        if (!p.Rigida)
        {
            Assert.True(sitio.Contains(p.Cuarto), "la terminal no pierde sitio: " + t);
        }
        else if (lado >= 0)
        {
            Assert.True(!sitio.IntersectsWith(hueco) && sitio.Width >= p.Min.Width && sitio.Height >= p.Min.Height, "rectangular, sin tapar y con su mínimo: " + t);
        }
        else
        {
            Assert.True(MayorLibre(p.Cuarto, hueco, p.Min) == null || !p.Cuarto.IntersectsWith(hueco), "en L solo si no cabe en ningún lado: " + t);
        }
    }

    /// <summary>Con la central centrada se usa casi toda la pantalla, y moverla un poco no cambia a nadie de lado.</summary>
    static void SinHuecosYEstable(Distribucion d, List<Pieza> piezas, Reparto reparto, Rectangle c, string t)
    {
        var hueco = d.Hueco(c);
        double anillo = Superficie(Area) - (double)Superficie(hueco);
        double usado = reparto.Sitios.Sum(r => Trozos(r, hueco).Sum(x => (double)Superficie(x)));
        Assert.True(usado / anillo > (d.Separacion > 8 ? 0.95 : 0.975), $"se usa toda la pantalla ({usado / anillo:P1}): {t}");

        var c2 = c;
        c2.Offset(12, 6);
        var movidas = Esquinas.Todas.Select((e, i) => piezas[i] with { Cuarto = d.Region(e, Area, c2, Modo.EnL) }).ToList();
        Assert.Equal(reparto.Lados, new Encaje(d).Encajar(movidas, Area, c2, reparto.Lados).Lados);
    }

    [Fact]
    public void Una_rigida_se_queda_con_un_lado_y_la_vecina_crece()
    {
        var d = new Distribucion();
        var c = CentroHabitual(Area);
        var piezas = Esquinas.Todas.Select((e, i) => new Pieza(d.Region(e, Area, c, Modo.EnL), i == 1, new Size(516, 200))).ToList();
        var r = new Encaje(d).Encajar(piezas, Area, c, null);
        Assert.Equal(new Rectangle(1920 + 964, 0, 956, 250), r.Sitios[1]); // la franja de arriba
        Assert.Equal(2, r.Lados[1]);
        Assert.Equal(258, r.Sitios[2].Top); // la de abajo sube hasta la central
    }

    [Fact]
    public void Una_rigida_que_no_toca_el_hueco_se_queda_entera()
    {
        var d = new Distribucion();
        var c = new Rectangle(1920 + 800, 400, 300, 200);
        var lejos = new Pieza(new Rectangle(1920, 0, 300, 300), true, new Size(100, 100));
        var r = new Encaje(d).Encajar([lejos], Area, c, null);
        Assert.Equal(Encaje.EnteraEnL, r.Lados[0]);
    }

    [Fact]
    public void Una_rigida_que_no_cabe_en_ningun_lado_se_queda_en_L()
    {
        var d = new Distribucion();
        var c = CentroHabitual(Area);
        var piezas = Esquinas.Todas.Select(e => new Pieza(d.Region(e, Area, c, Modo.EnL), true, new Size(2000, 2000))).ToList();
        var r = new Encaje(d).Encajar(piezas, Area, c, null);
        Assert.All(r.Lados, l => Assert.Equal(Encaje.EnteraEnL, l));
        Assert.Equal(piezas.Select(p => p.Cuarto), r.Sitios);
    }

    [Fact]
    public void Ante_un_empate_se_queda_con_los_lados_de_antes()
    {
        // Pantalla cuadrada y central centrada: el reparto y su reflejo valen lo mismo.
        var area = new Rectangle(0, 0, 1200, 1200);
        var c = new Rectangle(300, 300, 600, 600);
        var d = new Distribucion();
        var piezas = Esquinas.Todas.Select(e => new Pieza(d.Region(e, area, c, Modo.EnL), true, new Size(250, 250))).ToList();
        var encaje = new Encaje(d);
        var primero = encaje.Encajar(piezas, area, c, null).Lados;
        static int Espejo(int lado) => lado is 0 or 1 ? 1 - lado : lado;
        int[] reflejo = [Espejo(primero[1]), Espejo(primero[0]), Espejo(primero[3]), Espejo(primero[2])];

        Assert.Equal(reflejo, encaje.Encajar(piezas, area, c, reflejo).Lados);
        Assert.Equal(primero, encaje.Encajar(piezas, area, c, primero).Lados);
    }

    [Fact]
    public void Lo_de_antes_no_cuenta_si_se_gana_mucho_cambiando()
    {
        var d = new Distribucion();
        var c = CentroHabitual(Area);
        var piezas = Esquinas.Todas.Select((e, i) => new Pieza(d.Region(e, Area, c, Modo.EnL), i == 1, new Size(516, 200))).ToList();
        var r = new Encaje(d).Encajar(piezas, Area, c, [-1, 1, -1, -1]); // el lado derecho no le cabe
        Assert.Equal(2, r.Lados[1]);
    }

    [Fact]
    public void Sin_piezas_no_hay_reparto()
    {
        var r = new Encaje(new Distribucion()).Encajar([], Area, CentroHabitual(Area), null);
        Assert.Empty(r.Sitios);
        Assert.Empty(r.Lados);
    }
}
