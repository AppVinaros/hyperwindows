using HyperWindows.Nucleo.Juego;

namespace HyperWindows.Nucleo.Pruebas.Juego;

/// <summary>El juego oculto: cerrar las ventanas que suben antes de que lleguen arriba.</summary>
public class CierraVentanasPruebas
{
    static readonly SizeF Campo = new(400, 500);

    static CierraVentanas Nuevo(double azar = 0.5) => new(Campo, () => azar);

    [Fact]
    public void Al_empezar_sale_una_abajo()
    {
        var j = Nuevo();
        j.Avanzar(0.01);

        var b = Assert.Single(j.Burbujas);
        Assert.Equal(Campo.Height, b.Sitio.Y);
        Assert.Equal((Campo.Width - CierraVentanas.Tamano.Width) / 2, b.Sitio.X);
        Assert.Equal(2, b.Color);
    }

    [Fact]
    public void Suben_a_su_velocidad()
    {
        var j = Nuevo();
        j.Avanzar(0.01);
        j.Avanzar(0.5);

        Assert.Equal(Campo.Height - (j.Velocidad * 0.5f), j.Burbujas[0].Sitio.Y, 2);
    }

    [Fact]
    public void Sale_otra_cuando_toca()
    {
        var j = Nuevo();
        j.Avanzar(0.01);
        j.Avanzar(j.Cadencia - 0.02);
        Assert.Single(j.Burbujas);
        j.Avanzar(0.04);
        Assert.Equal(2, j.Burbujas.Count);
        Assert.NotEqual(j.Burbujas[0].Id, j.Burbujas[1].Id);
    }

    [Fact]
    public void Pulsar_una_la_cierra_y_suma()
    {
        var j = Nuevo();
        j.Avanzar(0.01);
        var b = j.Burbujas[0].Sitio;

        Assert.True(j.Pulsar(new PointF(b.X + 10, b.Y + 10)));
        Assert.Empty(j.Burbujas);
        Assert.Equal(1, j.Puntos);
    }

    [Fact]
    public void Pulsar_en_vacio_no_hace_nada()
    {
        var j = Nuevo();
        j.Avanzar(0.01);

        Assert.False(j.Pulsar(new PointF(1, 1)));
        Assert.Single(j.Burbujas);
        Assert.Equal(0, j.Puntos);
    }

    [Fact]
    public void Si_se_tapan_se_cierra_la_de_encima()
    {
        var j = Nuevo();
        j.Avanzar(0.01);
        j.Avanzar(j.Cadencia); // la segunda sale en el mismo sitio, encima
        var arriba = j.Burbujas[1];

        j.Pulsar(new PointF(arriba.Sitio.X + 5, arriba.Sitio.Bottom - 5));

        Assert.Equal(arriba.Id - 1, Assert.Single(j.Burbujas).Id);
    }

    [Fact]
    public void Cada_punto_acelera_y_las_saca_mas_a_menudo()
    {
        var j = Nuevo();
        float v = j.Velocidad;
        double c = j.Cadencia;
        j.Avanzar(0.01);
        var b = j.Burbujas[0].Sitio;
        j.Pulsar(new PointF(b.X + 1, b.Y + 1));

        Assert.True(j.Velocidad > v);
        Assert.True(j.Cadencia < c);
    }

    [Fact]
    public void La_cadencia_tiene_un_minimo()
    {
        var j = Nuevo();
        for (int i = 0; i < 200; i++)
        {
            j.Avanzar(5);
            if (j.Burbujas.Count > 0)
            {
                var b = j.Burbujas[^1].Sitio;
                j.Pulsar(new PointF(b.X + 1, b.Y + 1));
            }
        }

        Assert.Equal(0.3, j.Cadencia, 5);
    }

    [Fact]
    public void Tres_escapadas_y_se_acaba()
    {
        var j = Nuevo();
        while (!j.Terminado)
        {
            j.Avanzar(0.25);
        }

        Assert.Equal(CierraVentanas.Vidas, j.Escapadas);
        var antes = j.Burbujas.Count;
        j.Avanzar(10);
        Assert.Equal(antes, j.Burbujas.Count); // ya no se mueve nada
        Assert.False(j.Pulsar(new PointF(200, 250)));
    }

    [Fact]
    public void Sin_tiempo_no_pasa_nada()
    {
        var j = Nuevo();
        j.Avanzar(0);
        j.Avanzar(-1);

        Assert.Empty(j.Burbujas);
    }

    [Theory]
    [InlineData(0.0, 0)]
    [InlineData(0.999, 3)]
    [InlineData(1.0, 3)]
    public void El_azar_decide_sitio_y_color(double azar, int color)
    {
        var j = Nuevo(azar);
        j.Avanzar(0.01);

        var b = j.Burbujas[0];
        Assert.Equal(color, b.Color);
        Assert.InRange(b.Sitio.X, 0, Campo.Width - CierraVentanas.Tamano.Width);
    }

    [Fact]
    public void En_un_campo_estrecho_salen_pegadas_a_la_izquierda()
    {
        var j = new CierraVentanas(new SizeF(50, 300), () => 0.9);
        j.Avanzar(0.01);

        Assert.Equal(0, j.Burbujas[0].Sitio.X);
    }
}
