using HyperWindows.Nucleo.Geometria;
using HyperWindows.Nucleo.Grupos;
using HyperWindows.Nucleo.Pruebas.Falsos;
using static HyperWindows.Nucleo.Geometria.Rectangulos;

namespace HyperWindows.Nucleo.Pruebas.Grupos;

/// <summary>Cada ventana del grupo lleva apuntado adónde vuelve, por si el programa se cierra de golpe.</summary>
public class VueltasPruebas
{
    [Fact]
    public void Al_formar_el_grupo_cada_vecina_apunta_su_sitio_de_antes()
    {
        using var b = new Banco();
        var (c, esq) = b.Grupo();

        Assert.Equal(4, b.E.Vueltas.Count);
        foreach (var (h, e) in esq.Zip(Esquinas.Todas))
        {
            Assert.Equal(Cuadrante(e, b.Area), b.E.Vueltas[h]);
        }

        Assert.False(b.E.Vueltas.ContainsKey(c)); // en L la central no cambia de tamaño
    }

    [Fact]
    public void Al_soltar_el_grupo_se_borra()
    {
        using var b = new Banco();
        b.Grupo();
        b.Acciones.Alternar();

        Assert.Empty(b.E.Vueltas);
    }

    [Fact]
    public void Al_cambiar_de_esquina_se_cambia_tambien()
    {
        using var b = new Banco();
        var (_, esq) = b.Grupo();
        b.Guia.Proximo = new Destino(b.E.Principal, Modo.EnL, Esquina.ArribaDer);
        b.Arrastrar(esq[0], b.E[esq[0]].Marco with { X = 1000, Y = 30 });

        Assert.Equal(Cuadrante(Esquina.ArribaDer, b.Area), b.E.Vueltas[esq[0]]);
        Assert.Equal(Cuadrante(Esquina.ArribaIzq, b.Area), b.E.Vueltas[esq[1]]);
    }

    [Fact]
    public void En_columnas_la_central_vuelve_a_su_alto()
    {
        using var b = new Banco(Modo.Columnas);
        var (c, _) = b.Grupo();

        Assert.Equal(b.Sesion!.Libre, b.E.Vueltas[c]);
    }

    [Fact]
    public void Si_una_ventana_se_cierra_no_se_le_escribe()
    {
        using var b = new Banco();
        var (_, esq) = b.Grupo();
        b.E.Cerrar(esq[0]);
        b.Esperar();
        b.Acciones.Alternar();

        Assert.True(b.E.Vueltas.ContainsKey(esq[0])); // ya no existe: no se toca
        Assert.Single(b.E.Vueltas);
    }
}
