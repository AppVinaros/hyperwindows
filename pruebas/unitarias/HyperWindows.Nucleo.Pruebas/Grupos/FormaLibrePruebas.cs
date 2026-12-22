using HyperWindows.Nucleo.Geometria;
using HyperWindows.Nucleo.Grupos;
using HyperWindows.Nucleo.Plataforma;
using HyperWindows.Nucleo.Pruebas.Falsos;

namespace HyperWindows.Nucleo.Pruebas.Grupos;

/// <summary>Una ventana estirada por el usuario se queda como la deja, sigue en el grupo y las que la tocan se adaptan.</summary>
public sealed class FormaLibrePruebas
{
    static Rectangle R(int x1, int y1, int x2, int y2) => Rectangle.FromLTRB(x1, y1, x2, y2);

    static readonly Rectangle Alta = R(0, 0, 700, 400);

    /// <summary>Las del grupo, sin contar la central en L, que va encima.</summary>
    static List<Rectangle> Sitios(Banco b) =>
        [.. b.Sesion!.Miembros.Select(m => b.E[m.Ventana].Marco), .. b.Sesion.Modo == Modo.EnL ? Array.Empty<Rectangle>() : [b.E[b.Sesion.Centro].Marco]];

    static void SinSolapes(Banco b)
    {
        var r = Sitios(b);
        Assert.DoesNotContain(r.SelectMany((p, i) => r.Skip(i + 1).Select(q => Rectangle.Intersect(p, q))), Rectangulos.TieneSuperficie);
    }

    [Theory]
    [InlineData(Modo.EnL)]
    [InlineData(Modo.Molinete)]
    [InlineData(Modo.Columnas)]
    [InlineData(Modo.Filas)]
    public void Una_vecina_se_queda_como_la_dejan_y_las_de_al_lado_se_adaptan(Modo modo)
    {
        using var b = new Banco(modo);
        var (_, esq) = b.Grupo();
        long antes = Sitios(b).Sum(Rectangulos.Superficie);
        b.Arrastrar(esq[0], Alta);
        Assert.Equal(Alta, b.E[esq[0]].Marco);
        Assert.Equal(4, b.Sesion!.Miembros.Count);
        SinSolapes(b);
        Assert.InRange(Sitios(b).Sum(Rectangulos.Superficie), antes * 0.99, antes * 1.01); // tampoco quedan huecos

        var quedan = Sitios(b);
        b.Motor.Refrescar(); // al recolocar el grupo se conserva
        b.Esperar();
        Assert.Equal(quedan, Sitios(b));
    }

    [Theory]
    [InlineData(Modo.EnL)]
    [InlineData(Modo.Molinete)]
    [InlineData(Modo.Columnas)]
    [InlineData(Modo.Filas)]
    public void La_central_se_queda_como_la_dejan_y_las_de_al_lado_se_adaptan(Modo modo)
    {
        using var b = new Banco(modo);
        var (c, esq) = b.Grupo();
        var antes = esq.Select(h => b.E[h].Marco).ToList();
        var m = b.E[c].Marco;
        var forma = R(m.Left, m.Top, m.Right - 200, m.Bottom - 150);
        b.Arrastrar(c, forma);
        Assert.Equal(forma, b.E[c].Marco);
        SinSolapes(b);
        if (modo == Modo.EnL)
        {
            Assert.Equal(antes, esq.Select(h => b.E[h].Marco)); // las corta: el hueco sigue a la central
            Assert.All(b.E.Recortes.Values, h => Assert.Equal(b.Distribucion.Hueco(forma), h));
            Assert.Equal(4, b.E.Recortes.Count);
        }
        else
        {
            Assert.NotEqual(antes, esq.Select(h => b.E[h].Marco));
        }

        b.Motor.Refrescar();
        b.Esperar();
        Assert.Equal(forma, b.E[c].Marco);
    }

    [Fact]
    public void Con_las_demas_en_rectangulo_la_central_en_L_no_las_tapa()
    {
        using var b = new Banco(otras: true);
        var (c, esq) = b.Grupo();
        b.Arrastrar(c, R(480, 258, 1200, 774));
        Assert.Equal(R(480, 258, 1200, 774), b.E[c].Marco);
        Assert.All(esq, h => Assert.False(b.E[h].Marco.IntersectsWith(b.E[c].Marco)));
        b.Arrastrar(esq[0], b.E[esq[0]].Marco with { Height = 200 });
        Assert.Equal(200, b.E[c].Marco.Top - b.Distribucion.Separacion);
    }

