using HyperWindows.Nucleo.Geometria;
using HyperWindows.Nucleo.Pruebas.Falsos;

namespace HyperWindows.Nucleo.Pruebas.Grupos;

/// <summary>Una aplicación que no admite ser tan pequeña como su sitio (Windows Terminal: 466 píxeles) no acaba tapada.</summary>
public sealed class MinimosPruebas
{
    static readonly Size Terminal = new(466, 96);

    static Rectangle R(int x1, int y1, int x2, int y2) => Rectangle.FromLTRB(x1, y1, x2, y2);

    static void SinSolapes(Banco b)
    {
        List<Rectangle> r = [.. b.Sesion!.Miembros.Select(m => b.E[m.Ventana].Marco), b.E[b.Sesion.Centro].Marco];
        Assert.DoesNotContain(r.SelectMany((p, i) => r.Skip(i + 1).Select(q => Rectangle.Intersect(p, q))), Rectangulos.TieneSuperficie);
    }

    [Theory]
    [InlineData(-43, 474, 1397)]
    [InlineData(-200, 474, 1240)]
    [InlineData(43, 523, 1446)]
    [InlineData(200, 680, 1446)]
    public void Al_mover_la_central_no_tapa_a_las_que_no_pueden_encoger(int cuanto, int izq, int der)
    {
        using var b = new Banco(Modo.Columnas);
        var (c, esq) = b.Grupo((_, v) => v.Minimo = Terminal);
        b.Arrastrar(c, R(480 + cuanto, 0, 1440 + cuanto, 1032));
        Assert.Equal(R(izq, 0, der, 1032), b.E[c].Marco);
        Assert.Equal((izq - 8, der + 8), (b.E[esq[0]].Marco.Right, b.E[esq[1]].Marco.Left));
        SinSolapes(b);

        int movimientos = b.E.Movimientos.Count;
        b.Motor.Refrescar(); // y ahí se queda
        b.Esperar();
        Assert.Equal(R(izq, 0, der, 1032), b.E[c].Marco);
        Assert.InRange(b.E.Movimientos.Count - movimientos, 0, 5);
    }

    [Theory]
    [InlineData(Modo.Columnas)]
    [InlineData(Modo.Filas)]
    [InlineData(Modo.Molinete)]
    public void Con_la_barra_tampoco(Modo modo)
    {
        using var b = new Banco(modo);
        var (c, _) = b.Grupo((_, v) => v.Minimo = new Size(466, 300));
        foreach (var borde in Enum.GetValues<Borde>())
        {
            b.Acciones.EmpezarEstirar(c);
            b.Acciones.Estirar(c, b.E[c].Marco, borde, borde is Borde.Izq or Borde.Arriba ? -400 : 400);
            b.Acciones.TerminarEstirar(c);
            b.Esperar();
            SinSolapes(b);
        }
    }

    [Theory]
    [InlineData(Modo.Columnas)]
    [InlineData(Modo.Filas)]
    [InlineData(Modo.Molinete)]
    public void Al_formar_el_grupo_se_le_hace_sitio_a_la_que_necesita_mas(Modo modo)
    {
        using var b = new Banco(modo);
        var (_, esq) = b.Grupo((i, v) => v.Minimo = i == 0 ? new Size(1100, 560) : v.Minimo);
        Assert.True(b.E[esq[0]].Marco is { Width: >= 1100, Height: >= 560 });
        SinSolapes(b);
    }

    [Fact]
    public void Al_estirar_una_hasta_el_tope_de_la_otra_el_borde_se_para()
    {
        using var b = new Banco(Modo.Columnas);
        var (c, esq) = b.Grupo((_, v) => v.Minimo = Terminal);
        b.Arrastrar(c, R(200, 0, 1440, 1032));
        Assert.Equal(R(474, 0, 1440, 1032), b.E[c].Marco);
        Assert.Equal(466, b.E[esq[0]].Marco.Width);
        SinSolapes(b);
    }

    [Fact]
    public void Sin_sitio_para_todas_no_falla()
    {
        using var b = new Banco(Modo.Columnas);
        var (_, esq) = b.Grupo((_, v) => v.Minimo = new Size(900, 600));
        Assert.All(esq, h => Assert.True(b.E[h].Marco.Width >= 900));
        Assert.NotNull(b.Sesion);
    }
}
