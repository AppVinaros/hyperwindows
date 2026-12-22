using HyperWindows.Nucleo.Geometria;
using static HyperWindows.Nucleo.Geometria.Rectangulos;

namespace HyperWindows.Nucleo.Pruebas.Geometria;

public class DistribucionPruebas
{
    static readonly Rectangle Area = new(0, 0, 1920, 1032);
    static readonly Rectangle Habitual = CentroHabitual(Area);

    [Theory]
    [InlineData(-5, 0)]
    [InlineData(0, 0)]
    [InlineData(12, 12)]
    [InlineData(24, 24)]
    [InlineData(99, 24)]
    public void Separacion_se_limita(int pedida, int queda) => Assert.Equal(queda, new Distribucion { Separacion = pedida }.Separacion);

    [Fact]
    public void Separacion_de_serie_es_8() => Assert.Equal(8, new Distribucion().Separacion);

    [Fact]
    public void Hueco_es_la_central_con_la_separacion() =>
        Assert.Equal(new Rectangle(90, 90, 120, 120), new Distribucion { Separacion = 10 }.Hueco(new Rectangle(100, 100, 100, 100)));

    [Theory]
    [InlineData(1280, 752, true)]
    [InlineData(1281, 752, false)]
    [InlineData(1280, 753, false)]
    public void DejaSitio_deja_el_minimo_a_cada_lado(int w, int h, bool esperado) =>
        Assert.Equal(esperado, Distribucion.DejaSitio(new Rectangle(0, 0, w, h), Area));

    [Fact]
    public void EnL_cada_una_ocupa_su_esquina_hasta_el_medio_de_la_central()
    {
        var d = new Distribucion();
        Assert.Equal(Rectangle.FromLTRB(0, 0, 956, 512), d.Region(Esquina.ArribaIzq, Area, Habitual, Modo.EnL));
        Assert.Equal(Rectangle.FromLTRB(964, 0, 1920, 512), d.Region(Esquina.ArribaDer, Area, Habitual, Modo.EnL));
        Assert.Equal(Rectangle.FromLTRB(964, 520, 1920, 1032), d.Region(Esquina.AbajoDer, Area, Habitual, Modo.EnL));
        Assert.Equal(Rectangle.FromLTRB(0, 520, 956, 1032), d.Region(Esquina.AbajoIzq, Area, Habitual, Modo.EnL));
    }

    [Fact]
    public void EnL_sin_separacion_se_tocan()
    {
        var d = new Distribucion { Separacion = 0 };
        Assert.Equal(960, d.Region(Esquina.ArribaIzq, Area, Habitual, Modo.EnL).Right);
        Assert.Equal(960, d.Region(Esquina.ArribaDer, Area, Habitual, Modo.EnL).Left);
    }

    [Fact]
    public void Molinete_cada_brazo_llega_hasta_la_central()
    {
        var d = new Distribucion();
        Assert.Equal(Rectangle.FromLTRB(0, 0, 1440, 250), d.Region(Esquina.ArribaIzq, Area, Habitual, Modo.Molinete));
        Assert.Equal(Rectangle.FromLTRB(1448, 0, 1920, 774), d.Region(Esquina.ArribaDer, Area, Habitual, Modo.Molinete));
        Assert.Equal(Rectangle.FromLTRB(480, 782, 1920, 1032), d.Region(Esquina.AbajoDer, Area, Habitual, Modo.Molinete));
        Assert.Equal(Rectangle.FromLTRB(0, 258, 472, 1032), d.Region(Esquina.AbajoIzq, Area, Habitual, Modo.Molinete));
    }

    [Fact]
    public void Molinete_con_la_central_muy_grande_deja_el_minimo()
    {
        var grande = new Rectangle(100, 50, 1720, 932);
        var r = new Distribucion().Region(Esquina.AbajoIzq, Area, grande, Modo.Molinete);
        Assert.Equal(Rectangle.FromLTRB(0, Distribucion.AltoMin + 8, Distribucion.AnchoMin, 1032), r);
    }

    [Fact]
    public void Molinete_con_la_central_pegada_abajo_a_la_derecha_deja_el_minimo_a_las_de_ese_lado()
    {
        var pegada = Rectangle.FromLTRB(1300, 600, 1920, 1032);
        var d = new Distribucion();
        Assert.Equal(Rectangle.FromLTRB(0, 0, 1920 - Distribucion.AnchoMin - 8, 592), d.Region(Esquina.ArribaIzq, Area, pegada, Modo.Molinete));
        Assert.Equal(Rectangle.FromLTRB(1920 - Distribucion.AnchoMin, 0, 1920, 1032 - Distribucion.AltoMin - 8), d.Region(Esquina.ArribaDer, Area, pegada, Modo.Molinete));
        Assert.Equal(Rectangle.FromLTRB(1300, 1032 - Distribucion.AltoMin, 1920, 1032), d.Region(Esquina.AbajoDer, Area, pegada, Modo.Molinete));
    }

