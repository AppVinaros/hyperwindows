using HyperWindows.Nucleo.Geometria;
using HyperWindows.Nucleo.Grupos;
using HyperWindows.Nucleo.Plataforma;
using HyperWindows.Nucleo.Pruebas.Falsos;

namespace HyperWindows.Nucleo.Pruebas.Grupos;

/// <summary>Qué ventanas cuentan como vecinas: las que se ven de verdad, en el mismo monitor y no tapadas.</summary>
public class VecindarioPruebas
{
    static readonly Rectangle Ventana = new(1000, 500, 100, 100);

    [Fact]
    public void Sin_nada_encima_se_ven_los_cien_puntos()
    {
        Assert.Equal(100, Vecindario.Vistos(Ventana, []));
    }

    [Theory]
    [InlineData(1000, 500, 30, 100, 70)]  // tapadas las tres primeras columnas
    [InlineData(1000, 500, 100, 20, 80)]  // tapadas las dos primeras filas
    [InlineData(1070, 580, 30, 20, 94)]   // tapada la esquina de abajo a la derecha: 3 × 2 puntos
    [InlineData(1000, 500, 100, 100, 0)]
    [InlineData(0, 0, 100, 100, 100)]     // lejos: no tapa nada
    public void Cuenta_los_puntos_de_la_rejilla_que_no_tapa_nadie(int x, int y, int w, int h, int vistos)
    {
        Assert.Equal(vistos, Vecindario.Vistos(Ventana, [new Rectangle(x, y, w, h)]));
    }

    [Fact]
    public void Cuenta_justo_desde_el_treinta_por_ciento_visto()
    {
        using var b = new Banco(automatico: false);
        var debajo = b.E.Abrir(new Rectangle(100, 100, 1000, 500)).H;
        b.E.Abrir(new Rectangle(100, 100, 700, 500)); // deja ver tres columnas de diez
        var centro = b.E.Abrir(new Rectangle(1300, 700, 100, 100)).H;
        Assert.Contains(debajo, b.Vecindario.Vecinas(centro, b.E.Principal).Keys);
    }

    [Fact]
    public void Con_menos_del_treinta_por_ciento_visto_no_cuenta()
    {
        using var b = new Banco(automatico: false);
        var debajo = b.E.Abrir(new Rectangle(100, 100, 1000, 500)).H;
        b.E.Abrir(new Rectangle(100, 100, 800, 500));
        var centro = b.E.Abrir(new Rectangle(1300, 700, 100, 100)).H;
        Assert.DoesNotContain(debajo, b.Vecindario.Vecinas(centro, b.E.Principal).Keys);
    }

    [Fact]
    public void Una_maximizada_tapa_todo_lo_de_debajo_y_no_cuenta_ella_misma()
    {
        using var b = new Banco(automatico: false);
        var debajo = b.E.Abrir(new Rectangle(1500, 700, 300, 300)).H;
        var max = b.E.Abrir(b.Area, v => v.Maximizada = true).H;
        var encima = b.E.Abrir(new Rectangle(0, 0, 300, 300)).H;
        var centro = b.E.Abrir(new Rectangle(700, 300, 500, 400)).H;
        var v = b.Vecindario.Vecinas(centro, b.E.Principal);
        Assert.Equal([encima], v.Keys);
        Assert.DoesNotContain(max, v.Keys);
        Assert.DoesNotContain(debajo, v.Keys);
    }

    [Fact]
    public void Las_de_otro_monitor_no_son_vecinas()
    {
        using var b = new Banco(automatico: false);
        b.E.Monitores.Add(new Pantalla("\\\\.\\DISPLAY2", new Rectangle(1920, 0, 1920, 1032)));
        var otra = b.E.Abrir(new Rectangle(2000, 100, 300, 300)).H;
        var centro = b.E.Abrir(new Rectangle(700, 300, 500, 400)).H;
        Assert.DoesNotContain(otra, b.Vecindario.Vecinas(centro, b.E.Principal).Keys);
    }

    [Fact]
    public void Busca_una_central_en_el_medio_que_no_este_maximizada_ni_excluida()
    {
        using var b = new Banco(automatico: false);
        var medio = Rectangulos.CentroHabitual(b.Area);
        var buena = b.E.Abrir(medio).H;
        var max = b.E.Abrir(medio, v => v.Maximizada = true).H;
        Assert.Equal(buena, b.Vecindario.CentroEn(b.E.Principal, 0));
        Assert.Equal(0, b.Vecindario.CentroEn(b.E.Principal, buena));
        Assert.NotEqual(max, b.Vecindario.CentroEn(b.E.Principal, buena));
    }

    [Fact]
    public void La_central_de_otro_monitor_no_sirve()
    {
        using var b = new Banco(automatico: false);
        var segundo = new Pantalla("\\\\.\\DISPLAY2", new Rectangle(1920, 0, 1920, 1032));
        b.E.Monitores.Add(segundo);
        b.E.Abrir(Rectangulos.CentroHabitual(b.Area));
        Assert.Equal(0, b.Vecindario.CentroEn(segundo, 0));
    }

    [Fact]
    public void Si_la_central_se_esconde_el_grupo_se_deshace()
    {
        using var b = new Banco();
        var (c, _) = b.Grupo();
        b.E[c].Visible = false;
        b.Eventos.Lanzar(TipoEvento.Esconde, c);
        b.Esperar();
        Assert.Empty(b.Estado.Sesiones);
    }

    [Fact]
    public void Si_la_central_se_maximiza_el_grupo_espera_sin_deshacerse()
    {
        using var b = new Banco();
        var (c, _) = b.Grupo();
        b.E[c].Maximizada = true;
        b.E[c].Marco = b.Area;
        b.Eventos.Lanzar(TipoEvento.Ubicacion, c);
        b.Esperar();
        Assert.Equal(c, b.Sesion!.Centro);
    }
}
