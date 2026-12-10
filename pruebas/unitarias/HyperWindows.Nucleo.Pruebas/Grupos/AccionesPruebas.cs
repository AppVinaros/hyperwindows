using HyperWindows.Nucleo.Geometria;
using HyperWindows.Nucleo.Grupos;
using HyperWindows.Nucleo.Plataforma;
using HyperWindows.Nucleo.Pruebas.Falsos;
using static HyperWindows.Nucleo.Geometria.Rectangulos;

namespace HyperWindows.Nucleo.Pruebas.Grupos;

/// <summary>Lo que el usuario pide a mano: el atajo, el panel de huecos, el menú de distribuciones y el tirador.</summary>
public class AccionesPruebas
{
    static readonly Pantalla Segundo = new("\\\\.\\DISPLAY2", new Rectangle(1920, 0, 1920, 1032));

    [Fact]
    public void El_atajo_centra_la_activa_con_las_de_alrededor()
    {
        using var b = new Banco(automatico: false);
        var (c, esq) = b.Cuatro();
        b.E.Traer(c);
        b.Acciones.Alternar();
        Assert.Equal(c, b.Sesion!.Centro);
        Assert.Equal(4, b.Sesion.Miembros.Count);
        Assert.Equal(b.Distribucion.Region(Esquina.AbajoIzq, b.Area, CentroHabitual(b.Area), Modo.EnL), b.E[esq[3]].Marco);
    }

    [Fact]
    public void El_atajo_lleva_al_centro_una_ventana_que_no_lo_estaba()
    {
        using var b = new Banco(automatico: false);
        b.Cuatro();
        var lado = b.E.Abrir(new Rectangle(1500, 700, 400, 300)).H;
        b.E.Traer(lado);
        b.Acciones.Alternar();
        Assert.Equal(lado, b.Sesion!.Centro);
        Assert.Equal(CentroHabitual(b.Area), b.E[lado].Marco);
    }

    [Fact]
    public void El_atajo_respeta_el_sitio_de_una_central_que_ya_deja_hueco()
    {
        using var b = new Banco(automatico: false);
        var (c, _) = b.Cuatro();
        var r = new Rectangle(600, 300, 800, 450);
        b.E[c].Marco = r;
        b.E.Traer(c);
        b.Acciones.Alternar();
        Assert.Equal(r, b.Sesion!.Libre);
    }

    [Fact]
    public void El_atajo_sobre_la_central_suelta_el_grupo()
    {
        using var b = new Banco(automatico: false);
        var (c, _) = b.Cuatro();
        b.E.Traer(c);
        b.Acciones.Alternar();
        b.Acciones.Alternar();
        Assert.Empty(b.Estado.Sesiones);
        Assert.Contains(c, b.Estado.Sueltas);
    }

    [Fact]
    public void El_atajo_sin_ventana_activa_usa_la_de_arriba()
    {
        using var b = new Banco(automatico: false);
        var (c, _) = b.Cuatro();
        b.E.ActivaAhora = 0;
        b.Acciones.Alternar();
        Assert.Equal(c, b.Sesion!.Centro);
    }

    [Fact]
    public void El_atajo_con_la_activa_minimizada_usa_la_de_arriba()
    {
        using var b = new Banco(automatico: false);
        var (c, _) = b.Cuatro();
        var min = b.E.Abrir(new Rectangle(0, 0, 100, 100), v => v.Minimizada = true).H;
        b.E.ActivaAhora = min;
        b.Acciones.Alternar();
        Assert.Equal(c, b.Sesion!.Centro);
    }

    [Fact]
    public void El_atajo_sin_ninguna_ventana_avisa()
    {
        using var b = new Banco(automatico: false);
        b.Acciones.Alternar();
        Assert.Equal(Acciones.AvisoSinVentana, Assert.Single(b.Avisos.Recibidos));
    }

    [Fact]
    public void El_atajo_sin_vecinas_avisa()
    {
        using var b = new Banco(automatico: false);
        var h = b.E.Abrir(new Rectangle(100, 100, 600, 400)).H;
        b.E.Traer(h);
        b.Acciones.Alternar();
        Assert.Equal(Acciones.AvisoSinVecinas, Assert.Single(b.Avisos.Recibidos));
        Assert.Empty(b.Estado.Sesiones);
    }

