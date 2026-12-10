using HyperWindows.Nucleo.Configuracion;

namespace HyperWindows.Nucleo.Pruebas.Configuracion;

/// <summary>Colores propios de las líneas y la separación, y cómo se dibuja el contorno.</summary>
public class ColoresPruebas
{
    [Theory]
    [InlineData("#ff8a1f", "#FF8A1F")]
    [InlineData("FF8A1F", "#FF8A1F")]
    [InlineData("  #0a0  ", "#00AA00")]
    [InlineData("#12345", null)]
    [InlineData("#GGGGGG", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    public void Normaliza_los_colores(string? texto, string? esperado) => Assert.Equal(esperado, ColorHex.Normalizar(texto));

    [Fact]
    public void Componentes_y_texto_van_y_vuelven()
    {
        Assert.Equal((255, 138, 31), ColorHex.Componentes("#FF8A1F"));
        Assert.Equal("#FF8A1F", ColorHex.Texto(255, 138, 31));
        Assert.Throws<ArgumentNullException>(() => ColorHex.Componentes(null!));
    }

    [Fact]
    public void De_serie_no_hay_colores_propios()
    {
        var a = new Ajustes();
        Assert.Equal(Ajustes.ColorContornoDeSerie, a.ColorContorno);
        Assert.Equal(Trazo.Liso, a.Trazo);
        Assert.Null(a.ColorSeparacion);
        Assert.Null(a.ColorBarra);
    }

    [Fact]
    public void Un_color_que_no_lo_es_deja_el_de_serie()
    {
        var a = new Ajustes { ColorContorno = "rojo", ColorSeparacion = "azul", ColorBarra = "#00f" };
        Assert.Equal(Ajustes.ColorContornoDeSerie, a.ColorContorno);
        Assert.Null(a.ColorSeparacion);
        Assert.Equal("#0000FF", a.ColorBarra);
    }

    [Fact]
    public void MismoAspecto_mira_todo_lo_que_se_dibuja()
    {
        var a = new Ajustes();
        Assert.True(a.MismoAspecto(a with { Modo = Nucleo.Geometria.Modo.Columnas }));
        Assert.False(a.MismoAspecto(a with { Separacion = 2 }));
        Assert.False(a.MismoAspecto(a with { Contorno = Contorno.Propio }));
        Assert.False(a.MismoAspecto(a with { ColorContorno = "#010203" }));
        Assert.False(a.MismoAspecto(a with { Trazo = Trazo.Puntos }));
        Assert.False(a.MismoAspecto(a with { ColorSeparacion = "#010203" }));
        Assert.False(a.MismoAspecto(a with { ColorBarra = "#010203" }));
        Assert.Throws<ArgumentNullException>(() => a.MismoAspecto(null!));
    }

    [Fact]
    public void Se_guardan_y_se_leen()
    {
        var archivos = new ArchivosEnMemoria();
        var almacen = new AlmacenAjustes(archivos, "ajustes.json", new TeclasDePrueba());
        var a = new Ajustes { Contorno = Contorno.Propio, ColorContorno = "#123456", Trazo = Trazo.Degradado, ColorSeparacion = "#000000", ColorBarra = "#FFFFFF" };
        Assert.True(almacen.Guardar(a));
        Assert.Contains("\"Trazo\": \"Degradado\"", archivos.Contenido["ajustes.json"], StringComparison.Ordinal);
        var b = almacen.Leer();
        Assert.True(a.MismoAspecto(b));
    }
}
