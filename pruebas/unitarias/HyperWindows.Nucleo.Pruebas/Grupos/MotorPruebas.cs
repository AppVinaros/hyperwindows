using HyperWindows.Nucleo.Geometria;
using HyperWindows.Nucleo.Grupos;
using HyperWindows.Nucleo.Plataforma;
using HyperWindows.Nucleo.Pruebas.Falsos;
using static HyperWindows.Nucleo.Geometria.Rectangulos;

namespace HyperWindows.Nucleo.Pruebas.Grupos;

/// <summary>El motor entero, sobre un escritorio simulado de 1920×1032.</summary>
public class MotorPruebas
{
    static Rectangle Region(Banco b, Esquina e, Rectangle? centro = null, Modo modo = Modo.EnL) =>
        b.Distribucion.Region(e, b.Area, centro ?? CentroHabitual(b.Area), modo);

    [Fact]
    public void Al_arrancar_limpia_los_restos_y_escucha()
    {
        using var b = new Banco();
        Assert.True(b.E.Limpiado);
        Assert.True(b.Eventos.TieneOyentes);
        Assert.True(b.Temporizador.TieneOyentes);
    }

    [Fact]
    public void Con_una_en_cada_esquina_y_otra_en_el_centro_se_forma_el_grupo_en_L()
    {
        using var b = new Banco();
        var (c, esq) = b.Grupo();
        var s = Assert.Single(b.Estado.Sesiones);
        Assert.Equal(c, s.Centro);
        for (int i = 0; i < 4; i++)
        {
            Assert.Equal(Region(b, (Esquina)i), b.E[esq[i]].Marco);
            Assert.Equal((Esquina)i, s.Miembro(esq[i])!.Esquina);
            Assert.Equal((c, 8), b.E.Marcas[esq[i]]);
            Assert.Equal(b.Distribucion.Hueco(CentroHabitual(b.Area)), b.E.Recortes[esq[i]]);
        }

        Assert.Contains(c, b.E.Fijadas);
        var fondo = Assert.Single(b.Fondos.Creados);
        var ultimo = fondo.Ultimo!.Value;
        Assert.Equal(4, ultimo.Vecinas.Count);
        Assert.True(ultimo.Entero);
        Assert.Equal(5, b.Consulta.Colocadas);
    }

    [Fact]
    public void Sin_modo_automatico_no_se_forma_solo()
    {
        using var b = new Banco(automatico: false);
        b.Grupo();
        Assert.Empty(b.Estado.Sesiones);
        Assert.Empty(b.E.Movimientos);
    }

    [Fact]
    public void Si_falta_una_esquina_no_se_forma()
    {
        using var b = new Banco();
        var (c, esq) = b.Cuatro();
        b.E.Cerrar(esq[2]);
        b.E.Traer(c);
        b.Eventos.Lanzar(TipoEvento.PrimerPlano, c);
        b.Esperar();
        Assert.Empty(b.Estado.Sesiones);
    }

    [Fact]
    public void Una_ventana_tapada_no_cuenta_como_esquina()
    {
        using var b = new Banco();
        var (c, esq) = b.Cuatro();
        b.E.Abrir(new Rectangle(0, 0, 1000, 600)); // tapa la de arriba a la izquierda
        b.E.Traer(c);
        b.Eventos.Lanzar(TipoEvento.PrimerPlano, c);
        b.Esperar();
        Assert.DoesNotContain(b.Estado.Sesiones, s => s.Miembro(esq[0]) != null);
    }

    [Fact]
    public void Lo_que_hay_detras_de_una_maximizada_no_se_toca()
    {
        using var b = new Banco();
        var (c, _) = b.Cuatro();
        b.E.Abrir(b.Area, v => v.Maximizada = true);
        b.E.Traer(c);
        b.Eventos.Lanzar(TipoEvento.PrimerPlano, c);
        b.Esperar();
        Assert.Empty(b.Estado.Sesiones);
    }

    [Fact]
    public void Una_ventana_que_no_deja_sitio_no_hace_de_central()
    {
        using var b = new Banco();
        var (c, _) = b.Cuatro();
        b.E[c].Marco = new Rectangle(100, 100, 1720, 832);
        b.E.Traer(c);
        b.Eventos.Lanzar(TipoEvento.PrimerPlano, c);
        b.Esperar();
        Assert.Empty(b.Estado.Sesiones);
    }