    [Fact]
    public void El_atajo_desmaximiza_la_central()
    {
        using var b = new Banco(automatico: false);
        var (c, _) = b.Cuatro();
        b.E[c].Maximizada = true;
        b.E.Traer(c);
        b.Acciones.Alternar();
        Assert.False(b.E[c].Maximizada);
        Assert.Single(b.Estado.Sesiones);
    }

    [Fact]
    public void El_atajo_sobre_otra_con_grupo_formado_le_cambia_el_sitio_a_la_central()
    {
        using var b = new Banco(automatico: false);
        var (c, esq) = b.Cuatro();
        b.E.Traer(c);
        b.Acciones.Alternar();
        b.E.Traer(esq[1]);
        b.Acciones.Alternar();
        Assert.Equal(esq[1], b.Sesion!.Centro);
        Assert.Equal(Esquina.ArribaDer, b.Sesion.Miembro(c)!.Esquina);
        Assert.Equal(CentroHabitual(b.Area), b.E[esq[1]].Marco);
        Assert.Contains((c, 0), b.E.Desfijadas);
    }

    [Fact]
    public void Una_de_fuera_al_centro_manda_la_central_a_la_esquina_con_menos()
    {
        using var b = new Banco(automatico: false);
        var (c, esq) = b.Cuatro();
        b.E.Traer(c);
        b.Acciones.Alternar();
        b.E.Cerrar(esq[2]);
        b.Sesion!.Miembros.Remove(b.Sesion.Miembro(esq[2])!);
        var nueva = b.E.Abrir(new Rectangle(100, 100, 300, 200)).H;
        b.Acciones.ColocarEn(nueva, b.E.Principal, Modo.EnL, null);
        Assert.Equal(nueva, b.Sesion.Centro);
        Assert.Equal(Esquina.AbajoDer, b.Sesion.Miembro(c)!.Esquina);
    }

    [Fact]
    public void Panel_en_una_esquina_sin_grupo_y_sin_central_la_lleva_a_su_cuadrante()
    {
        using var b = new Banco(automatico: false);
        var h = b.E.Abrir(new Rectangle(100, 100, 300, 200)).H;
        b.Acciones.ColocarEn(h, b.E.Principal, Modo.Molinete, Esquina.AbajoDer);
        Assert.Equal(Cuadrante(Esquina.AbajoDer, b.Area), b.E[h].Marco);
        b.Acciones.ColocarEn(h, b.E.Principal, Modo.EnL, Esquina.ArribaIzq);
        Assert.Equal(b.Distribucion.Region(Esquina.ArribaIzq, b.Area, CentroHabitual(b.Area), Modo.EnL), b.E[h].Marco);
        Assert.Empty(b.Estado.Sesiones);
    }

    [Fact]
    public void Panel_en_una_esquina_con_una_ventana_en_el_centro_forma_el_grupo()
    {
        using var b = new Banco(automatico: false);
        var c = b.E.Abrir(CentroHabitual(b.Area)).H;
        var h = b.E.Abrir(new Rectangle(100, 100, 300, 200)).H;
        b.Acciones.ColocarEn(h, b.E.Principal, Modo.EnL, Esquina.AbajoDer);
        Assert.Equal(c, b.Sesion!.Centro);
        Assert.Equal(Esquina.AbajoDer, b.Sesion.Miembro(h)!.Esquina);
    }

    [Fact]
    public void Panel_en_una_esquina_aunque_al_formar_le_toque_otra_acaba_en_la_pedida()
    {
        using var b = new Banco(automatico: false);
        var c = b.E.Abrir(CentroHabitual(b.Area)).H;
        b.E.Abrir(Cuadrante(Esquina.AbajoDer, b.Area));
        var h = b.E.Abrir(new Rectangle(100, 100, 300, 200)).H;
        b.Acciones.ColocarEn(h, b.E.Principal, Modo.EnL, Esquina.AbajoDer);
        Assert.Equal(c, b.Sesion!.Centro);
        Assert.Equal(Esquina.AbajoDer, b.Sesion.Miembro(h)!.Esquina);
    }

    [Fact]
    public void Panel_en_el_centro_sin_vecinas_solo_la_centra()
    {
        using var b = new Banco(automatico: false);
        var h = b.E.Abrir(new Rectangle(100, 100, 300, 200)).H;
        b.Acciones.ColocarEn(h, b.E.Principal, Modo.Columnas, null);
        Assert.Equal(new Rectangle(480, 0, 960, 1032), b.E[h].Marco);
        Assert.Empty(b.Estado.Sesiones);
    }

