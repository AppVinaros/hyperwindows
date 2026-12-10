using HyperWindows.Nucleo.Geometria;
using HyperWindows.Nucleo.Plataforma;
using HyperWindows.Nucleo.Pruebas.Falsos;

namespace HyperWindows.Nucleo.Pruebas.Grupos;

/// <summary>Al activar una ventana del grupo, las demás suben con ella, como en los grupos de Windows.</summary>
public class JuntarPruebas
{
    [Fact]
    public void Al_activar_una_vecina_las_otras_suben_detras_de_ella()
    {
        using var b = new Banco();
        var (_, esq) = b.Grupo();
        var otra = b.E.Abrir(new Rectangle(300, 200, 900, 600)).H; // otra aplicación, por encima del grupo
        b.E.Traer(otra);
        b.Eventos.Lanzar(TipoEvento.PrimerPlano, otra);
        b.E.Traer(esq[2]);
        b.Eventos.Lanzar(TipoEvento.PrimerPlano, esq[2]);

        var pila = b.E.Apiladas.ToList();
        Assert.Equal(0, pila.IndexOf(esq[2]));
        Assert.All(esq, h => Assert.True(pila.IndexOf(h) < pila.IndexOf(otra)));
    }

    [Fact]
    public void Al_activar_la_central_suben_todas()
    {
        using var b = new Banco();
        var (c, esq) = b.Grupo();
        var otra = b.E.Abrir(new Rectangle(300, 200, 900, 600)).H;
        b.E.Traer(otra);
        b.Eventos.Lanzar(TipoEvento.PrimerPlano, otra);
        b.E.Traer(c);
        b.Eventos.Lanzar(TipoEvento.PrimerPlano, c);

        var pila = b.E.Apiladas.ToList();
        Assert.All(esq, h => Assert.True(pila.IndexOf(h) < pila.IndexOf(otra)));
    }

    [Fact]
    public void Las_minimizadas_no_se_suben()
    {
        using var b = new Banco();
        var (_, esq) = b.Grupo();
        var otra = b.E.Abrir(new Rectangle(300, 200, 900, 600)).H;
        b.E.Traer(otra);
        b.Eventos.Lanzar(TipoEvento.PrimerPlano, otra);
        b.E[esq[1]].Minimizada = true;
        b.E.Traer(esq[0]);
        b.Eventos.Lanzar(TipoEvento.PrimerPlano, esq[0]);

        var pila = b.E.Apiladas.ToList();
        Assert.True(pila.IndexOf(esq[1]) > pila.IndexOf(otra));
    }
}
