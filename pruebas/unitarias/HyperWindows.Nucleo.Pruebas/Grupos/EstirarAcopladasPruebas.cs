using HyperWindows.Nucleo.Geometria;
using HyperWindows.Nucleo.Plataforma;
using HyperWindows.Nucleo.Pruebas.Falsos;

namespace HyperWindows.Nucleo.Pruebas.Grupos;

/// <summary>Con los grupos de Windows, las ventanas ya están acopladas cuando el usuario las estira: no es que las haya acoplado él.</summary>
public sealed class EstirarAcopladasPruebas
{
    static Rectangle R(int x1, int y1, int x2, int y2) => Rectangle.FromLTRB(x1, y1, x2, y2);

    /// <summary>Grupo en columnas que Windows ha acoplado, tras cerrar <paramref name="cerradas"/>.</summary>
    static (nint Centro, nint[] Esquinas) Acoplado(Banco b, params int[] cerradas)
    {
        var (c, esq) = b.Grupo();
        foreach (var h in esq.Append(c))
        {
            b.E[h].Acoplada = true;
            b.Eventos.Lanzar(TipoEvento.Ubicacion, h);
        }

        b.Esperar();
        foreach (int i in cerradas)
        {
            b.E.Cerrar(esq[i]);
            b.Eventos.Lanzar(TipoEvento.Destruye, esq[i]);
        }

        b.Esperar();
        return (c, esq);
    }

    [Fact]
    public void Estirar_una_vecina_con_el_grupo_completo_adapta_a_las_demas()
    {
        using var b = new Banco(Modo.Columnas);
        var (c, esq) = Acoplado(b);
        b.Arrastrar(esq[0], R(0, 0, 600, 516));
        Assert.Equal(R(0, 0, 600, 516), b.E[esq[0]].Marco);
        Assert.Equal(R(600, 0, 1440, 1032), b.E[c].Marco);
    }

    [Fact]
    public void Estirar_una_vecina_con_el_grupo_a_medias_no_la_saca()
    {
        using var b = new Banco(Modo.Columnas);
        var (c, esq) = Acoplado(b, 1, 2);
        b.Arrastrar(esq[0], R(0, 0, 600, 1032));
        Assert.NotNull(b.Sesion?.Miembro(esq[0]));
        Assert.Equal(R(0, 0, 600, 1032), b.E[esq[0]].Marco);
        Assert.Equal(R(600, 0, 1440, 1032), b.E[c].Marco);
    }

    [Fact]
    public void Estirar_la_central_con_el_grupo_a_medias_no_lo_deshace()
    {
        using var b = new Banco(Modo.Columnas);
        var (c, esq) = Acoplado(b, 1, 2);
        b.Arrastrar(c, R(600, 0, 1440, 1032));
        Assert.NotNull(b.Sesion);
        Assert.Equal(R(600, 0, 1440, 1032), b.E[c].Marco);
        Assert.Equal(R(0, 0, 600, 1032), b.E[esq[0]].Marco);
    }

    [Fact]
    public void Las_que_Windows_estira_a_la_vez_siguen_en_el_grupo()
    {
        using var b = new Banco(Modo.Columnas);
        var (c, esq) = Acoplado(b, 1, 2);
        b.E[c].Marco = R(600, 0, 1440, 1032); // Windows mueve también la de al lado
        b.Arrastrar(esq[0], R(0, 0, 600, 1032));
        Assert.Equal(2, b.Sesion?.Miembros.Count);
        Assert.Equal(R(0, 0, 600, 1032), b.E[esq[0]].Marco);
        Assert.Equal(R(600, 0, 1440, 1032), b.E[c].Marco);
    }

    [Fact]
    public void Con_el_teclado_se_sigue_pudiendo_sacar_una_ya_acoplada()
    {
        using var b = new Banco(Modo.Columnas);
        var (_, esq) = Acoplado(b, 2);
        b.E[esq[0]].Marco = R(0, 0, 960, 1032); // Windows + flecha: no hay arrastre
        b.Eventos.Lanzar(TipoEvento.Ubicacion, esq[0]);
        b.Esperar();
        Assert.Null(b.Sesion?.Miembro(esq[0]));
        Assert.Equal(R(0, 0, 960, 1032), b.E[esq[0]].Marco);
    }
}
