using HyperWindows.Nucleo.Geometria;

namespace HyperWindows.Nucleo.Pruebas.Geometria;

public class EstiramientoPruebas
{
    static readonly Rectangle Area = new(0, 0, 1920, 1032);
    static readonly Rectangle C = new(480, 258, 960, 516);

    [Theory]
    [InlineData(Borde.Der, 150, 480, 258, 1590, 774)]
    [InlineData(Borde.Izq, -100, 380, 258, 1440, 774)]
    [InlineData(Borde.Arriba, -60, 480, 198, 1440, 774)]
    [InlineData(Borde.Abajo, 50, 480, 258, 1440, 824)]
    public void Mueve_solo_ese_borde(Borde b, int d, int l, int t, int r, int bt) =>
        Assert.Equal(Rectangle.FromLTRB(l, t, r, bt), Estiramiento.Estirar(C, Area, b, d));

    [Theory]
    [InlineData(Borde.Izq, -3000, 320)]
    [InlineData(Borde.Der, 3000, 1600)]
    [InlineData(Borde.Arriba, -3000, 140)]
    [InlineData(Borde.Abajo, 3000, 892)]
    public void No_deja_a_las_vecinas_sin_su_minimo(Borde b, int d, int borde)
    {
        var r = Estiramiento.Estirar(C, Area, b, d);
        int real = b switch { Borde.Izq => r.Left, Borde.Der => r.Right, Borde.Arriba => r.Top, _ => r.Bottom };
        Assert.Equal(borde, real);
    }

    [Theory]
    [InlineData(Borde.Izq, 3000)]
    [InlineData(Borde.Der, -3000)]
    [InlineData(Borde.Arriba, 3000)]
    [InlineData(Borde.Abajo, -3000)]
    public void La_central_no_baja_de_su_minimo(Borde b, int d)
    {
        var r = Estiramiento.Estirar(C, Area, b, d);
        Assert.True(r.Width >= Estiramiento.AnchoMinCentro && r.Height >= Estiramiento.AltoMinCentro);
        Assert.True(r.Width == Estiramiento.AnchoMinCentro || r.Height == Estiramiento.AltoMinCentro);
    }

    [Fact]
    public void Si_ya_estaba_fuera_de_los_limites_no_salta()
    {
        var pegada = new Rectangle(100, 258, 960, 516); // más a la izquierda de lo que se permite
        Assert.Equal(100, Estiramiento.Estirar(pegada, Area, Borde.Izq, 0).Left);
        Assert.Equal(100, Estiramiento.Estirar(pegada, Area, Borde.Izq, -50).Left);
        Assert.Equal(150, Estiramiento.Estirar(pegada, Area, Borde.Izq, 50).Left);
        var estrecha = new Rectangle(500, 300, 200, 100);
        Assert.Equal(200, Estiramiento.Estirar(estrecha, Area, Borde.Der, -50).Width);
        Assert.Equal(100, Estiramiento.Estirar(estrecha, Area, Borde.Abajo, -50).Height);
    }
}