    [Fact]
    public void Una_ventana_fuera_del_centro_solo_vale_si_la_ha_recuperado_el_usuario()
    {
        using var b = new Banco();
        var (c, _) = b.Cuatro();
        var lado = new Rectangle(1300, 200, 500, 400);
        b.E[c].Marco = lado;
        b.E.Traer(c);
        b.Eventos.Lanzar(TipoEvento.PrimerPlano, c);
        b.Esperar();
        Assert.Empty(b.Estado.Sesiones);

        b.Eventos.Lanzar(TipoEvento.Restaura, c); // vuelve de estar minimizada
        b.Esperar();
        Assert.Single(b.Estado.Sesiones);
    }

    [Fact]
    public void Solo_se_mira_al_soltar_no_mientras_se_arrastra()
    {
        using var b = new Banco();
        var (c, esq) = b.Grupo();
        b.Eventos.Lanzar(TipoEvento.EmpiezaMover, esq[0]);
        b.E[esq[0]].Marco = Region(b, Esquina.ArribaDer);
        b.Temporizador.Reprogramar();
        b.Reloj.Milisegundos += 1000;
        b.Temporizador.Vencer();
        Assert.Equal(Esquina.ArribaIzq, b.Sesion!.Miembro(esq[0])!.Esquina);
        Assert.True(b.Temporizador.EnMarcha);
        Assert.False(b.E.Recortes.ContainsKey(esq[0])); // la que se arrastra va entera
        Assert.Contains((c, esq[0]), b.E.Desfijadas);
    }

    [Fact]
    public void Arrastrar_una_a_otra_esquina_las_cambia_de_sitio()
    {
        using var b = new Banco();
        var (_, esq) = b.Grupo();
        var r = b.E[esq[0]].Marco;
        b.Guia.Proximo = new Destino(b.E.Principal, Modo.EnL, Esquina.ArribaDer); // con Mayús
        b.Arrastrar(esq[0], r with { X = 1000, Y = 30 });
        Assert.Equal(Region(b, Esquina.ArribaDer), b.E[esq[0]].Marco);
        Assert.Equal(Region(b, Esquina.ArribaIzq), b.E[esq[1]].Marco);
        Assert.Equal(Cuadrante(Esquina.ArribaDer, b.Area), b.Sesion!.Miembro(esq[0])!.Original);
        Assert.Equal(Cuadrante(Esquina.ArribaIzq, b.Area), b.Sesion.Miembro(esq[1])!.Original);
    }

    [Fact]
    public void Moverla_un_poco_la_devuelve_a_su_sitio()
    {
        using var b = new Banco();
        var (_, esq) = b.Grupo();
        var r = b.E[esq[0]].Marco;
        b.Arrastrar(esq[0], r with { X = 40 });
        Assert.Equal(r, b.E[esq[0]].Marco);
    }

    [Fact]
    public void Arrastrada_sin_Mayus_se_queda_donde_se_suelta_y_sale_del_grupo()
    {
        using var b = new Banco();
        var (_, esq) = b.Grupo();
        var r = b.E[esq[2]].Marco with { X = 500, Y = 300 };
        b.Arrastrar(esq[2], r);
        Assert.Equal(r, b.E[esq[2]].Marco);
        Assert.Null(b.Sesion!.Miembro(esq[2]));
        Assert.Equal(3, b.Sesion.Miembros.Count);
    }

    [Fact]
    public void Al_minimizar_la_central_vuelven_a_sus_esquinas_y_al_recuperarla_se_adaptan()
    {
        using var b = new Banco();
        var (c, esq) = b.Grupo();
        b.E[c].Minimizada = true;
        b.Eventos.Lanzar(TipoEvento.Minimiza, c);
        b.Esperar();
        Assert.Empty(b.Estado.Sesiones);
        for (int i = 0; i < 4; i++)
        {
            Assert.Equal(Cuadrante((Esquina)i, b.Area), b.E[esq[i]].Marco);
        }

        Assert.Empty(b.E.Recortes);
        Assert.Empty(b.E.Marcas);
        Assert.DoesNotContain(c, b.E.Fijadas);
        Assert.True(b.Fondos.Creados[0].Liberado);

        b.E[c].Minimizada = false;
        b.Eventos.Lanzar(TipoEvento.Restaura, c);
        b.Esperar();
        Assert.Single(b.Estado.Sesiones);
    }

