using HyperWindows.Nucleo.Geometria;
using HyperWindows.Nucleo.Grupos;
using HyperWindows.Nucleo.Plataforma;
using HyperWindows.Nucleo.Pruebas.Falsos;

namespace HyperWindows.Nucleo.Pruebas.Grupos;

/// <summary>Acoplar con Windows (llevarla a un borde, Windows + flecha o sus diseños) sigue funcionando, también con el grupo completo.</summary>
public sealed class ConWindowsPruebas
{
    static readonly Rectangle Mitad = new(0, 0, 960, 1032);

    /// <summary>La lleva a un borde: por el camino no está acoplada, y al soltarla Windows la acopla.</summary>
    static void LlevarAlBorde(Banco b, nint h, Rectangle r, bool maximiza = false)
    {
        b.Eventos.Lanzar(TipoEvento.EmpiezaMover, h);
        b.E[h].Acoplada = false;
        b.E[h].Marco = b.E[h].Marco with { X = 5, Y = 300 };
        b.Eventos.Lanzar(TipoEvento.Ubicacion, h);
        (b.E[h].Marco, b.E[h].Acoplada, b.E[h].Maximizada) = (r, !maximiza, maximiza);
        b.Eventos.Lanzar(TipoEvento.TerminaMover, h);
        b.Esperar();
    }

    [Theory]
    [InlineData(Modo.EnL)]
    [InlineData(Modo.Columnas)]
    public void Una_del_grupo_completo_se_queda_donde_la_acopla_Windows(Modo modo)
    {
        using var b = new Banco(modo);
        var (_, esq) = b.Grupo();
        LlevarAlBorde(b, esq[0], Mitad);
        Assert.Equal(Mitad, b.E[esq[0]].Marco);
        Assert.Null(b.Sesion!.Miembro(esq[0]));
        Assert.Equal(3, b.Sesion.Miembros.Count);
    }

    [Fact]
    public void Tambien_si_ya_estaba_acoplada_y_solo_parece_estirada()
    {
        using var b = new Banco(Modo.Columnas);
        var (_, esq) = b.Grupo();
        b.E[esq[0]].Acoplada = true; // el grupo de Windows
        b.Eventos.Lanzar(TipoEvento.Ubicacion, esq[0]);
        b.Esperar();
        LlevarAlBorde(b, esq[0], Mitad); // misma esquina, otro tamaño
        Assert.Null(b.Sesion!.Miembro(esq[0]));
        Assert.Equal(Mitad, b.E[esq[0]].Marco);
    }

    [Fact]
    public void Una_de_fuera_no_entra_si_la_acopla_o_la_maximiza_Windows()
    {
        using var b = new Banco(Modo.Columnas);
        b.Grupo();
        var h = b.E.Abrir(new Rectangle(700, 300, 600, 400)).H;
        LlevarAlBorde(b, h, Mitad);
        Assert.Equal(Mitad, b.E[h].Marco);
        LlevarAlBorde(b, h, new Rectangle(0, 0, 1920, 1032), maximiza: true);
        Assert.True(b.E[h].Maximizada);
        Assert.Equal(4, b.Sesion!.Miembros.Count);
    }

    [Fact]
    public void Con_Mayus_manda_el_programa_aunque_Windows_tambien_la_acople()
    {
        using var b = new Banco(Modo.Columnas);
        var (_, esq) = b.Grupo();
        var (uno, dos) = (b.E[esq[0]].Marco, b.E[esq[1]].Marco);
        b.Guia.Proximo = new Destino(b.E.Principal, Modo.Columnas, Esquina.ArribaDer);
        LlevarAlBorde(b, esq[0], Mitad);
        Assert.Equal((dos, uno), (b.E[esq[0]].Marco, b.E[esq[1]].Marco));
    }

    [Fact]
    public void Arrastrar_una_al_centro_sin_Mayus_no_forma_el_grupo_ni_al_volver_a_ella()
    {
        using var b = new Banco(Modo.Columnas);
        var (c, _) = b.Cuatro();
        var r = b.E[c].Marco with { X = 500 };
        b.Arrastrar(c, r);
        b.Eventos.Lanzar(TipoEvento.PrimerPlano, c);
        b.Esperar();
        Assert.Null(b.Sesion);
        Assert.Equal(r, b.E[c].Marco);
    }

    [Fact]
    public void Con_el_teclado_tambien_y_si_es_la_central_se_suelta_el_grupo()
    {
        using var b = new Banco(Modo.Columnas);
        var (c, esq) = b.Grupo();
        (b.E[esq[0]].Marco, b.E[esq[0]].Acoplada) = (Mitad, true);
        b.Eventos.Lanzar(TipoEvento.Ubicacion, esq[0]);
        b.Esperar();
        Assert.Null(b.Sesion!.Miembro(esq[0]));
        LlevarAlBorde(b, c, Mitad);
        Assert.Null(b.Sesion);
        Assert.Equal(Mitad, b.E[c].Marco);
    }

    [Fact]
    public void Mientras_el_programa_forma_el_grupo_de_Windows_no_se_saca_ninguna()
    {
        using var b = new Banco(Modo.Columnas);
        var (_, esq) = b.Grupo();
        var suyo = b.E[esq[0]].Marco;
        bool acoplando = true;
        b.Estado.Acoplando = () => acoplando;
        (b.E[esq[0]].Marco, b.E[esq[0]].Acoplada) = (Mitad, true); // de paso por la zona de Windows
        b.Eventos.Lanzar(TipoEvento.Ubicacion, esq[0]);
        b.Esperar();
        b.E[esq[0]].Marco = suyo;
        acoplando = false;
        b.Esperar();
        Assert.Equal(4, b.Sesion!.Miembros.Count);
        Assert.True(b.Sesion.Miembro(esq[0])!.YaAcoplada);
    }
}
