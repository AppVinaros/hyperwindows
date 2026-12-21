using HyperWindows.Nucleo.Geometria;
using static HyperWindows.Nucleo.Geometria.Rectangulos;

namespace HyperWindows.Nucleo.Pruebas.Geometria;

/// <summary>Las líneas entre vecinas que el usuario mueve con el tirador, y las barras que se pueden coger.</summary>
public class DivisionesPruebas
{
    static readonly Rectangle Area = new(0, 0, 1920, 1032);
    static readonly Rectangle Habitual = CentroHabitual(Area); // 480, 258, 960 × 516
    static readonly Rectangle Columna = Centro(Area, Habitual, Modo.Columnas); // todo el alto

    [Fact]
    public void Sin_divisiones_la_L_se_junta_bajo_el_medio_de_la_central()
    {
        var d = new Distribucion();
        Assert.Equal(new Point(960, 516), d.PuntoCruce(Area, Habitual, default));
        Assert.Equal(d.Region(Esquina.ArribaIzq, Area, Habitual, Modo.EnL), d.Region(Esquina.ArribaIzq, Area, Habitual, Modo.EnL, default));
    }

    [Fact]
    public void En_L_la_linea_vertical_se_mueve_en_proporcion_a_la_central()
    {
        var d = new Distribucion();
        var div = new Divisiones(0.25, null, null, null);
        Assert.Equal(new Point(720, 516), d.PuntoCruce(Area, Habitual, div));
        Assert.Equal(Rectangle.FromLTRB(0, 0, 716, 512), d.Region(Esquina.ArribaIzq, Area, Habitual, Modo.EnL, div));
        Assert.Equal(Rectangle.FromLTRB(724, 520, 1920, 1032), d.Region(Esquina.AbajoDer, Area, Habitual, Modo.EnL, div));
    }

    [Fact]
    public void En_L_la_linea_horizontal_se_mueve_en_proporcion_a_la_central()
    {
        var div = new Divisiones(null, 0.75, null, null);
        Assert.Equal(new Point(960, 645), new Distribucion().PuntoCruce(Area, Habitual, div));
    }

    [Fact]
    public void En_L_la_proporcion_sigue_a_la_central_si_se_mueve()
    {
        var div = new Divisiones(0.25, 0.5, null, null);
        var movida = Habitual with { X = 380 };
        Assert.Equal(new Point(620, 516), new Distribucion().PuntoCruce(Area, movida, div));
    }

    [Fact]
    public void En_L_ninguna_se_queda_por_debajo_del_minimo()
    {
        var pegada = new Rectangle(100, 100, 960, 516);
        var p = new Distribucion().PuntoCruce(Area, pegada, new Divisiones(0, 0, null, null));
        Assert.Equal(new Point(Distribucion.AnchoMin, Distribucion.AltoMin), p);
    }

    [Fact]
    public void En_columnas_cada_columna_se_parte_por_su_sitio()
    {
        var d = new Distribucion();
        var div = new Divisiones(null, null, 0.25, null);
        Assert.Equal(Rectangle.FromLTRB(0, 0, 480, 258), d.Region(Esquina.ArribaIzq, Area, Columna, Modo.Columnas, div));
        Assert.Equal(Rectangle.FromLTRB(0, 258, 480, 1032), d.Region(Esquina.AbajoIzq, Area, Columna, Modo.Columnas, div));
        Assert.Equal(Rectangle.FromLTRB(1440, 0, 1920, 516), d.Region(Esquina.ArribaDer, Area, Columna, Modo.Columnas, div));
    }

    [Theory]
    [InlineData(null, 516)]
    [InlineData(0.5, 516)]
    [InlineData(0.01, Distribucion.AltoMin)]
    [InlineData(0.99, 1032 - Distribucion.AltoMin)]
    public void En_columnas_la_particion_deja_el_minimo_a_las_dos(double? fraccion, int y)
    {
        Assert.Equal(y, Distribucion.Particion(Area, fraccion));
    }

    [Fact]
    public void El_molinete_no_tiene_divisiones_propias()
    {
        var d = new Distribucion();
        var div = new Divisiones(0.1, 0.1, 0.1, 0.1);
        foreach (var e in Esquinas.Todas)
        {
            Assert.Equal(d.Region(e, Area, Habitual, Modo.Molinete), d.Region(e, Area, Habitual, Modo.Molinete, div));
        }
    }

