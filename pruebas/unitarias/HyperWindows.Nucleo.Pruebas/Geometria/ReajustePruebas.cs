using HyperWindows.Nucleo.Geometria;

namespace HyperWindows.Nucleo.Pruebas.Geometria;

public sealed class ReajustePruebas
{
    static readonly Rectangle Area = new(0, 0, 1920, 1032);

    static Rectangle R(int x1, int y1, int x2, int y2) => Rectangle.FromLTRB(x1, y1, x2, y2);

    static IReadOnlyList<Rectangle> Estirar(Rectangle[] r, int cual, Rectangle ahora, int separacion = 0) =>
        Reajuste.Estirar(r, cual, ahora, [.. r.Select(_ => new Size(136, 39))], separacion);

    static readonly Rectangle[] Columnas = [R(0, 0, 480, 516), R(1440, 0, 1920, 516), R(1440, 516, 1920, 1032), R(0, 516, 480, 1032), R(480, 0, 1440, 1032)];

    [Fact]
    public void La_linea_entera_sigue_si_la_de_al_lado_toca_a_varias()
    {
        Assert.Equal([R(0, 0, 700, 516), Columnas[1], Columnas[2], R(0, 516, 700, 1032), R(700, 0, 1440, 1032)], Estirar(Columnas, 0, R(0, 0, 700, 516)));
    }

    [Fact]
    public void Entre_dos_de_la_misma_columna_solo_cambian_ellas()
    {
        Assert.Equal([R(0, 0, 480, 300), Columnas[1], Columnas[2], R(0, 300, 480, 1032), Columnas[4]], Estirar(Columnas, 0, R(0, 0, 480, 300)));
    }

    [Fact]
    public void Las_que_no_tocan_el_borde_no_se_mueven()
    {
        Rectangle[] l = [R(0, 0, 956, 512), R(964, 0, 1920, 512), R(964, 520, 1920, 1032), R(0, 520, 956, 1032)];
        Assert.Equal([R(0, 0, 656, 512), R(664, 0, 1920, 512), l[2], l[3]], Estirar(l, 0, R(0, 0, 656, 512), 8));
    }

    [Fact]
    public void Por_la_esquina_se_adaptan_en_las_dos_direcciones()
    {
        Assert.Equal([R(0, 0, 600, 400), Columnas[1], Columnas[2], R(0, 400, 600, 1032), R(600, 0, 1440, 1032)], Estirar(Columnas, 0, R(0, 0, 600, 400)));
    }

    [Fact]
    public void El_borde_se_para_en_el_minimo_de_la_otra()
    {
        Assert.Equal(R(0, 0, 1280, 516), Estirar(Columnas, 0, R(0, 0, 1500, 516))[0]);
        Assert.Equal(R(0, 0, 480, 932), Estirar(Columnas, 0, R(0, 0, 480, 1032))[0]);
        Assert.Equal(R(160, 0, 1440, 1032), Estirar(Columnas, 4, R(20, 0, 1440, 1032))[4]);
    }

    [Fact]
    public void Donde_no_hay_nadie_queda_el_hueco_y_al_volver_aparta_a_quien_alcance()
    {
        var sola = Estirar(Columnas, 4, R(480, 200, 1440, 1032));
        Assert.Equal(Columnas[..4], sola.Take(4));
        Assert.Equal(R(480, 200, 1440, 1032), sola[4]);

        Rectangle[] conHueco = [R(0, 0, 400, 1032), R(600, 0, 1920, 1032)];
        Assert.Equal([R(0, 0, 500, 1032), conHueco[1]], Estirar(conHueco, 0, R(0, 0, 500, 1032), 8));
        Assert.Equal([R(0, 0, 700, 1032), R(708, 0, 1920, 1032)], Estirar(conHueco, 0, R(0, 0, 700, 1032), 8));
        Assert.Equal(conHueco[1], Estirar(conHueco, 0, R(0, 0, 1900, 1032), 8)[1]); // no cabe: la tapa
    }

    [Theory]
    [InlineData(Modo.Columnas)]
    [InlineData(Modo.Filas)]
    [InlineData(Modo.Molinete)]
    public void Tirando_de_cualquier_borde_interior_no_hay_huecos_ni_solapes(Modo modo)
    {
        var d = new Distribucion { Separacion = 0 };
        var centro = Rectangulos.Centro(Area, Rectangulos.CentroHabitual(Area), modo);
        Rectangle[] r = [.. Esquinas.Todas.Select(e => d.Region(e, Area, centro, modo)), centro];
        for (int i = 0; i < r.Length; i++)
        {
            foreach (int x in new[] { -90, 0, 70 })
            {
                foreach (int y in new[] { -60, 0, 50 })
                {
                    var a = r[i];
                    int Mover(int v, int borde, int cuanto) => v == borde ? v : v + cuanto;
                    var ahora = R(Mover(a.Left, 0, x), Mover(a.Top, 0, y), Mover(a.Right, 1920, -x), Mover(a.Bottom, 1032, -y));
                    var n = Estirar(r, i, ahora);
                    Assert.Equal(ahora, n[i]);
                    Assert.Equal(Rectangulos.Superficie(Area), n.Sum(Rectangulos.Superficie));
                    Assert.DoesNotContain(n.SelectMany((p, j) => n.Skip(j + 1).Select(q => Rectangle.Intersect(p, q))), Rectangulos.TieneSuperficie);
                }
            }
        }
    }
}
