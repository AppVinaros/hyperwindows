using HyperWindows.Nucleo.Arranque;
using HyperWindows.Nucleo.Geometria;
using static HyperWindows.Nucleo.Geometria.Rectangulos;

namespace HyperWindows.Nucleo.Pruebas.Geometria;

/// <summary>Meter un grupo de HyperWindows en un grupo de Windows: qué se le pide y cómo se le pasa al proceso aparte.</summary>
public class AcopleWindowsPruebas
{
    static readonly Rectangle Area = new(0, 0, 1920, 1032);

    [Fact]
    public void Una_esquina_con_separacion_llega_a_los_bordes()
    {
        var marco = Rectangle.FromLTRB(0, 0, 956, 512); // cuadrante con 4 px de separación
        Assert.Equal(Rectangle.FromLTRB(0, 0, 956, 512), AcopleWindows.Zona(marco, Area));
        Assert.Equal(Rectangle.FromLTRB(0, 0, 956, 512), AcopleWindows.Zona(Rectangle.FromLTRB(6, 5, 956, 512), Area));
    }

    [Fact]
    public void Cada_cuadrante_toca_dos_bordes()
    {
        foreach (var e in Esquinas.Todas)
        {
            Assert.Equal(Cuadrante(e, Area), AcopleWindows.Zona(Cuadrante(e, Area), Area));
        }
    }

    [Fact]
    public void La_central_que_flota_en_medio_no_entra()
    {
        Assert.Null(AcopleWindows.Zona(new Rectangle(480, 258, 960, 516), Area));
        Assert.Null(AcopleWindows.Zona(Rectangle.FromLTRB(0, 300, 500, 600), Area)); // un solo borde
    }

    [Fact]
    public void La_central_de_columnas_si_entra()
    {
        var c = Rectangle.FromLTRB(600, 4, 1300, 1028);
        Assert.Equal(Rectangle.FromLTRB(600, 0, 1300, 1032), AcopleWindows.Zona(c, Area));
    }

    [Fact]
    public void Lejos_del_borde_no_se_estira()
    {
        int lejos = AcopleWindows.Tolerancia + 1;
        Assert.Null(AcopleWindows.Zona(Rectangle.FromLTRB(lejos, lejos, 900, 500), Area));
        Assert.Equal(Rectangle.FromLTRB(0, lejos, 900, 1032), AcopleWindows.Zona(Rectangle.FromLTRB(AcopleWindows.Tolerancia, lejos, 900, 1032), Area));
    }

    [Fact]
    public void Un_marco_vacio_no_entra() => Assert.Null(AcopleWindows.Zona(new Rectangle(0, 0, 0, 0), Area));

    [Fact]
    public void De_quita_las_que_no_tocan_dos_bordes_y_las_vacias()
    {
        var l = AcopleWindows.De([(1, Cuadrante(Esquina.ArribaIzq, Area)), (2, new Rectangle(480, 258, 960, 516)), (0, Cuadrante(Esquina.AbajoDer, Area))], Area);

        var a = Assert.Single(l);
        Assert.Equal(new Acople(1, Cuadrante(Esquina.ArribaIzq, Area), Cuadrante(Esquina.ArribaIzq, Area)), a);
    }

    [Fact]
    public void Los_argumentos_se_leen_igual_que_se_escriben()
    {
        var acoples = new[] { new Acople(0x1234, new Rectangle(0, 0, 960, 516), new Rectangle(0, 0, 956, 512)), new Acople(99, new Rectangle(-1920, 0, 960, 516), new Rectangle(-1916, 4, 956, 512)) };
        var args = AcopleWindows.Argumentos(Area, acoples);

        Assert.Equal("0,0,1920,1032", args[0]);
        Assert.Equal("4660,0,0,960,516,0,0,956,512", args[1]);
        var leido = AcopleWindows.Leer(args)!.Value;
        Assert.Equal(Area, leido.Area);
        Assert.Equal(acoples, leido.Acoples);
    }

    [Theory]
    [InlineData("0,0,1920,1032")]
    [InlineData("0,0,1920", "1,0,0,960,516,0,0,956,512")]
    [InlineData("0,0,0,1032", "1,0,0,960,516,0,0,956,512")]
    [InlineData("0,0,1920,1032", "1,0,0,960,516")]
    [InlineData("0,0,1920,1032", "x,0,0,960,516,0,0,956,512")]
    [InlineData("0,0,1920,1032", "1,0,0,960,516,0,0,956,y")]
    [InlineData("0,0,1920,1032", "1,0,0,0,516,0,0,956,512")]
    public void Lo_que_no_se_entiende_no_se_lee(params string[] args) => Assert.Null(AcopleWindows.Leer(args));

    [Fact]
    public void La_huella_no_depende_del_orden_y_cambia_con_el_sitio()
    {
        var a = new Acople(1, Cuadrante(Esquina.ArribaIzq, Area), Cuadrante(Esquina.ArribaIzq, Area));
        var b = new Acople(2, Cuadrante(Esquina.ArribaDer, Area), Cuadrante(Esquina.ArribaDer, Area));

        Assert.Equal(AcopleWindows.Huella(Area, [a, b]), AcopleWindows.Huella(Area, [b, a]));
        Assert.NotEqual(AcopleWindows.Huella(Area, [a, b]), AcopleWindows.Huella(Area, [a, b with { Exacto = new Rectangle(960, 0, 900, 516) }]));
    }

    [Fact]
    public void Sin_acoples_o_sin_argumentos_falla_al_momento()
    {
        Assert.Throws<ArgumentNullException>(() => AcopleWindows.Argumentos(Area, null!));
        Assert.Throws<ArgumentNullException>(() => AcopleWindows.Leer(null!));
    }

    [Fact]
    public void La_linea_de_ordenes_entiende_acoplar()
    {
        var o = Assert.IsType<OrdenAcoplar>(LineaDeOrdenes.Leer(["--acoplar", "0,0,1920,1032", "7,0,0,960,516,0,0,956,512"]));
        Assert.Equal(Area, o.Area);
        Assert.Equal(7, Assert.Single(o.Acoples).Ventana);
        Assert.IsType<OrdenAbrir>(LineaDeOrdenes.Leer(["--acoplar", "basura"]));
    }
}