    [Fact]
    public void Al_cerrar_la_central_se_suelta_el_grupo()
    {
        using var b = new Banco();
        var (c, esq) = b.Grupo();
        b.E.Cerrar(c);
        b.Eventos.Lanzar(TipoEvento.Destruye, c);
        b.Esperar();
        Assert.Empty(b.Estado.Sesiones);
        Assert.Equal(Cuadrante(Esquina.AbajoIzq, b.Area), b.E[esq[3]].Marco);
    }

    [Fact]
    public void Si_se_cierran_todas_las_de_alrededor_no_queda_grupo()
    {
        using var b = new Banco();
        var (c, esq) = b.Grupo();
        foreach (var h in esq)
        {
            b.E.Cerrar(h);
        }

        b.Eventos.Lanzar(TipoEvento.Destruye, esq[0]);
        b.Esperar();
        Assert.Empty(b.Estado.Sesiones);
        Assert.DoesNotContain(c, b.E.Fijadas);
    }

    [Fact]
    public void Una_que_se_cierra_sale_del_grupo_y_las_demas_siguen()
    {
        using var b = new Banco();
        var (_, esq) = b.Grupo();
        b.E[esq[1]].Visible = false;
        b.Eventos.Lanzar(TipoEvento.Esconde, esq[1]);
        b.Esperar();
        Assert.Equal(3, b.Sesion!.Miembros.Count);
    }

    [Fact]
    public void Una_que_se_lleva_a_otro_monitor_sale_del_grupo()
    {
        using var b = new Banco();
        b.E.Monitores.Add(new Pantalla("\\\\.\\DISPLAY2", new Rectangle(1920, 0, 1920, 1032)));
        var (_, esq) = b.Grupo();
        b.Arrastrar(esq[1], new Rectangle(2500, 100, 800, 500));
        Assert.Null(b.Sesion!.Miembro(esq[1]));
        Assert.Equal(new Rectangle(2500, 100, 800, 500), b.E[esq[1]].Marco);
    }

    [Fact]
    public void Si_se_desconecta_el_monitor_se_olvida_el_grupo_sin_mover_nada()
    {
        using var b = new Banco();
        b.E.Monitores.Add(new Pantalla("\\\\.\\DISPLAY2", new Rectangle(1920, 0, 1920, 1032)));
        var (c, _) = b.Grupo();
        int movidas = b.E.Movimientos.Count;
        b.E.Monitores.RemoveAt(0);
        b.Eventos.Lanzar(TipoEvento.Ubicacion, c);
        b.Esperar();
        Assert.Empty(b.Estado.Sesiones);
        Assert.Equal(movidas, b.E.Movimientos.Count);
        Assert.True(b.Fondos.Creados[0].Liberado);
    }

    [Fact]
    public void En_L_la_central_puede_ir_a_cualquier_sitio_y_las_demas_la_siguen()
    {
        using var b = new Banco();
        var (c, esq) = b.Grupo();
        var nueva = new Rectangle(600, 200, 960, 516);
        b.Arrastrar(c, nueva);
        Assert.Equal(nueva, b.Sesion!.Libre);
        Assert.Equal(Rectangle.FromLTRB(0, 0, 1076, 454), b.E[esq[0]].Marco);
        Assert.Equal(Rectangle.FromLTRB(1084, 462, 1920, 1032), b.E[esq[2]].Marco);
        Assert.Equal(b.Distribucion.Hueco(nueva), b.E.Recortes[esq[0]]);
    }

    [Fact]
    public void En_L_pegada_a_un_lado_las_demas_se_reparten_lo_que_queda()
    {
        using var b = new Banco();
        var (c, _) = b.Grupo();
        var r = new Rectangle(0, 0, 700, 1032);
        b.Arrastrar(c, r);
        Assert.Equal(r, b.Sesion!.Libre);
        Assert.True(b.Distribucion.CabeEnL(b.Area, r));
    }

    [Fact]
    public void En_L_en_la_zona_central_sigue_siendo_central_aunque_sea_enorme()
    {
        using var b = new Banco();
        var (c, _) = b.Grupo();
        b.Arrastrar(c, new Rectangle(0, 0, 1900, 1000));
        Assert.Single(b.Estado.Sesiones);
    }