    [Fact]
    public void Llevar_una_linea_guarda_su_proporcion_y_quitarla_la_devuelve()
    {
        var div = default(Divisiones)
            .Con(Divisor.CruceX, 720, Area, Habitual)
            .Con(Divisor.CruceY, 258, Area, Habitual)
            .Con(Divisor.MedioIzq, 258, Area, Habitual)
            .Con(Divisor.MedioDer, 5000, Area, Habitual);
        Assert.Equal(new Divisiones(0.25, 0, 0.25, 1), div);
        Assert.Equal(new Divisiones(null, 0, 0.25, 1), div.Sin(Divisor.CruceX));
        Assert.Equal(new Divisiones(0.25, null, 0.25, 1), div.Sin(Divisor.CruceY));
        Assert.Equal(new Divisiones(0.25, 0, null, 1), div.Sin(Divisor.MedioIzq));
        Assert.Equal(new Divisiones(0.25, 0, 0.25, null), div.Sin(Divisor.MedioDer));
        Assert.Equal(0.5, default(Divisiones).Con(Divisor.CruceX, 10, Area, Rectangle.Empty).CruceX);
    }

    [Fact]
    public void En_L_hay_cuatro_bordes_y_la_cruz_a_los_dos_lados_de_la_central()
    {
        var b = Barras.De(new Distribucion(), Area, Habitual, Modo.EnL, default);
        Assert.Equal(8, b.Count);
        Assert.Equal([Borde.Izq, Borde.Der, Borde.Arriba, Borde.Abajo], b.Take(4).Select(x => x.Borde!.Value));
        Assert.Equal([Rectangle.FromLTRB(960, 0, 960, 250), Rectangle.FromLTRB(960, 782, 960, 1032)], b.Where(x => x.Divisor == Divisor.CruceX).Select(x => x.Linea));
        Assert.Equal([Rectangle.FromLTRB(0, 516, 472, 516), Rectangle.FromLTRB(1448, 516, 1920, 516)], b.Where(x => x.Divisor == Divisor.CruceY).Select(x => x.Linea));
        Assert.All(b.Where(x => x.Divisor == Divisor.CruceX), x => Assert.True(x.Vertical));
    }

    [Fact]
    public void En_L_si_la_cruz_no_pasa_bajo_la_central_la_linea_va_entera()
    {
        var estrecha = new Rectangle(0, 258, 300, 516);
        var b = Barras.De(new Distribucion(), Area, estrecha, Modo.EnL, new Divisiones(0.5, null, null, null));
        Assert.Equal([Rectangle.FromLTRB(Distribucion.AnchoMin, 0, Distribucion.AnchoMin, 1032)], b.Where(x => x.Divisor == Divisor.CruceX).Select(x => x.Linea));
    }

    [Fact]
    public void En_molinete_los_bordes_siguen_hasta_la_pantalla()
    {
        var b = Barras.De(new Distribucion(), Area, Habitual, Modo.Molinete, default);
        Assert.Equal(
            [Rectangle.FromLTRB(480, 258, 480, 1032), Rectangle.FromLTRB(1440, 0, 1440, 774), Rectangle.FromLTRB(0, 258, 1440, 258), Rectangle.FromLTRB(480, 774, 1920, 774)],
            b.Select(x => x.Linea));
        Assert.All(b, x => Assert.Null(x.Divisor));
    }

    [Fact]
    public void En_columnas_hay_dos_bordes_enteros_y_una_linea_en_cada_columna()
    {
        var b = Barras.De(new Distribucion(), Area, Columna, Modo.Columnas, new Divisiones(null, null, 0.25, null));
        Assert.Equal([Rectangle.FromLTRB(480, 0, 480, 1032), Rectangle.FromLTRB(1440, 0, 1440, 1032)], b.Where(x => x.Borde != null).Select(x => x.Linea));
        Assert.Equal(Rectangle.FromLTRB(0, 258, 472, 258), b.Single(x => x.Divisor == Divisor.MedioIzq).Linea);
        Assert.Equal(Rectangle.FromLTRB(1448, 516, 1920, 516), b.Single(x => x.Divisor == Divisor.MedioDer).Linea);
    }

