using HyperWindows.Nucleo.Geometria;
using HyperWindows.Nucleo.Grupos;
using HyperWindows.Nucleo.Plataforma;
using HyperWindows.Nucleo.Pruebas.Falsos;

namespace HyperWindows.Nucleo.Pruebas.Grupos;

/// <summary>Una ventana estirada por el usuario se queda como la deja, sigue en el grupo y no mueve a las demás.</summary>
public sealed class FormaLibrePruebas
{
    static Rectangle R(int x1, int y1, int x2, int y2) => Rectangle.FromLTRB(x1, y1, x2, y2);

    static readonly Rectangle Alta = R(0, 0, 700, 400);

    [Theory]
    [InlineData(Modo.EnL)]
    [InlineData(Modo.Molinete)]
    [InlineData(Modo.Columnas)]
    [InlineData(Modo.Filas)]
    public void Estirar_una_vecina_solo_la_cambia_a_ella(Modo modo)
    {
        using var b = new Banco(modo);
        var (c, esq) = b.Grupo();
        var antes = esq.Skip(1).Append(c).Select(h => b.E[h].Marco).ToList();
        b.Arrastrar(esq[0], Alta);
        Assert.Equal(Alta, b.E[esq[0]].Marco);
        Assert.Equal(antes, esq.Skip(1).Append(c).Select(h => b.E[h].Marco));
        Assert.Equal(4, b.Sesion!.Miembros.Count);

        b.Motor.Refrescar(); // al recolocar el grupo la conserva
        b.Esperar();
        Assert.Equal(Alta, b.E[esq[0]].Marco);
    }

    [Theory]
    [InlineData(Modo.EnL)]
    [InlineData(Modo.Molinete)]
    [InlineData(Modo.Columnas)]
    [InlineData(Modo.Filas)]
    public void Estirar_la_central_solo_la_cambia_a_ella(Modo modo)
    {
        using var b = new Banco(modo);
        var (c, esq) = b.Grupo();
        var antes = esq.Select(h => b.E[h].Marco).ToList();
        var m = b.E[c].Marco;
        var forma = R(m.Left, m.Top, m.Right - 300, m.Bottom - 200);
        b.Arrastrar(c, forma);
        Assert.Equal(forma, b.E[c].Marco);
        Assert.Equal(antes, esq.Select(h => b.E[h].Marco));
        b.Motor.Refrescar();
        b.Esperar();
        Assert.Equal(forma, b.E[c].Marco);
        Assert.Equal(modo == Modo.EnL ? 4 : 0, b.E.Recortes.Count);
        Assert.All(b.E.Recortes.Values, h => Assert.Equal(b.Distribucion.Hueco(forma), h)); // en L el corte sigue a la central
    }

    [Fact]
    public void Se_puede_estirar_varias_veces_y_por_el_borde_de_la_pantalla()
    {
        using var b = new Banco(Modo.Columnas);
        var (c, esq) = b.Grupo();
        b.Arrastrar(esq[0], R(0, 0, 200, 516));
        b.Arrastrar(esq[0], R(60, 0, 200, 516));
        b.Arrastrar(c, R(200, 0, 1440, 1032));
        b.Arrastrar(c, R(200, 100, 1440, 1032));
        Assert.Equal(R(60, 0, 200, 516), b.E[esq[0]].Marco);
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
        b.Arrastrar(c, R(480, 0, 1300, 900));
        b.E.Cerrar(esq[2]);
        b.Eventos.Lanzar(TipoEvento.Destruye, esq[2]);
        b.Esperar();
        Assert.False(b.Sesion!.TieneFormas);
        Assert.Equal(R(0, 0, 480, 516), b.E[esq[0]].Marco);
        Assert.Equal(R(480, 0, 1440, 1032), b.E[c].Marco);
    }

    [Fact]
    public void Cambiar_de_distribucion_o_de_esquina_la_olvida()
    {
        using var b = new Banco(Modo.Columnas);
        var (_, esq) = b.Grupo();
        b.Arrastrar(esq[0], Alta);
        b.Motor.CambiarModo(Modo.Filas);
        Assert.False(b.Sesion!.TieneFormas);
        b.Esperar();

        b.Arrastrar(esq[0], Alta);
        Assert.True(b.Sesion.TieneFormas);
        b.Acciones.ColocarEn(esq[0], b.E.Principal, Modo.Filas, Esquina.AbajoDer);
        Assert.False(b.Sesion.TieneFormas);
    }

    [Fact]
    public void Con_la_barra_se_adaptan_todas()
    {
        using var b = new Banco(Modo.Columnas);
        var (c, esq) = b.Grupo();
        b.Arrastrar(esq[0], Alta);
        b.Acciones.EmpezarEstirar(c);
        b.Acciones.Estirar(c, b.E[c].Marco, Borde.Izq, 120);
        b.Acciones.TerminarEstirar(c);
        b.Esperar();
        Assert.Equal(R(600, 0, 1440, 1032), b.E[c].Marco);
        Assert.Equal(R(0, 0, 600, 516), b.E[esq[0]].Marco);

        b.Arrastrar(esq[0], Alta);
        b.Acciones.Restablecer(c, Divisor.MedioIzq); // doble clic en una línea que no se había movido
        Assert.Equal(R(0, 0, 600, 516), b.E[esq[0]].Marco);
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

    [Fact]
    public void Las_lineas_de_las_vecinas_siguen_donde_estan_ellas()
    {
        using var b = new Banco();
        var (c, _) = b.Grupo();
        IReadOnlyList<int> Verticales() => [.. b.Consulta.Grupos()[0].Barras.Where(x => x.Divisor == Divisor.CruceX).Select(x => x.Posicion)];
        var antes = Verticales();
        b.Arrastrar(c, R(480, 258, 1200, 774));
        Assert.Equal(antes, Verticales());
        Assert.Contains(b.Consulta.Grupos()[0].Barras, x => x.Borde == Borde.Der && x.Posicion == 1200);
    }
}
