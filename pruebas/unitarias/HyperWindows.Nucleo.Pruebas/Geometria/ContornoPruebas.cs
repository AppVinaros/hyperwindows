using HyperWindows.Nucleo.Geometria;

namespace HyperWindows.Nucleo.Pruebas.Geometria;

public class ContornoPruebas
{
    static readonly Rectangle R = new(0, 0, 100, 100);

    static Point[] P(params int[] xy) => [.. Enumerable.Range(0, xy.Length / 2).Select(i => new Point(xy[2 * i], xy[(2 * i) + 1]))];

    public static TheoryData<string, Rectangle, Point[]> Casos => new()
    {
        { "sin tocar", new Rectangle(200, 200, 10, 10), P(0, 0, 100, 0, 100, 100, 0, 100) },
        { "dentro", new Rectangle(40, 40, 20, 20), P(0, 0, 100, 0, 100, 100, 0, 100) },
        { "abajo a la derecha", new Rectangle(60, 60, 100, 100), P(0, 0, 100, 0, 100, 60, 60, 60, 60, 100, 0, 100) },
        { "abajo a la izquierda", new Rectangle(-50, 60, 100, 100), P(0, 0, 100, 0, 100, 100, 50, 100, 50, 60, 0, 60) },
        { "arriba a la izquierda", new Rectangle(-50, -50, 100, 100), P(50, 0, 100, 0, 100, 100, 0, 100, 0, 50, 50, 50) },
        { "arriba a la derecha", new Rectangle(60, -50, 100, 100), P(0, 0, 60, 0, 60, 50, 100, 50, 100, 100, 0, 100) },
        { "todo el lado derecho", new Rectangle(70, -10, 100, 200), P(0, 0, 70, 0, 70, 100, 0, 100) },
        { "todo el lado izquierdo", new Rectangle(-70, -10, 100, 200), P(30, 0, 100, 0, 100, 100, 30, 100) },
        { "todo abajo", new Rectangle(-10, 80, 200, 100), P(0, 0, 100, 0, 100, 80, 0, 80) },
        { "todo arriba", new Rectangle(-10, -80, 200, 100), P(0, 20, 100, 20, 100, 100, 0, 100) },
        { "mordisco abajo", new Rectangle(40, 70, 20, 100), P(0, 0, 100, 0, 100, 100, 60, 100, 60, 70, 40, 70, 40, 100, 0, 100) },
        { "mordisco arriba", new Rectangle(40, -10, 20, 40), P(0, 0, 40, 0, 40, 30, 60, 30, 60, 0, 100, 0, 100, 100, 0, 100) },
        { "mordisco derecha", new Rectangle(70, 40, 100, 20), P(0, 0, 100, 0, 100, 40, 70, 40, 70, 60, 100, 60, 100, 100, 0, 100) },
        { "mordisco izquierda", new Rectangle(-10, 40, 40, 20), P(0, 0, 100, 0, 100, 100, 0, 100, 0, 60, 30, 60, 30, 40, 0, 40) },
        { "franja de lado a lado", new Rectangle(-10, 40, 200, 20), P(0, 0, 100, 0, 100, 40, 0, 40, 0, 60, 100, 60, 100, 100, 0, 100) },
        { "franja de arriba abajo", new Rectangle(40, -10, 20, 200), P(0, 0, 100, 0, 100, 100, 60, 100, 60, 0, 40, 0, 40, 100, 0, 100) },
        { "la tapa entera", new Rectangle(-10, -10, 200, 200), P(0, 0, 0, 0, 0, 100, 0, 100) },
    };

    [Theory]
    [MemberData(nameof(Casos))]
    public void Vertices_segun_los_lados_que_toca(string caso, Rectangle hueco, Point[] esperado) =>
        Assert.True(esperado.SequenceEqual(ContornoEnL.Vertices(R, hueco)), caso + ": " + string.Join(" ", ContornoEnL.Vertices(R, hueco)));

    [Fact]
    public void Redondear_una_curva_por_vertice_con_el_radio()
    {
        var c = ContornoEnL.Redondear(P(0, 0, 100, 0, 100, 100, 0, 100), 0);
        Assert.Equal(4, c.Count);
        Assert.Equal(new PointF(0, 8), c[0].Desde);
        Assert.Equal(new PointF(8, 0), c[0].Hasta);
        Assert.Equal(new PointF(0, 8 - (8 * .5523f)), c[0].Control1);
        Assert.Equal(new PointF(8 - (8 * .5523f), 0), c[0].Control2);
        Assert.Equal(new PointF(92, 0), c[1].Desde);
    }

    [Fact]
    public void Redondear_hacia_dentro_mete_cada_vertice()
    {
        var c = ContornoEnL.Redondear(P(0, 0, 100, 0, 100, 100, 0, 100), 1);
        Assert.Equal(new PointF(1, 9), c[0].Desde);
        Assert.Equal(new PointF(9, 1), c[0].Hasta);
        Assert.Equal(new PointF(99, 91), c[2].Desde);
    }

    [Fact]
    public void Redondear_lados_cortos_con_menos_radio()
    {
        var c = ContornoEnL.Redondear(P(0, 0, 6, 0, 6, 6, 0, 6), 0);
        Assert.Equal(new PointF(0, 3), c[0].Desde);
        Assert.Equal(new PointF(3, 0), c[0].Hasta);
    }

    [Fact]
    public void Redondear_puntos_repetidos_no_divide_por_cero()
    {
        var c = ContornoEnL.Redondear(P(5, 5, 5, 5, 5, 5), 0);
        Assert.All(c, x => Assert.Equal(new PointF(5, 5), x.Desde));
    }
}