    [Fact]
    public void En_molinete_al_sacar_la_central_del_centro_se_suelta()
    {
        using var b = new Banco(Modo.Molinete);
        var (c, esq) = b.Grupo();
        var r = b.E[c].Marco;
        b.Arrastrar(c, r with { X = 0, Y = 20 });
        Assert.Empty(b.Estado.Sesiones);
        Assert.Equal(Cuadrante(Esquina.AbajoDer, b.Area), b.E[esq[2]].Marco);
    }

    [Fact]
    public void En_molinete_estirar_la_central_sigue_siendo_central()
    {
        using var b = new Banco(Modo.Molinete);
        var (c, esq) = b.Grupo();
        var r = new Rectangle(560, 200, 700, 600);
        b.Arrastrar(c, r);
        Assert.Equal(r, b.Sesion!.Libre);
        Assert.Equal(Region(b, Esquina.ArribaIzq, r, Modo.Molinete), b.E[esq[0]].Marco);
        Assert.Single(b.Fondos.Creados); // separaciones y contornos también en molinete
        Assert.Empty(b.E.Recortes);
    }

    [Fact]
    public void En_molinete_pegarla_al_borde_la_suelta_aunque_cambie_de_tamano()
    {
        using var b = new Banco(Modo.Molinete);
        var (c, _) = b.Grupo();
        b.Arrastrar(c, new Rectangle(0, 100, 700, 600));
        Assert.Empty(b.Estado.Sesiones);
    }

    [Fact]
    public void En_molinete_llevarla_a_otro_monitor_la_suelta()
    {
        using var b = new Banco(Modo.Molinete);
        b.E.Monitores.Add(new Pantalla("\\\\.\\DISPLAY2", new Rectangle(1920, 0, 1920, 1032)));
        var (c, _) = b.Grupo();
        b.Arrastrar(c, new Rectangle(2400, 258, 960, 516));
        Assert.DoesNotContain(b.Estado.Sesiones, s => s.Monitor == "\\\\.\\DISPLAY1");
    }

    [Fact]
    public void En_columnas_la_central_ocupa_todo_el_alto_y_al_soltar_recupera_el_suyo()
    {
        using var b = new Banco(Modo.Columnas);
        var (c, _) = b.Grupo();
        Assert.Equal(new Rectangle(480, 0, 960, 1032), b.E[c].Marco);
        b.Acciones.Alternar();
        Assert.Equal(CentroHabitual(b.Area), b.E[c].Marco);
    }

    [Fact]
    public void En_columnas_moverla_de_lado_cambia_solo_las_columnas()
    {
        using var b = new Banco(Modo.Columnas);
        var (c, _) = b.Grupo();
        var r = b.E[c].Marco;
        b.Arrastrar(c, r with { X = 400, Width = 900 });
        Assert.Equal(new Rectangle(400, 258, 900, 516), b.Sesion!.Libre);
        Assert.Equal(new Rectangle(400, 0, 900, 1032), b.E[c].Marco);
    }

    [Fact]
    public void Con_el_grupo_a_medias_lo_que_se_acopla_con_Windows_se_respeta()
    {
        using var b = new Banco();
        var (c, esq) = b.Grupo();
        b.E.Cerrar(esq[3]);
        b.Eventos.Lanzar(TipoEvento.Destruye, esq[3]);
        b.Esperar();
        Assert.True(b.Sesion!.Incompleta);

        var mitad = new Rectangle(0, 0, 960, 1032);
        b.E[esq[0]].Acoplada = true;
        b.Arrastrar(esq[0], mitad);
        Assert.Null(b.Sesion!.Miembro(esq[0]));
        Assert.Equal(mitad, b.E[esq[0]].Marco);
        Assert.Contains(esq[0], b.Estado.Sueltas);

        b.E[c].Acoplada = true;
        b.Arrastrar(c, new Rectangle(960, 0, 960, 1032));
        Assert.Empty(b.Estado.Sesiones);
        Assert.Contains(c, b.Estado.Sueltas);
    }

    [Fact]
    public void Con_el_grupo_a_medias_lo_que_se_lleva_a_mano_se_queda_donde_se_suelta()
    {
        using var b = new Banco();
        var (_, esq) = b.Grupo();
        b.E.Cerrar(esq[3]);
        b.Eventos.Lanzar(TipoEvento.Destruye, esq[3]);
        b.Esperar();
        var r = new Rectangle(50, 50, 700, 400);
        b.Arrastrar(esq[0], r);
        Assert.Equal(r, b.E[esq[0]].Marco);
        Assert.Null(b.Sesion!.Miembro(esq[0]));
    }