    [Fact]
    public void Se_puede_estirar_varias_veces_y_por_el_borde_de_la_pantalla()
    {
        using var b = new Banco(Modo.Columnas);
        var (c, esq) = b.Grupo();
        b.Arrastrar(esq[0], R(0, 0, 192, 512));
        b.Arrastrar(esq[0], R(50, 0, 192, 512));
        b.Arrastrar(c, R(200, 0, 1440, 1032));
        b.Arrastrar(c, R(200, 100, 1440, 1032));
        Assert.Equal(R(50, 0, 192, 512), b.E[esq[0]].Marco);
        Assert.Equal(R(200, 100, 1440, 1032), b.E[c].Marco);
        b.Motor.Activo = false; // al soltar el grupo, la central vuelve a su tamaño
        Assert.Equal(Rectangulos.CentroHabitual(b.Area), b.E[c].Marco);
    }

    [Fact]
    public void Entrar_o_salir_una_ventana_reparte_el_sitio_otra_vez()
    {
        using var b = new Banco(Modo.Columnas);
        var (c, esq) = b.Grupo();
        b.Arrastrar(esq[0], Alta);
        b.Arrastrar(c, R(708, 0, 1300, 900));
        b.E.Cerrar(esq[2]);
        b.Eventos.Lanzar(TipoEvento.Destruye, esq[2]);
        b.Esperar();
        Assert.False(b.Sesion!.TieneFormas);
        Assert.Equal(R(0, 0, 472, 512), b.E[esq[0]].Marco);
        Assert.Equal(R(480, 0, 1440, 1032), b.E[c].Marco);
    }

    [Fact]
    public void Cambiar_de_distribucion_la_olvida()
    {
        using var b = new Banco(Modo.Columnas);
        var (_, esq) = b.Grupo();
        b.Arrastrar(esq[0], Alta);
        b.Motor.CambiarModo(Modo.Filas);
        Assert.False(b.Sesion!.TieneFormas);
    }

    [Fact]
    public void Si_dos_se_cambian_el_sitio_se_cambian_las_formas()
    {
        using var b = new Banco(Modo.Columnas);
        var (c, esq) = b.Grupo();
        b.Arrastrar(esq[0], Alta);
        var (otra, central) = (b.E[esq[2]].Marco, b.E[c].Marco);
        b.Acciones.ColocarEn(esq[0], b.E.Principal, Modo.Columnas, Esquina.AbajoDer);
        b.Esperar();
        Assert.Equal((otra, Alta), (b.E[esq[0]].Marco, b.E[esq[2]].Marco));

        b.Acciones.ColocarEn(esq[2], b.E.Principal, Modo.Columnas, null); // al centro
        b.Esperar();
        Assert.Equal((central, Alta), (b.E[esq[2]].Marco, b.E[c].Marco));

        var nueva = b.E.Abrir(R(700, 300, 1300, 700)).H; // con Mayús, sustituye a la que había
        b.Acciones.ColocarEn(nueva, b.E.Principal, Modo.Columnas, Esquina.ArribaIzq, sustituye: true);
        b.Esperar();
        Assert.Equal(Alta, b.E[nueva].Marco);
        SinSolapes(b);
    }

    [Fact]
    public void Al_irse_a_una_esquina_vacia_el_sitio_se_reparte_otra_vez()
    {
        using var b = new Banco(Modo.Columnas);
        var (_, esq) = b.Grupo();
        b.E.Cerrar(esq[2]);
        b.Eventos.Lanzar(TipoEvento.Destruye, esq[2]);
        b.Esperar();
        b.Arrastrar(esq[0], Alta);
        Assert.True(b.Sesion!.TieneFormas);
        b.Acciones.ColocarEn(esq[0], b.E.Principal, Modo.Columnas, Esquina.AbajoDer);
        b.Esperar();
        Assert.False(b.Sesion.TieneFormas);
        SinSolapes(b);
    }

    [Fact]
    public void Con_formas_propias_no_hay_barras_y_al_quitarlas_vuelven()
    {
        using var b = new Banco(Modo.Columnas);
        var (c, esq) = b.Grupo();
        Assert.NotEmpty(b.Consulta.Grupos()[0].Barras);
        b.Arrastrar(esq[0], Alta);
        Assert.Empty(b.Consulta.Grupos()[0].Barras);
        b.Acciones.Restablecer(c, Divisor.MedioIzq);
        b.Esperar();
        Assert.NotEmpty(b.Consulta.Grupos()[0].Barras);
        Assert.Equal(R(0, 0, 472, 512), b.E[esq[0]].Marco);
        Assert.Equal(R(480, 0, 1440, 1032), b.E[c].Marco);
    }

    [Fact]
    public void Mover_la_central_conserva_la_forma_de_las_vecinas()
    {
        using var b = new Banco();
        var (c, esq) = b.Grupo();
        b.Arrastrar(esq[0], Alta);
        b.Arrastrar(c, R(500, 300, 1460, 816));
        Assert.Equal(Alta, b.E[esq[0]].Marco);
        Assert.Equal(R(500, 300, 1460, 816), b.Sesion!.Libre);
    }
}
