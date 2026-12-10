using HyperWindows.Nucleo.Geometria;
using static HyperWindows.Nucleo.Geometria.Rectangulos;

namespace HyperWindows.Nucleo.Pruebas.Geometria;

public class EsquinasPruebas
{
    static readonly Rectangle Area = new(0, 0, 1920, 1032);

    [Fact]
    public void Cada_una_va_a_su_esquina_mas_cercana()
    {
        var v = new Dictionary<int, Rectangle>
        {
            [1] = new(1000, 600, 800, 400),
            [2] = new(10, 10, 500, 300),
            [3] = new(1500, 20, 300, 300),
            [4] = new(30, 700, 400, 300),
        };
        var r = Esquinas.Asignar(v, Area);
        Assert.Equal(Esquina.AbajoDer, r[1]);
        Assert.Equal(Esquina.ArribaIzq, r[2]);
        Assert.Equal(Esquina.ArribaDer, r[3]);
        Assert.Equal(Esquina.AbajoIzq, r[4]);
    }

    [Fact]
    public void Sin_amontonar_si_dos_quieren_la_misma()
    {
        var v = new Dictionary<int, Rectangle>
        {
            [1] = new(0, 0, 500, 300),
            [2] = new(20, 20, 500, 300),
            [3] = new(1500, 20, 300, 300),
            [4] = new(30, 700, 400, 300),
        };
        var r = Esquinas.Asignar(v, Area);
        Assert.Equal(4, r.Values.Distinct().Count());
    }

    [Fact]
    public void Con_mas_de_cuatro_caben_dos_por_esquina()
    {
        var v = Enumerable.Range(0, 6).ToDictionary(i => i, i => new Rectangle(10 + i, 10 + i, 200, 200));
        var r = Esquinas.Asignar(v, Area);
        Assert.Equal(6, r.Count);
        Assert.All(r.Values.GroupBy(x => x), g => Assert.True(g.Count() <= 2));
    }

    [Fact]
    public void Cuatro_ocupadas_con_una_en_cada_cuadrante() =>
        Assert.True(Esquinas.CuatroOcupadas(Esquinas.Todas.Select(e => Cuadrante(e, Area)), Area));

    [Fact]
    public void Cuatro_ocupadas_con_margen_de_48()
    {
        var l = Esquinas.Todas.Select(e => Cuadrante(e, Area)).ToList();
        l[0] = l[0] with { X = 48, Y = 48 };
        Assert.True(Esquinas.CuatroOcupadas(l, Area));
        l[0] = l[0] with { X = 49 };
        Assert.False(Esquinas.CuatroOcupadas(l, Area));
    }

    [Fact]
    public void Si_falta_una_esquina_no_estan_ocupadas()
    {
        var l = Esquinas.Todas.Take(3).Select(e => Cuadrante(e, Area));
        Assert.False(Esquinas.CuatroOcupadas(l, Area));
    }

    [Fact]
    public void Las_ventanas_casi_maximizadas_no_cuentan()
    {
        var grande = new Rectangle(0, 0, 1500, 1032);
        var l = Esquinas.Todas.Skip(1).Select(e => Cuadrante(e, Area)).Append(grande);
        Assert.False(Esquinas.CuatroOcupadas(l, Area));
        var justa = new Rectangle(0, 0, 1440, 774);
        Assert.True(Esquinas.CuatroOcupadas(Esquinas.Todas.Skip(1).Select(e => Cuadrante(e, Area)).Append(justa), Area));
    }

    [Theory]
    [InlineData(Esquina.ArribaIzq, 0, 0, true)]
    [InlineData(Esquina.ArribaDer, 1420, 0, true)]
    [InlineData(Esquina.AbajoDer, 1420, 732, true)]
    [InlineData(Esquina.AbajoIzq, 0, 732, true)]
    [InlineData(Esquina.AbajoIzq, 0, 0, false)]
    [InlineData(Esquina.ArribaIzq, -48, -48, true)]
    [InlineData(Esquina.ArribaIzq, 0, -49, false)]
    public void Pegada_a_una_esquina(Esquina e, int x, int y, bool esperado) =>
        Assert.Equal(esperado, Esquinas.Pegada(new Rectangle(x, y, 500, 300), e, Area));

    [Fact]
    public void Mas_cercana_a_un_punto() =>
        Assert.Equal(Esquina.AbajoDer, Esquinas.MasCercana(new Point(1900, 1000), e => Cuadrante(e, Area)));

    [Fact]
    public void Todas_en_orden() => Assert.Equal([Esquina.ArribaIzq, Esquina.ArribaDer, Esquina.AbajoDer, Esquina.AbajoIzq], Esquinas.Todas);
}
