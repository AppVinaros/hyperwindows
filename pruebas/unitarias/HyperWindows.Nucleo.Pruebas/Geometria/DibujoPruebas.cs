using HyperWindows.Nucleo.Geometria;

namespace HyperWindows.Nucleo.Pruebas.Geometria;

public class DibujoPruebas
{
    static readonly Rectangle D = new(0, 0, 100, 60);

    [Fact]
    public void Modos_en_el_orden_del_panel() => Assert.Equal([Modo.EnL, Modo.Molinete, Modo.Columnas], DibujoDistribucion.Modos);

    [Theory]
    [InlineData(Modo.EnL, "En L")]
    [InlineData(Modo.Molinete, "Molinete")]
    [InlineData(Modo.Columnas, "Columnas")]
    public void Nombre_de_cada_modo(Modo m, string nombre) => Assert.Equal(nombre, DibujoDistribucion.Nombre(m));

    [Theory]
    [InlineData(null, "Centro")]
    [InlineData(Esquina.ArribaIzq, "Arriba izq.")]
    [InlineData(Esquina.ArribaDer, "Arriba der.")]
    [InlineData(Esquina.AbajoDer, "Abajo der.")]
    [InlineData(Esquina.AbajoIzq, "Abajo izq.")]
    public void Nombre_de_cada_hueco(Esquina? e, string nombre) => Assert.Equal(nombre, DibujoDistribucion.Nombre(e));

    [Fact]
    public void Centro_del_dibujo()
    {
        Assert.Equal(new Rectangle(30, 18, 40, 24), DibujoDistribucion.Centro(D, Modo.EnL));
        Assert.Equal(new Rectangle(30, 0, 40, 60), DibujoDistribucion.Centro(D, Modo.Columnas));
    }

    [Fact]
    public void Zonas_en_L_son_los_cuadrantes()
    {
        var z = DibujoDistribucion.Zonas(D, DibujoDistribucion.Centro(D, Modo.EnL), Modo.EnL);
        Assert.Equal(new ZonaDibujo(new Rectangle(50, 30, 50, 30), Esquina.AbajoDer), z[2]);
    }

    [Fact]
    public void Zonas_en_columnas_dos_a_cada_lado()
    {
        var c = DibujoDistribucion.Centro(D, Modo.Columnas);
        var z = DibujoDistribucion.Zonas(D, c, Modo.Columnas);
        Assert.Equal(new ZonaDibujo(Rectangle.FromLTRB(0, 0, 30, 30), Esquina.ArribaIzq), z[0]);
        Assert.Equal(new ZonaDibujo(Rectangle.FromLTRB(0, 30, 30, 60), Esquina.AbajoIzq), z[1]);
        Assert.Equal(new ZonaDibujo(Rectangle.FromLTRB(70, 0, 100, 30), Esquina.ArribaDer), z[2]);
        Assert.Equal(new ZonaDibujo(Rectangle.FromLTRB(70, 30, 100, 60), Esquina.AbajoDer), z[3]);
    }

    [Fact]
    public void Zonas_en_molinete_giran_alrededor_de_la_central()
    {
        var c = DibujoDistribucion.Centro(D, Modo.Molinete);
        var z = DibujoDistribucion.Zonas(D, c, Modo.Molinete);
        Assert.Equal(Rectangle.FromLTRB(0, 0, 70, 18), z[0].Zona);
        Assert.Equal(Rectangle.FromLTRB(70, 0, 100, 42), z[1].Zona);
        Assert.Equal(Rectangle.FromLTRB(30, 42, 100, 60), z[2].Zona);
        Assert.Equal(Rectangle.FromLTRB(0, 18, 30, 60), z[3].Zona);
    }

    [Theory]
    [InlineData(50, 30, null)]   // en la central
    [InlineData(50, 60, null)]   // en el rótulo de debajo
    [InlineData(5, 5, Esquina.ArribaIzq)]
    [InlineData(95, 5, Esquina.ArribaDer)]
    [InlineData(95, 55, Esquina.AbajoDer)]
    [InlineData(5, 55, Esquina.AbajoIzq)]
    public void Hueco_bajo_el_punto(int x, int y, Esquina? esperado) =>
        Assert.Equal(esperado, DibujoDistribucion.HuecoEn(new Point(x, y), D, Modo.EnL));
}