    [Fact]
    public void Una_soltada_a_proposito_no_se_vuelve_a_coger_hasta_que_se_lleve_al_centro_con_Mayus()
    {
        using var b = new Banco();
        var (c, _) = b.Grupo();
        b.Acciones.Alternar(); // la central es la activa: se suelta
        Assert.Empty(b.Estado.Sesiones);
        Assert.Contains(c, b.Estado.Sueltas);

        b.Eventos.Lanzar(TipoEvento.PrimerPlano, c);
        b.Esperar();
        Assert.Empty(b.Estado.Sesiones);

        b.Arrastrar(c, new Rectangle(0, 0, 400, 300));
        Assert.Empty(b.Estado.Sesiones);

        b.Arrastrar(c, CentroHabitual(b.Area)); // sin Mayús, tampoco
        Assert.Empty(b.Estado.Sesiones);

        b.Guia.Proximo = new Destino(b.E.Principal, null, null);
        b.Arrastrar(c, CentroHabitual(b.Area) with { X = 500 });
        Assert.Single(b.Estado.Sesiones);
        Assert.DoesNotContain(c, b.Estado.Sueltas);
    }

    [Fact]
    public void Las_sueltas_cerradas_se_olvidan()
    {
        using var b = new Banco();
        var (c, _) = b.Grupo();
        b.Acciones.Alternar();
        b.E.Cerrar(c);
        b.Eventos.Lanzar(TipoEvento.Destruye, c);
        b.Temporizador.Reprogramar();
        b.Esperar();
        Assert.DoesNotContain(c, b.Estado.Sueltas);
    }

    [Fact]
    public void Con_otra_ventana_delante_la_central_deja_de_ir_encima()
    {
        using var b = new Banco();
        var (c, _) = b.Grupo();
        var otra = b.E.Abrir(new Rectangle(300, 200, 1000, 600)).H;
        b.E.Traer(otra);
        b.Eventos.Lanzar(TipoEvento.PrimerPlano, otra);
        Assert.DoesNotContain(c, b.E.Fijadas);
        Assert.Contains((c, otra), b.E.Desfijadas);

        b.E.Traer(c);
        b.Eventos.Lanzar(TipoEvento.PrimerPlano, c);
        Assert.Contains(c, b.E.Fijadas);
    }

    [Fact]
    public void Una_ventana_siempre_encima_o_de_otro_monitor_no_desfija_la_central()
    {
        using var b = new Banco();
        b.E.Monitores.Add(new Pantalla("\\\\.\\DISPLAY2", new Rectangle(1920, 0, 1920, 1032)));
        var (c, _) = b.Grupo();
        var encima = b.E.Abrir(new Rectangle(300, 200, 400, 300), v => v.SiempreEncima = true).H;
        b.E.ActivaAhora = encima;
        b.Eventos.Lanzar(TipoEvento.PrimerPlano, encima);
        Assert.Contains(c, b.E.Fijadas);
        var lejos = b.E.Abrir(new Rectangle(2300, 200, 400, 300)).H;
        b.E.ActivaAhora = lejos;
        b.Eventos.Lanzar(TipoEvento.PrimerPlano, lejos);
        Assert.Contains(c, b.E.Fijadas);
        b.E.ActivaAhora = 0;
        b.Eventos.Lanzar(TipoEvento.PrimerPlano, 0);
        Assert.Contains(c, b.E.Fijadas);
    }

    [Fact]
    public void Una_de_alrededor_maximizada_no_cuenta_como_del_grupo()
    {
        using var b = new Banco();
        var (c, esq) = b.Grupo();
        b.E[esq[0]].Maximizada = true;
        b.E.Traer(esq[0]);
        b.Eventos.Lanzar(TipoEvento.PrimerPlano, esq[0]);
        Assert.DoesNotContain(c, b.E.Fijadas);
    }

    [Fact]
    public void En_pausa_todo_vuelve_a_su_sitio_y_no_se_hace_caso_a_nada()
    {
        using var b = new Banco();
        var (c, esq) = b.Grupo();
        b.Motor.Activo = false;
        Assert.Empty(b.Estado.Sesiones);
        Assert.Equal(Cuadrante(Esquina.ArribaIzq, b.Area), b.E[esq[0]].Marco);
        b.Temporizador.Parar();
        b.Eventos.Lanzar(TipoEvento.PrimerPlano, c);
        Assert.False(b.Temporizador.EnMarcha);

        b.Acciones.Alternar();
        Assert.Equal(Acciones.AvisoPausa, Assert.Single(b.Avisos.Recibidos));

        b.Motor.Activo = true;
        b.Esperar();
        Assert.Single(b.Estado.Sesiones); // en automático vuelve a mirar lo que ya está colocado
        b.Motor.Activo = true;
        Assert.True(b.Motor.Activo);
    }

