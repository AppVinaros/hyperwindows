using HyperWindows.Nucleo.Geometria;
using HyperWindows.Nucleo.Grupos;
using HyperWindows.Nucleo.Plataforma;
using HyperWindows.Nucleo.Pruebas.Falsos;

namespace HyperWindows.Nucleo.Pruebas.Grupos;

/// <summary>Con el grupo completo se pueden seguir añadiendo ventanas: comparten esquina y las demás se reparten solas.</summary>
public sealed class MasDeCuatroPruebas
{
    static Rectangle R(int x1, int y1, int x2, int y2) => Rectangle.FromLTRB(x1, y1, x2, y2);

    static nint Meter(Banco b, Esquina? e, bool sustituye = false)
    {
        var h = b.E.Abrir(R(700, 300, 1300, 700)).H;
        b.Guia.Proximo = new Destino(b.E.Principal, null, e, sustituye);
        b.Arrastrar(h, R(720, 300, 1320, 700));
        b.Guia.Proximo = null;
        return h;
    }

    static void Cerrar(Banco b, nint h)
    {
        b.E.Cerrar(h);
        b.Eventos.Lanzar(TipoEvento.Destruye, h);
        b.Esperar();
    }

    static int[] PorEsquina(Banco b) => [.. Esquinas.Todas.Select(e => b.Sesion!.Miembros.Count(m => m.Esquina == e))];

    static void SinSolapes(Banco b)
    {
        var r = b.Sesion!.Miembros.Select(m => b.E[m.Ventana].Marco).ToList();
        if (!Distribuciones.Recorta(b.Sesion.Modo))
        {
            r.Add(b.E[b.Sesion.Centro].Marco);
        }

        // Ni se pisan ni se tocan: entre todas queda la separación, que es donde va el borde.
        int s = b.Distribucion.Separacion - 1;
        Assert.DoesNotContain(r.SelectMany((p, i) => r.Skip(i + 1).Select(q => Rectangle.Intersect(Rectangle.Inflate(p, s, s), q))), Rectangulos.TieneSuperficie);
    }

    [Theory]
    [InlineData(Modo.EnL)]
    [InlineData(Modo.Columnas)]
    [InlineData(Modo.Filas)]
    [InlineData(Modo.Molinete)]
    public void Hasta_ocho_todas_soltadas_en_la_misma_esquina(Modo modo)
    {
        using var b = new Banco(modo);
        b.Grupo();
        for (int n = 5; n <= Sesion.Maximo; n++)
        {
            Assert.True(b.Consulta.Estructura(b.E.Principal, 12345).Entra);
            var h = Meter(b, Esquina.ArribaIzq);
            Assert.Equal(n, b.Sesion!.Miembros.Count);
            Assert.Equal(modo, b.Sesion.Modo);
            Assert.Equal(Esquina.ArribaIzq, b.Sesion.Miembro(h)!.Esquina); // la nueva, donde la ha soltado
            Assert.InRange(PorEsquina(b).Max() - PorEsquina(b).Min(), 0, 1);
            SinSolapes(b);
        }

        Assert.Equal([2, 2, 2, 2], PorEsquina(b));
        Assert.False(b.Consulta.Estructura(b.E.Principal, 12345).Entra); // no caben más
    }

    [Fact]
    public void Llena_la_nueva_sustituye_a_otra()
    {
        using var b = new Banco(Modo.Columnas);
        b.Grupo();
        foreach (var e in Esquinas.Todas)
        {
            Meter(b, e);
        }

        var h = Meter(b, Esquina.AbajoDer);
        Assert.Equal(Sesion.Maximo, b.Sesion!.Miembros.Count);
        Assert.Equal(Esquina.AbajoDer, b.Sesion.Miembro(h)!.Esquina);
    }

    [Fact]
    public void Sustituir_no_añade()
    {
        using var b = new Banco(Modo.Columnas);
        var (_, esq) = b.Grupo();
        Meter(b, Esquina.ArribaIzq, sustituye: true);
        Assert.Equal(4, b.Sesion!.Miembros.Count);
        Assert.Null(b.Sesion.Miembro(esq[0]));
    }

    [Fact]
    public void Al_centro_la_central_pasa_a_compartir()
    {
        using var b = new Banco(Modo.Columnas);
        var (c, _) = b.Grupo();
        var h = Meter(b, null);
        Assert.Equal(h, b.Sesion!.Centro);
        Assert.NotNull(b.Sesion.Miembro(c));
        Assert.Equal(5, b.Sesion.Miembros.Count);
        SinSolapes(b);
    }

    [Fact]
    public void Al_cerrar_las_que_quedan_se_reparten_solas()
    {
        using var b = new Banco(Modo.Columnas);
        var (_, esq) = b.Grupo();
        Meter(b, Esquina.ArribaIzq);
        Cerrar(b, esq[2]); // su esquina no se queda vacía mientras otra tenga dos
        Assert.Equal([1, 1, 1, 1], PorEsquina(b));
        SinSolapes(b);
    }

    [Fact]
    public void Se_puede_sacar_una_arrastrandola_sin_guia()
    {
        using var b = new Banco(Modo.Columnas);
        b.Grupo();
        var h = Meter(b, Esquina.ArribaDer);
        b.Arrastrar(h, b.E[h].Marco with { X = 700, Y = 300 });
        Assert.Null(b.Sesion!.Miembro(h));
        Assert.Equal(4, b.Sesion.Miembros.Count);
    }

    [Fact]
    public void La_guia_enseña_la_parte_que_le_toca()
    {
        using var b = new Banco(Modo.Columnas);
        b.Grupo();
        var g = b.Consulta.Estructura(b.E.Principal, 12345);
        var region = R(0, 0, 472, 512);
        Assert.True(g.Completo);
        Assert.Equal(R(0, 260, 472, 512), g.Parte(Esquina.ArribaIzq, region, 8));
        Assert.Equal(region, new Estructura(Modo.EnL, region).Parte(Esquina.ArribaIzq, region, 8));
        Assert.Equal(region, (g with { Compartidas = new Dictionary<Esquina, int>() }).Parte(Esquina.ArribaIzq, region, 8));
        var llena = g with { Compartidas = new Dictionary<Esquina, int> { [Esquina.ArribaIzq] = 2 } };
        Assert.Equal(R(0, 260, 472, 512), llena.Parte(Esquina.ArribaIzq, region, 8));
    }

    [Fact]
    public void Los_trozos_dejan_la_separacion_en_medio()
    {
        Assert.Equal(R(0, 0, 96, 50), Rectangulos.Trozo(R(0, 0, 200, 50), 0, 2, 8));
        Assert.Equal(R(104, 0, 200, 50), Rectangulos.Trozo(R(0, 0, 200, 50), 1, 2, 8));
        Assert.Equal(R(0, 104, 50, 200), Rectangulos.Trozo(R(0, 0, 50, 200), 1, 2, 8));
    }
}