    [Fact]
    public void Un_tramo_demasiado_corto_no_se_ofrece()
    {
        var pegada = new Rectangle(0, 0, 960, 1032);
        var b = Barras.De(new Distribucion(), Area, pegada, Modo.Columnas, default);
        Assert.DoesNotContain(b, x => x.Divisor == Divisor.MedioIzq);
        Assert.Contains(b, x => x.Divisor == Divisor.MedioDer);
    }

    [Theory]
    [InlineData(962, 100, null, Divisor.CruceX)]
    [InlineData(236, 514, null, Divisor.CruceY)]
    [InlineData(484, 450, Borde.Izq, null)]
    [InlineData(1000, 772, Borde.Abajo, null)]
    public void Encuentra_la_barra_junto_al_raton(int x, int y, Borde? borde, Divisor? divisor)
    {
        var b = Barras.Bajo(Barras.De(new Distribucion(), Area, Habitual, Modo.EnL, default), new Point(x, y), Habitual, 6, 18);
        Assert.NotNull(b);
        Assert.Equal(borde, b.Borde);
        Assert.Equal(divisor, b.Divisor);
    }

    [Theory]
    [InlineData(482, 260)]   // esquina de la central: Windows ya estira en diagonal
    [InlineData(960, 10)]    // punta de la línea
    [InlineData(970, 100)]   // demasiado lejos
    [InlineData(700, 700)]   // dentro de la central
    [InlineData(484, 400)]   // fuera del asa: ahí se estira solo esa ventana
    [InlineData(100, 514)]
    public void Fuera_del_alcance_o_en_las_puntas_no_hay_barra(int x, int y)
    {
        Assert.Null(Barras.Bajo(Barras.De(new Distribucion(), Area, Habitual, Modo.EnL, default), new Point(x, y), Habitual, 6, 18));
    }

    [Fact]
    public void En_columnas_casi_todo_el_borde_queda_libre_para_estirar_una_sola()
    {
        var tres = new HashSet<Esquina> { Esquina.ArribaIzq, Esquina.AbajoIzq, Esquina.ArribaDer };
        var barras = Barras.De(new Distribucion(), Area, Columna, Modo.Columnas, default, tres);
        var con = Enumerable.Range(0, Area.Height).Where(y => Barras.Bajo(barras, new Point(480, y), Columna, 6, 18) != null).ToList();
        Assert.Equal(Barras.Asa - 1, con.Count);
        Assert.Equal(516, (con[0] + con[^1]) / 2);
    }

    [Fact]
    public void El_asa_de_una_linea_corta_deja_libres_las_puntas()
    {
        Assert.Equal(Rectangle.FromLTRB(10, 18, 10, 82), Barras.AsaDe(new Barra(Rectangle.FromLTRB(10, 0, 10, 100), Borde.Izq, null), 18));
        Assert.Equal(Rectangle.FromLTRB(420, 5, 580, 5), Barras.AsaDe(new Barra(Rectangle.FromLTRB(0, 5, 1000, 5), Borde.Arriba, null), 18));
    }

    [Fact]
    public void Tras_moverse_sigue_la_misma_linea_en_el_tramo_mas_cercano()
    {
        var barras = Barras.De(new Distribucion(), Area, Habitual, Modo.EnL, default);
        var arriba = barras.First(x => x.Divisor == Divisor.CruceX);
        Assert.Equal(Rectangle.FromLTRB(960, 782, 960, 1032), Barras.Misma(barras, arriba, new Point(960, 900))!.Linea);
        Assert.Equal(arriba, Barras.Misma(barras, arriba, new Point(960, 100)));
        var izq = barras.First(x => x.Divisor == Divisor.CruceY);
        Assert.Equal(Rectangle.FromLTRB(1448, 516, 1920, 516), Barras.Misma(barras, izq, new Point(1800, 516))!.Linea);
        Assert.Null(Barras.Misma(barras.Where(x => x.Borde != null), izq, Point.Empty));
    }

    [Fact]
    public void Una_barra_sabe_su_orientacion_largo_y_posicion()
    {
        var v = new Barra(Rectangle.FromLTRB(10, 0, 10, 300), Borde.Izq, null);
        var h = new Barra(Rectangle.FromLTRB(0, 20, 500, 20), null, Divisor.CruceY);
        Assert.True(v.Vertical);
        Assert.Equal((300, 10), (v.Largo, v.Posicion));
        Assert.False(h.Vertical);
        Assert.Equal((500, 20), (h.Largo, h.Posicion));
    }
}
