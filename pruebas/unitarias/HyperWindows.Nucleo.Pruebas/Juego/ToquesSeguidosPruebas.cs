using HyperWindows.Nucleo.Juego;

namespace HyperWindows.Nucleo.Pruebas.Juego;

/// <summary>La sorpresa se abre con cinco toques seguidos en el icono.</summary>
public class ToquesSeguidosPruebas
{
    [Fact]
    public void Cinco_toques_seguidos_la_abren()
    {
        var t = new ToquesSeguidos();
        Assert.Equal([false, false, false, false, true], Enumerable.Range(0, 5).Select(i => t.Tocar(1000 + (i * 300))));
    }

    [Fact]
    public void Una_pausa_larga_vuelve_a_empezar()
    {
        var t = new ToquesSeguidos();
        t.Tocar(0);
        t.Tocar(300);
        t.Tocar(600);
        t.Tocar(900);
        Assert.False(t.Tocar(1601)); // 701 ms después: cuenta como el primero
        Assert.False(t.Tocar(1900));
        Assert.False(t.Tocar(2200));
        Assert.False(t.Tocar(2500));
        Assert.True(t.Tocar(3200)); // justo 700 ms: aún vale
    }

    [Fact]
    public void Despues_de_abrirla_hacen_falta_otros_cinco()
    {
        var t = new ToquesSeguidos(hacenFalta: 2);
        Assert.False(t.Tocar(0));
        Assert.True(t.Tocar(100));
        Assert.False(t.Tocar(200));
        Assert.True(t.Tocar(300));
    }

    [Fact]
    public void El_primer_toque_no_depende_de_la_hora()
    {
        var t = new ToquesSeguidos(hacenFalta: 1);
        Assert.True(t.Tocar(long.MinValue + 1));
        Assert.True(t.Tocar(0));
    }
}