    [Fact]
    public void Reiniciar_suelta_todo_y_olvida_lo_pendiente()
    {
        using var b = new Banco(automatico: false);
        var (c, _) = b.Cuatro();
        b.E.Traer(c);
        b.Acciones.Alternar();
        b.Esperar();
        Assert.Single(b.Estado.Sesiones);
        b.Estado.Sueltas.Add(123);
        b.Motor.Reiniciar();
        Assert.Empty(b.Estado.Sesiones);
        Assert.Empty(b.Estado.Sueltas);
        Assert.Equal(0, b.Estado.Moviendo);
    }

    [Fact]
    public void Cambiar_de_distribucion_recoloca_todos_los_grupos()
    {
        using var b = new Banco();
        var (c, esq) = b.Grupo();
        b.Motor.CambiarModo(Modo.Molinete);
        Assert.Equal(Modo.Molinete, b.Motor.Modo);
        Assert.Equal(Modo.Molinete, b.Sesion!.Modo);
        Assert.Equal(Region(b, Esquina.ArribaIzq, null, Modo.Molinete), b.E[esq[0]].Marco);
        b.Esperar();
        Assert.Empty(b.E.Recortes);
        Assert.Empty(b.E.Marcas);
        Assert.DoesNotContain(c, b.E.Fijadas);
        var fondo = Assert.Single(b.Fondos.Creados); // la misma plancha sigue, ahora con los rectángulos del molinete
        Assert.False(fondo.Liberado);
    }

    [Fact]
    public void Refrescar_vuelve_a_marcar_con_la_separacion_nueva()
    {
        using var b = new Banco();
        var (c, esq) = b.Grupo();
        b.Distribucion.Separacion = 16;
        b.Motor.Refrescar();
        Assert.Equal((c, 16), b.E.Marcas[esq[0]]);
        Assert.Equal(Region(b, Esquina.ArribaIzq), b.E[esq[0]].Marco);
        Assert.Equal(Rectangle.FromLTRB(0, 0, 952, 508), b.E[esq[0]].Marco);
    }

    [Fact]
    public void Ajustar_otras_las_encoge_al_hueco_libre_sin_tapar_nada()
    {
        using var b = new Banco();
        var (c, esq) = b.Grupo();
        b.Motor.AjustarOtras = true;
        b.Esperar();
        var hueco = b.Distribucion.Hueco(b.E[c].Marco);
        Assert.All(esq, h => Assert.False(b.E[h].Marco.IntersectsWith(hueco)));
        Assert.NotNull(b.Sesion!.Lados);
        b.Motor.AjustarOtras = true; // sin cambios no recoloca
        Assert.True(b.Motor.AjustarOtras);
    }

    [Fact]
    public void Ajustar_otras_deja_entera_a_la_terminal()
    {
        using var b = new Banco(otras: true);
        var (c, esq) = b.Grupo((i, v) => v.Fluye = i == 0);
        Assert.True(b.E[esq[0]].Marco.Contains(Region(b, Esquina.ArribaIzq))); // y además se queda el brazo que no usa su vecina
        Assert.Equal(Encaje.EnteraEnL, b.Sesion!.Lados![0]);
        Assert.True(b.E[esq[0]].Marco.IntersectsWith(b.Distribucion.Hueco(b.E[c].Marco)));
    }

    [Fact]
    public void Colocar_en_una_esquina_ocupada_sustituyendo_saca_a_la_que_estaba()
    {
        using var b = new Banco();
        var (_, esq) = b.Grupo();
        var extra = b.E.Abrir(new Rectangle(0, 0, 300, 300)).H;
        b.Acciones.ColocarEn(extra, b.E.Principal, Modo.EnL, Esquina.ArribaIzq, sustituye: true);
        b.Esperar();
        Assert.Equal(Esquina.ArribaIzq, b.Sesion!.Miembro(extra)!.Esquina);
        Assert.Null(b.Sesion.Miembro(esq[0]));
    }