    [Fact]
    public void Panel_en_el_centro_con_vecinas_forma_el_grupo()
    {
        using var b = new Banco(automatico: false);
        b.Cuatro();
        var h = b.E.Abrir(new Rectangle(1500, 700, 300, 200)).H;
        b.Acciones.ColocarEn(h, b.E.Principal, Modo.Molinete, null);
        Assert.Equal(h, b.Sesion!.Centro);
        Assert.Equal(Modo.Molinete, b.Sesion.Modo);
    }

    [Fact]
    public void Panel_sobre_la_propia_central_la_recoloca_con_el_modo_pedido()
    {
        using var b = new Banco(automatico: false);
        var (c, _) = b.Cuatro();
        b.E.Traer(c);
        b.Acciones.Alternar();
        b.Acciones.ColocarEn(c, b.E.Principal, Modo.Columnas, null);
        Assert.Equal(Modo.Columnas, b.Sesion!.Modo);
        Assert.Equal(new Rectangle(480, 0, 960, 1032), b.E[c].Marco);
    }

    [Fact]
    public void Panel_una_del_grupo_a_otra_esquina_cambia_con_la_que_estaba()
    {
        using var b = new Banco(automatico: false);
        var (c, esq) = b.Cuatro();
        b.E.Traer(c);
        b.Acciones.Alternar();
        b.Acciones.ColocarEn(esq[0], b.E.Principal, Modo.EnL, Esquina.AbajoDer);
        Assert.Equal(Esquina.AbajoDer, b.Sesion!.Miembro(esq[0])!.Esquina);
        Assert.Equal(Esquina.ArribaIzq, b.Sesion.Miembro(esq[2])!.Esquina);
    }

    [Fact]
    public void Panel_una_de_fuera_a_una_esquina_ocupada_con_otra_libre_la_mueve_alli()
    {
        using var b = new Banco(automatico: false);
        var (c, esq) = b.Cuatro();
        b.E.Traer(c);
        b.Acciones.Alternar();
        b.Sesion!.Miembros.Remove(b.Sesion.Miembro(esq[3])!);
        var h = b.E.Abrir(new Rectangle(100, 100, 300, 200)).H;
        b.Acciones.ColocarEn(h, b.E.Principal, Modo.EnL, Esquina.ArribaIzq);
        Assert.Equal(Esquina.ArribaIzq, b.Sesion.Miembro(h)!.Esquina);
        Assert.Equal(Esquina.AbajoIzq, b.Sesion.Miembro(esq[0])!.Esquina);
    }

    [Fact]
    public void Panel_la_central_a_una_esquina_ocupada_se_cambia_con_ella()
    {
        using var b = new Banco(automatico: false);
        var (c, esq) = b.Cuatro();
        b.E.Traer(c);
        b.Acciones.Alternar();
        b.Acciones.ColocarEn(c, b.E.Principal, Modo.EnL, Esquina.ArribaDer);
        Assert.Equal(esq[1], b.Sesion!.Centro);
        Assert.Equal(Esquina.ArribaDer, b.Sesion.Miembro(c)!.Esquina);
    }

    [Fact]
    public void Panel_la_central_a_una_esquina_vacia_deshace_el_grupo()
    {
        using var b = new Banco(automatico: false);
        var (c, esq) = b.Cuatro();
        b.E.Traer(c);
        b.Acciones.Alternar();
        b.Sesion!.Miembros.Remove(b.Sesion.Miembro(esq[1])!);
        b.Acciones.ColocarEn(c, b.E.Principal, Modo.EnL, Esquina.ArribaDer);
        Assert.Empty(b.Estado.Sesiones);
        Assert.Equal(Cuadrante(Esquina.ArribaDer, b.Area), b.E[c].Marco);
    }

