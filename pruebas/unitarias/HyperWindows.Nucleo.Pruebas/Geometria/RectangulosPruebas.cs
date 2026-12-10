using HyperWindows.Nucleo.Geometria;
using static HyperWindows.Nucleo.Geometria.Rectangulos;

namespace HyperWindows.Nucleo.Pruebas.Geometria;

public class RectangulosPruebas
{
    static readonly Rectangle Area = new(0, 0, 1920, 1032);

    [Fact]
    public void Medio_es_el_centro_redondeando_hacia_abajo() => Assert.Equal(new Point(15, 27), Medio(new Rectangle(10, 20, 11, 15)));

    [Fact]
    public void Distancia_es_al_cuadrado_y_no_desborda()
    {
        Assert.Equal(25, Distancia(new Point(0, 0), new Point(3, 4)));
        Assert.Equal(2L * 100_000 * 100_000, Distancia(new Point(-50_000, -50_000), new Point(50_000, 50_000)));
    }

    [Theory]
    [InlineData(5, 5, 0)]     // dentro
    [InlineData(10, 5, 1)]    // justo a la derecha del borde
    [InlineData(-3, 5, 9)]    // a la izquierda
    [InlineData(5, 14, 25)]   // por debajo
    public void Hasta_mide_hasta_el_borde(int x, int y, long esperado) =>
        Assert.Equal(esperado, Hasta(new Point(x, y), new Rectangle(0, 0, 10, 10)));

    [Fact]
    public void Superficie_no_desborda() => Assert.Equal(3_000_000_000L, Superficie(new Rectangle(0, 0, 60_000, 50_000)));

    [Theory]
    [InlineData(0, 0, false)]
    [InlineData(1, 0, false)]
    [InlineData(0, 1, false)]
    [InlineData(1, 1, true)]
    [InlineData(-1, 5, false)]
    public void TieneSuperficie_solo_con_ancho_y_alto(int w, int h, bool esperado) => Assert.Equal(esperado, TieneSuperficie(new Rectangle(3, 3, w, h)));

    [Theory]
    [InlineData(Esquina.ArribaIzq, 0, 0)]
    [InlineData(Esquina.ArribaDer, 960, 0)]
    [InlineData(Esquina.AbajoDer, 960, 516)]
    [InlineData(Esquina.AbajoIzq, 0, 516)]
    public void Cuadrante_de_cada_esquina(Esquina e, int x, int y) => Assert.Equal(new Rectangle(x, y, 960, 516), Cuadrante(e, Area));

    [Fact]
    public void Cuadrante_respeta_el_origen_del_monitor() =>
        Assert.Equal(new Rectangle(2880, 516, 960, 516), Cuadrante(Esquina.AbajoDer, new Rectangle(1920, 0, 1920, 1032)));

    [Theory]
    [InlineData(Esquina.ArribaIzq, false, false)]
    [InlineData(Esquina.ArribaDer, true, false)]
    [InlineData(Esquina.AbajoDer, true, true)]
    [InlineData(Esquina.AbajoIzq, false, true)]
    public void Lado_de_cada_esquina(Esquina e, bool derecha, bool abajo)
    {
        Assert.Equal(derecha, EsDerecha(e));
        Assert.Equal(abajo, EsAbajo(e));
    }

    [Fact]
    public void Trozo_reparte_por_el_lado_largo()
    {
        var ancho = new Rectangle(0, 0, 900, 300);
        Assert.Equal(new Rectangle(0, 0, 300, 300), Trozo(ancho, 0, 3));
        Assert.Equal(new Rectangle(600, 0, 300, 300), Trozo(ancho, 2, 3));
        var alto = new Rectangle(10, 0, 300, 900);
        Assert.Equal(new Rectangle(10, 300, 300, 300), Trozo(alto, 1, 3));
    }

    [Fact]
    public void Trozo_con_lados_iguales_reparte_a_lo_ancho() =>
        Assert.Equal(new Rectangle(0, 0, 50, 100), Trozo(new Rectangle(0, 0, 100, 100), 0, 2));

    [Fact]
    public void Trozos_sin_hueco_devuelve_la_ventana_entera()
    {
        var r = new Rectangle(0, 0, 100, 100);
        Assert.Equal([r], Trozos(r, new Rectangle(200, 200, 10, 10)));
        Assert.Equal([r], Trozos(r, new Rectangle(100, 0, 10, 10))); // solo se tocan
    }

    [Fact]
    public void Trozos_con_mordisco_en_la_esquina_da_dos_partes()
    {
        var t = Trozos(new Rectangle(0, 0, 100, 100), new Rectangle(60, 60, 100, 100));
        Assert.Equal([new Rectangle(0, 0, 100, 60), new Rectangle(0, 60, 60, 40)], t);
    }

    [Fact]
    public void Trozos_con_hueco_dentro_da_cuatro_partes_que_cubren_todo()
    {
        var r = new Rectangle(0, 0, 100, 100);
        var t = Trozos(r, new Rectangle(40, 40, 20, 20));
        Assert.Equal(4, t.Count);
        Assert.Equal((100 * 100) - (20 * 20), t.Sum(Superficie));
    }

    [Fact]
    public void MayorLibre_elige_el_lado_mas_grande_que_llega_al_minimo()
    {
        var r = new Rectangle(0, 0, 1000, 500);
        var hueco = new Rectangle(700, 300, 500, 500);
        Assert.Equal(Rectangle.FromLTRB(0, 0, 700, 500), MayorLibre(r, hueco, new Size(100, 100)));
        Assert.Equal(Rectangle.FromLTRB(0, 0, 1000, 300), MayorLibre(r, hueco, new Size(800, 100)));
        Assert.Null(MayorLibre(r, hueco, new Size(1100, 100)));
    }

    [Fact]
    public void MayorLibre_sin_hueco_devuelve_la_ventana_si_llega()
    {
        var r = new Rectangle(0, 0, 300, 300);
        Assert.Equal(r, MayorLibre(r, new Rectangle(500, 500, 10, 10), new Size(300, 300)));
        Assert.Null(MayorLibre(r, new Rectangle(500, 500, 10, 10), new Size(301, 300)));
    }

    [Fact]
    public void MayorLibre_con_empate_se_queda_con_el_primero()
    {
        var r = new Rectangle(0, 0, 100, 100);
        Assert.Equal(new Rectangle(0, 0, 40, 100), MayorLibre(r, new Rectangle(40, 0, 20, 100), new Size(1, 1)));
    }

    [Theory]
    [InlineData(960, 516, true)]
    [InlineData(960 + 384, 516, true)]
    [InlineData(960 + 385, 516, false)]
    [InlineData(960, 516 - 206, true)]
    [InlineData(960, 516 - 207, false)]
    public void EnZonaCentral_un_quinto_a_cada_lado(int x, int y, bool esperado) =>
        Assert.Equal(esperado, EnZonaCentral(new Rectangle(x - 100, y - 100, 200, 200), Area));

    [Fact]
    public void CentroHabitual_es_la_mitad_centrada() => Assert.Equal(new Rectangle(480, 258, 960, 516), CentroHabitual(Area));

    [Fact]
    public void Centro_en_columnas_ocupa_todo_el_alto()
    {
        var libre = new Rectangle(500, 300, 800, 400);
        Assert.Equal(new Rectangle(500, 0, 800, 1032), Centro(Area, libre, Modo.Columnas));
        Assert.Equal(libre, Centro(Area, libre, Modo.EnL));
        Assert.Equal(libre, Centro(Area, libre, Modo.Molinete));
    }
}