    [Fact]
    public void Ajustar_otras_con_dos_en_la_misma_esquina_las_encoge_una_a_una()
    {
        using var b = new Banco(otras: true);
        var (c, _) = b.Cuatro();
        b.E.Abrir(new Rectangle(560, 0, 400, 300));
        b.E.Traer(c);
        b.Eventos.Lanzar(TipoEvento.PrimerPlano, c);
        b.Esperar();
        Assert.Equal(2, b.Sesion!.Miembros.Count(m => m.Esquina == Esquina.ArribaIzq));
        Assert.Null(b.Sesion.Lados);
        var region = Region(b, Esquina.ArribaIzq, b.E[c].Marco);
        Assert.All(b.Sesion.Miembros.Where(m => m.Esquina == Esquina.ArribaIzq), m => Assert.True(region.Contains(b.E[m.Ventana].Marco)));
    }

    [Fact]
    public void Ajustar_otras_respeta_el_minimo_de_la_aplicacion()
    {
        using var b = new Banco(otras: true);
        var (_, esq) = b.Grupo((i, v) => v.Minimo = i == 1 ? new Size(516, 200) : v.Minimo);
        var r = b.E[esq[1]].Marco;
        Assert.True(r.Width >= 516 && r.Height >= 200, r.ToString());
        Assert.False(r.IntersectsWith(b.Distribucion.Hueco(CentroHabitual(b.Area))));
    }

    [Fact]
    public void Las_Windows_Terminal_cortadas_llevan_espejo()
    {
        using var b = new Banco();
        var (_, esq) = b.Grupo((i, v) => v.WindowsTerminal = i == 2);
        Assert.Equal([esq[2]], b.Espejos.Puestos);
        b.Motor.AdaptarTexto = false;
        Assert.Empty(b.Espejos.Puestos);
        Assert.False(b.Motor.AdaptarTexto);
        b.Motor.AdaptarTexto = true;
        Assert.Equal([esq[2]], b.Espejos.Puestos);
    }

    [Fact]
    public void Si_no_se_puede_poner_el_espejo_avisa_una_vez_y_lo_deja()
    {
        using var b = new Banco();
        b.Espejos.Fallar = true;
        b.Grupo((i, v) => v.WindowsTerminal = i is 1 or 2);
        Assert.Equal(Cortes.AvisoSinEspejo, Assert.Single(b.Avisos.Recibidos));
        Assert.False(b.Motor.AdaptarTexto);
    }

    [Fact]
    public void Al_salir_del_grupo_se_quita_el_espejo()
    {
        using var b = new Banco();
        var (c, esq) = b.Grupo((i, v) => v.WindowsTerminal = i == 0);
        b.Acciones.Alternar();
        Assert.Empty(b.Espejos.Puestos);
        Assert.DoesNotContain(esq[0], b.E.Marcas.Keys);
        Assert.NotEqual(0, c);
    }

    [Fact]
    public void El_corte_sigue_a_la_central_mientras_se_mueve()
    {
        using var b = new Banco();
        var (c, esq) = b.Grupo();
        b.Eventos.Lanzar(TipoEvento.EmpiezaMover, c);
        var r = b.E[c].Marco;
        r.Offset(30, 0);
        b.E[c].Marco = r;
        b.Eventos.Lanzar(TipoEvento.Ubicacion, c);
        Assert.Equal(b.Distribucion.Hueco(r), b.E.Recortes[esq[0]]);
    }

    [Fact]
    public void Un_cambio_en_una_ventana_ajena_no_despierta_al_motor()
    {
        using var b = new Banco();
        b.Grupo();
        var ajena = b.E.Abrir(new Rectangle(10, 10, 100, 100)).H;
        int antes = b.Temporizador.Reprogramaciones;
        b.Eventos.Lanzar(TipoEvento.Ubicacion, ajena);
        b.Eventos.Lanzar(TipoEvento.Minimiza, ajena);
        Assert.Equal(antes, b.Temporizador.Reprogramaciones);
    }

    [Fact]
    public void Si_la_aplicacion_no_responde_se_vuelve_a_intentar_el_corte()
    {
        using var b = new Banco();
        var (c, esq) = b.Grupo((i, v) => v.Cuelga = i == 0);
        Assert.False(b.E.Recortes.ContainsKey(esq[0]));
        b.E[esq[0]].Cuelga = false;
        b.Eventos.Lanzar(TipoEvento.Ubicacion, c);
        Assert.True(b.E.Recortes.ContainsKey(esq[0]));
    }