    [Fact]
    public void Panel_en_otro_monitor_la_saca_de_su_grupo()
    {
        using var b = new Banco(automatico: false);
        b.E.Monitores.Add(Segundo);
        var (c, esq) = b.Cuatro();
        b.E.Traer(c);
        b.Acciones.Alternar();
        b.Acciones.ColocarEn(esq[0], Segundo, Modo.EnL, Esquina.ArribaIzq);
        Assert.Null(b.Estado.DeMonitor(b.E.Principal.Nombre)!.Miembro(esq[0]));
        Assert.Equal(Segundo.Area.Location, b.E[esq[0]].Marco.Location);

        b.Acciones.ColocarEn(c, Segundo, Modo.EnL, null);
        Assert.Null(b.Estado.DeMonitor(b.E.Principal.Nombre));
    }

    [Fact]
    public void Panel_con_una_ventana_que_no_se_gestiona_no_hace_nada()
    {
        using var b = new Banco(automatico: false);
        var h = b.E.Abrir(new Rectangle(100, 100, 300, 200), v => v.Gestionable = false).H;
        b.Acciones.ColocarEn(h, b.E.Principal, Modo.EnL, Esquina.ArribaIzq);
        b.Acciones.Elegir(h, Modo.EnL);
        Assert.Empty(b.E.Movimientos);
    }

    [Fact]
    public void Elegir_distribucion_sin_grupo_forma_uno_con_ese_modo()
    {
        using var b = new Banco(automatico: false);
        var (c, _) = b.Cuatro();
        b.Acciones.Elegir(c, Modo.Columnas);
        Assert.Equal(Modo.Columnas, b.Sesion!.Modo);
    }

    [Fact]
    public void Elegir_la_misma_distribucion_suelta_el_grupo()
    {
        using var b = new Banco(automatico: false);
        var (c, _) = b.Cuatro();
        b.Acciones.Elegir(c, Modo.Molinete);
        b.Acciones.Elegir(c, Modo.Molinete);
        Assert.Empty(b.Estado.Sesiones);
        Assert.Contains(c, b.Estado.Sueltas);
    }

    [Fact]
    public void Elegir_otra_distribucion_cambia_el_grupo()
    {
        using var b = new Banco(automatico: false);
        var (c, esq) = b.Cuatro();
        b.Acciones.Elegir(c, Modo.Molinete);
        b.Acciones.Elegir(c, Modo.EnL);
        Assert.Equal(Modo.EnL, b.Sesion!.Modo);
        Assert.Equal(b.Distribucion.Region(Esquina.ArribaIzq, b.Area, CentroHabitual(b.Area), Modo.EnL), b.E[esq[0]].Marco);
    }

    [Fact]
    public void Elegir_la_misma_con_la_central_maximizada_la_recoloca()
    {
        using var b = new Banco(automatico: false);
        var (c, _) = b.Cuatro();
        b.Acciones.Elegir(c, Modo.EnL);
        b.E[c].Maximizada = true;
        b.Acciones.Elegir(c, Modo.EnL);
        Assert.False(b.E[c].Maximizada);
        Assert.Single(b.Estado.Sesiones);
    }

    [Fact]
    public void Elegir_en_otra_ventana_con_grupo_la_hace_central_con_ese_modo()
    {
        using var b = new Banco(automatico: false);
        var (c, esq) = b.Cuatro();
        b.Acciones.Elegir(c, Modo.EnL);
        b.Acciones.Elegir(esq[0], Modo.Columnas);
        Assert.Equal(esq[0], b.Sesion!.Centro);
        Assert.Equal(Modo.Columnas, b.Sesion.Modo);
    }

    [Fact]
    public void El_tirador_estira_la_central_y_al_soltar_se_recolocan_las_demas()
    {
        using var b = new Banco(automatico: false);
        var (c, esq) = b.Cuatro();
        b.E.Traer(c);
        b.Acciones.Alternar();
        var inicio = b.E[c].Marco;
        b.Acciones.EmpezarEstirar(c);
        Assert.Equal(c, b.Estado.Moviendo);
        var n = b.Acciones.Estirar(c, inicio, Borde.Der, 100);
        Assert.Equal(inicio with { Width = inicio.Width + 100 }, n);
        Assert.Equal(n, b.E[c].Marco);
        int movidas = b.E.Movimientos.Count;
        Assert.Equal(n, b.Acciones.Estirar(c, inicio, Borde.Der, 100));
        Assert.Equal(movidas, b.E.Movimientos.Count); // ya está ahí

        b.Acciones.TerminarEstirar(c);
        Assert.Equal(0, b.Estado.Moviendo);
        Assert.True(b.Temporizador.EnMarcha);
        b.Esperar();
        Assert.Equal(n, b.Sesion!.Libre);
        Assert.Equal(b.Distribucion.Region(Esquina.ArribaDer, b.Area, n, Modo.EnL), b.E[esq[1]].Marco);
    }