    [Fact]
    public void Columnas_con_la_central_pegada_a_la_derecha_deja_el_minimo_a_esa_columna()
    {
        var pegada = Rectangle.FromLTRB(1300, 200, 1920, 800);
        var d = new Distribucion();
        Assert.Equal(Rectangle.FromLTRB(1920 - Distribucion.AnchoMin, 0, 1920, 512), d.Region(Esquina.ArribaDer, Area, pegada, Modo.Columnas));
        Assert.Equal(Rectangle.FromLTRB(0, 520, 1292, 1032), d.Region(Esquina.AbajoIzq, Area, pegada, Modo.Columnas));
    }

    [Fact]
    public void Columnas_dos_a_cada_lado()
    {
        var d = new Distribucion();
        Assert.Equal(Rectangle.FromLTRB(0, 0, 472, 512), d.Region(Esquina.ArribaIzq, Area, Habitual, Modo.Columnas));
        Assert.Equal(Rectangle.FromLTRB(0, 520, 472, 1032), d.Region(Esquina.AbajoIzq, Area, Habitual, Modo.Columnas));
        Assert.Equal(Rectangle.FromLTRB(1448, 0, 1920, 512), d.Region(Esquina.ArribaDer, Area, Habitual, Modo.Columnas));
        Assert.Equal(Rectangle.FromLTRB(1448, 520, 1920, 1032), d.Region(Esquina.AbajoDer, Area, Habitual, Modo.Columnas));
    }

    [Fact]
    public void Columnas_con_la_central_ancha_dejan_el_minimo()
    {
        var ancha = new Rectangle(100, 0, 1720, 1032);
        var d = new Distribucion();
        Assert.Equal(Distribucion.AnchoMin, d.Region(Esquina.ArribaIzq, Area, ancha, Modo.Columnas).Width);
        Assert.Equal(Distribucion.AnchoMin, d.Region(Esquina.AbajoDer, Area, ancha, Modo.Columnas).Width);
    }

    [Fact]
    public void CabeEnL_con_la_central_en_el_centro_si_deja_sitio()
    {
        var d = new Distribucion();
        Assert.True(d.CabeEnL(Area, Habitual));
        Assert.False(d.CabeEnL(Area, new Rectangle(100, 100, 1720, 832)));
    }

    [Fact]
    public void Cruce_centrado_se_limita_para_dejar_el_minimo()
    {
        var c = new Distribucion().CalcularCruce(Area, Habitual);
        Assert.Equal(new Point(960, 516), c.Punto);
        Assert.Equal(1, c.Util);
    }

    [Fact]
    public void Fuera_del_centro_busca_un_reparto_en_el_que_todas_tengan_sitio()
    {
        var d = new Distribucion();
        var esquina = new Rectangle(0, 0, 960, 516);
        var cruce = d.CalcularCruce(Area, esquina);
        Assert.True(cruce.Util > 0);
        var hueco = d.Hueco(esquina);
        foreach (var e in Esquinas.Todas)
        {
            Assert.NotNull(MayorLibre(d.Region(e, Area, esquina, Modo.EnL), hueco, new Size(240, Distribucion.AltoMin)));
        }
    }

    [Fact]
    public void Si_tapa_casi_toda_la_pantalla_no_cabe_en_L()
    {
        var d = new Distribucion();
        var casi = new Rectangle(0, 0, 1900, 1000);
        Assert.False(d.CabeEnL(Area, casi));
        Assert.Equal(0, d.CalcularCruce(Area, casi).Util);
    }

    [Fact]
    public void El_cruce_se_recuerda_y_se_olvida_al_cambiar_la_separacion()
    {
        var d = new Distribucion();
        var esquina = new Rectangle(0, 0, 960, 516);
        var a = d.CalcularCruce(Area, esquina);
        Assert.Equal(a, d.CalcularCruce(Area, esquina));
        d.Separacion = 24;
        var b = d.CalcularCruce(Area, esquina);
        Assert.Equal(b, new Distribucion { Separacion = 24 }.CalcularCruce(Area, esquina));
        Assert.Equal(a, new Distribucion().CalcularCruce(Area, esquina));
    }

    [Fact]
    public void El_cruce_recordado_no_vale_para_otra_central()
    {
        var d = new Distribucion();
        var a = d.CalcularCruce(Area, new Rectangle(0, 0, 960, 516));
        var b = d.CalcularCruce(Area, new Rectangle(960, 516, 960, 516));
        Assert.NotEqual(a.Punto, b.Punto);
        var otraArea = new Rectangle(1920, 0, 1920, 1032);
        Assert.Equal(new Point(2880, 516), d.CalcularCruce(otraArea, CentroHabitual(otraArea)).Punto);
    }
}