    [Fact]
    public void Una_de_alrededor_minimizada_se_queda_fuera_del_corte_y_del_fondo()
    {
        using var b = new Banco();
        var (c, esq) = b.Grupo();
        b.E[esq[1]].Minimizada = true;
        b.Eventos.Lanzar(TipoEvento.Minimiza, esq[1]);
        b.Eventos.Lanzar(TipoEvento.Ubicacion, c);
        b.Esperar();
        Assert.Equal(3, b.Fondos.Creados[0].Ultimo!.Value.Vecinas.Count);
        Assert.False(b.Fondos.Creados[0].Ultimo!.Value.Entero);
        Assert.Equal(4, b.Sesion!.Miembros.Count);
    }

    [Fact]
    public void Con_la_central_maximizada_no_se_corta_ni_se_revisa()
    {
        using var b = new Banco();
        var (c, esq) = b.Grupo();
        b.E[c].Maximizada = true;
        b.Eventos.Lanzar(TipoEvento.Ubicacion, c);
        Assert.False(b.E.Recortes.ContainsKey(esq[0]));
        b.Esperar();
        Assert.Single(b.Estado.Sesiones);
    }

    [Fact]
    public void Con_la_central_en_otro_escritorio_no_se_revisa()
    {
        using var b = new Banco();
        var (c, _) = b.Grupo();
        b.E[c].Oculta = true;
        b.E[c].Marco = new Rectangle(0, 0, 100, 100);
        b.Eventos.Lanzar(TipoEvento.Ubicacion, c);
        b.Esperar();
        Assert.Single(b.Estado.Sesiones);
    }

    [Fact]
    public void Las_aplicaciones_que_tardan_se_anotan_donde_acaban()
    {
        using var b = new Banco();
        var (_, esq) = b.Grupo((i, v) => v.Minimo = i == 0 ? new Size(1000, 39) : v.Minimo);
        Assert.Equal(1000, b.E[esq[0]].Marco.Width); // no ha podido estrecharse
        Assert.Equal(b.E[esq[0]].Marco, b.Sesion!.Miembro(esq[0])!.Esperado);
        int movidas = b.E.Movimientos.Count;
        b.Eventos.Lanzar(TipoEvento.PrimerPlano, esq[0]);
        b.Esperar();
        Assert.Equal(movidas, b.E.Movimientos.Count); // no se pelea con ella
    }

    [Fact]
    public void Soltar_al_salir_devuelve_cada_una_a_su_sitio_y_deja_de_escuchar()
    {
        var b = new Banco();
        var (_, esq) = b.Grupo();
        b.Dispose();
        Assert.Equal(Cuadrante(Esquina.AbajoDer, b.Area), b.E[esq[2]].Marco);
        Assert.False(b.Eventos.TieneOyentes);
        Assert.False(b.Temporizador.TieneOyentes);
        Assert.False(b.Temporizador.EnMarcha);
    }

    [Fact]
    public void La_guia_desactivada_se_apaga_desde_el_motor()
    {
        using var b = new Banco();
        b.Motor.Huecos = false;
        Assert.False(b.Guia.Activa);
        Assert.False(b.Motor.Huecos);
    }

    [Fact]
    public void Al_soltar_sobre_un_hueco_iluminado_se_coloca_ahi()
    {
        using var b = new Banco();
        var (_, esq) = b.Grupo();
        b.Guia.Proximo = new Destino(b.E.Principal, Modo.EnL, Esquina.AbajoDer);
        b.Arrastrar(esq[0], new Rectangle(1200, 700, 500, 300));
        Assert.Equal(Esquina.AbajoDer, b.Sesion!.Miembro(esq[0])!.Esquina);
        Assert.Equal(Region(b, Esquina.AbajoDer), b.E[esq[0]].Marco);
        Assert.Equal(Esquina.ArribaIzq, b.Sesion.Miembro(esq[2])!.Esquina);
        Assert.Contains(esq[0], b.Guia.Empezadas);
    }

    [Fact]
    public void Ignora_los_eventos_sin_ventana()
    {
        using var b = new Banco();
        b.Temporizador.Parar();
        b.Eventos.Lanzar(TipoEvento.TerminaMover, 0);
        Assert.False(b.Temporizador.EnMarcha);
    }
}