    [Fact]
    public void El_tirador_sin_grupo_no_hace_nada()
    {
        using var b = new Banco(automatico: false);
        var h = b.E.Abrir(new Rectangle(100, 100, 300, 200)).H;
        Assert.Equal(Rectangle.Empty, b.Acciones.Estirar(h, new Rectangle(100, 100, 300, 200), Borde.Izq, 10));
        Assert.Empty(b.E.Movimientos);
    }

    [Fact]
    public void El_tirador_con_el_monitor_desconectado_no_hace_nada()
    {
        using var b = new Banco(automatico: false);
        var (c, _) = b.Cuatro();
        b.E.Traer(c);
        b.Acciones.Alternar();
        b.E.Monitores[0] = b.E.Principal with { Nombre = "DISPLAY9" };
        Assert.Equal(Rectangle.Empty, b.Acciones.Estirar(c, b.E[c].Marco, Borde.Izq, 10));
    }
}

/// <summary>Las respuestas para la guía, el panel y el tirador.</summary>
public class ConsultaGruposPruebas
{
    [Fact]
    public void Sin_grupo_la_estructura_es_la_habitual()
    {
        using var b = new Banco(Modo.Molinete, automatico: false);
        Assert.Equal(new Estructura(Modo.Molinete, CentroHabitual(b.Area), false, false), b.Consulta.Estructura(b.E.Principal, 1));
        Assert.Null(b.Consulta.SitioDe(1));
        Assert.Empty(b.Consulta.Grupos());
        Assert.Equal(0, b.Consulta.Colocadas);
    }

    [Fact]
    public void Con_grupo_la_estructura_es_la_del_grupo()
    {
        using var b = new Banco(Modo.Columnas);
        var (c, esq) = b.Grupo();
        Assert.Equal(new Estructura(Modo.Columnas, new Rectangle(480, 0, 960, 1032), true, true), b.Consulta.Estructura(b.E.Principal, c));
        Assert.Equal(new Estructura(Modo.Columnas, new Rectangle(480, 0, 960, 1032), true, false), b.Consulta.Estructura(b.E.Principal, esq[0]));
        Assert.False(b.Consulta.Estructura(b.E.Principal, 12345).DelGrupo);
    }

    [Fact]
    public void Con_el_grupo_a_medias_no_se_guia()
    {
        using var b = new Banco();
        var (_, esq) = b.Grupo();
        b.Sesion!.Miembros.RemoveAt(3);
        Assert.False(b.Consulta.Estructura(b.E.Principal, esq[0]).DelGrupo);
    }

    [Fact]
    public void Sitio_de_cada_ventana()
    {
        using var b = new Banco();
        var (c, esq) = b.Grupo();
        var central = b.Consulta.SitioDe(c)!.Value;
        Assert.Equal((Modo.EnL, (Esquina?)null, 4), (central.Modo, central.Esquina, central.Vecinas));
        Assert.Equal(4, central.Ocupadas!.Count);
        Assert.Equal(Esquina.AbajoDer, b.Consulta.SitioDe(esq[2])!.Value.Esquina);
        Assert.Null(b.Consulta.SitioDe(777));
    }

    [Fact]
    public void Grupos_visibles_con_su_fondo()
    {
        using var b = new Banco();
        var (c, esq) = b.Grupo();
        var g = Assert.Single(b.Consulta.Grupos());
        Assert.Equal(c, g.Centro);
        Assert.Equal(Modo.EnL, g.Modo);
        Assert.True(g.Ventanas.SetEquals([.. esq, b.Fondos.Creados[0].Ventana]));
    }

    [Fact]
    public void En_molinete_el_grupo_tambien_lleva_la_plancha()
    {
        using var b = new Banco(Modo.Molinete);
        var (_, esq) = b.Grupo();
        var ventanas = Assert.Single(b.Consulta.Grupos()).Ventanas;
        Assert.Equal(5, ventanas.Count);
        Assert.True(ventanas.IsSupersetOf(esq));
        Assert.DoesNotContain(0, ventanas);
    }
}
