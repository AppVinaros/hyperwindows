using HyperWindows.Nucleo.Geometria;
using HyperWindows.Nucleo.Plataforma;
using HyperWindows.Nucleo.Pruebas.Falsos;
using static HyperWindows.Nucleo.Geometria.Rectangulos;

namespace HyperWindows.Nucleo.Pruebas.Geometria;

/// <summary>En L, la forma del grupo cambia con el número de esquinas ocupadas: las vacías se las quedan las vecinas.</summary>
public class FormasPruebas
{
    static readonly Rectangle Area = new(0, 0, 1920, 1032);
    static readonly Rectangle Habitual = CentroHabitual(Area);

    static readonly Rectangle Arriba = Rectangle.FromLTRB(0, 0, 1920, 512), Abajo = Rectangle.FromLTRB(0, 520, 1920, 1032);
    static readonly Rectangle Izquierda = Rectangle.FromLTRB(0, 0, 956, 1032), Derecha = Rectangle.FromLTRB(964, 0, 1920, 1032);

    static HashSet<Esquina> Con(params Esquina[] e) => [.. e];

    static Rectangle Region(Esquina e, HashSet<Esquina> ocupadas, Modo modo = Modo.EnL) =>
        new Distribucion().Region(e, Area, Habitual, modo, default, ocupadas);

    [Fact]
    public void Con_las_cuatro_cada_una_su_esquina()
    {
        var todas = Con([.. Esquinas.Todas]);
        Assert.All(Esquinas.Todas, e => Assert.Equal(new Distribucion().Region(e, Area, Habitual, Modo.EnL), Region(e, todas)));
    }

    [Theory]
    [InlineData(Esquina.AbajoIzq, Esquina.AbajoDer, false)]
    [InlineData(Esquina.AbajoDer, Esquina.AbajoIzq, false)]
    [InlineData(Esquina.ArribaIzq, Esquina.ArribaDer, true)]
    [InlineData(Esquina.ArribaDer, Esquina.ArribaIzq, true)]
    public void Con_tres_la_de_al_lado_del_hueco_ocupa_toda_la_fila(Esquina vacia, Esquina lado, bool arriba)
    {
        var ocupadas = Con([.. Esquinas.Todas.Where(e => e != vacia)]);
        Assert.Equal(arriba ? Arriba : Abajo, Region(lado, ocupadas));
        Assert.All(ocupadas.Where(e => e != lado), e => Assert.Equal(new Distribucion().Region(e, Area, Habitual, Modo.EnL), Region(e, ocupadas)));
    }

    [Fact]
    public void Con_dos_en_diagonal_cada_una_su_mitad_de_lado()
    {
        var ocupadas = Con(Esquina.ArribaIzq, Esquina.AbajoDer);
        Assert.Equal(Izquierda, Region(Esquina.ArribaIzq, ocupadas));
        Assert.Equal(Derecha, Region(Esquina.AbajoDer, ocupadas));
    }

    [Fact]
    public void Con_dos_arriba_se_reparten_en_columnas()
    {
        var ocupadas = Con(Esquina.ArribaIzq, Esquina.ArribaDer);
        Assert.Equal(Izquierda, Region(Esquina.ArribaIzq, ocupadas));
        Assert.Equal(Derecha, Region(Esquina.ArribaDer, ocupadas));
    }

    [Fact]
    public void Con_dos_a_la_izquierda_se_reparten_en_filas()
    {
        var ocupadas = Con(Esquina.ArribaIzq, Esquina.AbajoIzq);
        Assert.Equal(Arriba, Region(Esquina.ArribaIzq, ocupadas));
        Assert.Equal(Abajo, Region(Esquina.AbajoIzq, ocupadas));
    }

    [Theory]
    [InlineData(Esquina.ArribaIzq)]
    [InlineData(Esquina.ArribaDer)]
    [InlineData(Esquina.AbajoDer)]
    [InlineData(Esquina.AbajoIzq)]
    public void Con_una_ocupa_toda_la_pantalla(Esquina e) => Assert.Equal(Area, Region(e, Con(e)));

    [Fact]
    public void Sin_ninguna_cada_esquina_es_la_suya() =>
        Assert.Equal(new Distribucion().Region(Esquina.AbajoDer, Area, Habitual, Modo.EnL), Region(Esquina.AbajoDer, Con()));

    [Theory]
    [InlineData(Modo.Molinete)]
    [InlineData(Modo.Columnas)]
    public void En_los_otros_modos_no_cambia(Modo modo) =>
        Assert.Equal(new Distribucion().Region(Esquina.ArribaIzq, Area, Habitual, modo), Region(Esquina.ArribaIzq, Con(Esquina.ArribaIzq), modo));

    [Fact]
    public void Con_tres_no_hay_linea_dentro_de_la_ventana_que_ocupa_la_fila()
    {
        var b = Barras.De(new Distribucion(), Area, Habitual, Modo.EnL, default, Con(Esquina.ArribaIzq, Esquina.ArribaDer, Esquina.AbajoIzq));
        Assert.Equal([Rectangle.FromLTRB(960, 0, 960, 250)], b.Where(x => x.Divisor == Divisor.CruceX).Select(x => x.Linea));
        Assert.Equal(2, b.Count(x => x.Divisor == Divisor.CruceY));
    }

    [Fact]
    public void Con_una_no_hay_lineas_entre_vecinas()
    {
        var b = Barras.De(new Distribucion(), Area, Habitual, Modo.EnL, default, Con(Esquina.AbajoDer));
        Assert.Equal(4, b.Count);
        Assert.All(b, x => Assert.Null(x.Divisor));
    }

    [Fact]
    public void Si_la_cruz_no_pasa_bajo_la_central_la_linea_entera_sigue_mientras_separe_algo()
    {
        var estrecha = new Rectangle(0, 258, 300, 516);
        var div = new Divisiones(0.5, 0.5, null, null);
        var tres = Barras.De(new Distribucion(), Area, estrecha, Modo.EnL, div, Con(Esquina.ArribaIzq, Esquina.ArribaDer, Esquina.AbajoIzq));
        Assert.Single(tres, x => x.Divisor == Divisor.CruceX);
        var filas = Barras.De(new Distribucion(), Area, estrecha, Modo.EnL, div, Con(Esquina.ArribaIzq, Esquina.AbajoIzq));
        Assert.DoesNotContain(filas, x => x.Divisor == Divisor.CruceX);
        Assert.Contains(filas, x => x.Divisor == Divisor.CruceY);
    }

    [Fact]
    public void Al_cerrar_una_vecina_la_de_al_lado_se_queda_su_sitio()
    {
        using var b = new Banco();
        var (_, esq) = b.Grupo();
        b.E.Cerrar(esq[3]); // abajo a la izquierda
        b.Eventos.Lanzar(TipoEvento.Destruye, esq[3]);
        b.Esperar();

        Assert.Equal(Abajo, b.E[esq[2]].Marco);
        Assert.Equal(Rectangle.FromLTRB(0, 0, 956, 512), b.E[esq[0]].Marco);
        Assert.Equal([Rectangle.FromLTRB(960, 0, 960, 250)], b.Consulta.Grupos().Single().Barras.Where(x => x.Divisor == Divisor.CruceX).Select(x => x.Linea));
    }
}
