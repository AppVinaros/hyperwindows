using HyperWindows.Nucleo.Geometria;
using HyperWindows.Nucleo.Grupos;
using HyperWindows.Nucleo.Pruebas.Falsos;
using static HyperWindows.Nucleo.Geometria.Rectangulos;

namespace HyperWindows.Nucleo.Pruebas.Grupos;

/// <summary>
/// Efectos secundarios de las acciones que las demás pruebas recorren pero no miran:
/// activar, desmaximizar, desfijar, recolocar y programar el temporizador.
/// Salen de las pruebas de mutación: cada una mata mutantes que antes sobrevivían.
/// </summary>
public class EfectosPruebas
{
    static (Banco B, nint Centro, nint[] Esquinas) ConGrupo()
    {
        var b = new Banco(automatico: false);
        var (c, esq) = b.Cuatro();
        b.E.Traer(c);
        b.Acciones.Alternar();
        return (b, c, esq);
    }

    [Fact]
    public void En_pausa_el_atajo_avisa_y_no_forma_grupo()
    {
        using var b = new Banco(automatico: false);
        var (c, _) = b.Cuatro();
        b.E.Traer(c);
        b.Estado.Activo = false;
        b.Acciones.Alternar();
        Assert.Equal([Acciones.AvisoPausa], b.Avisos.Recibidos);
        Assert.Empty(b.Estado.Sesiones);
    }

    [Fact]
    public void Colocar_desde_el_panel_activa_desmaximiza_y_deja_de_estar_suelta()
    {
        var (b, _, esq) = ConGrupo();
        using (b)
        {
            var h = b.E.Abrir(new Rectangle(100, 100, 300, 200), v => v.Maximizada = true).H;
            b.Estado.Sueltas.Add(h);
            b.E.Traer(esq[0]);
            b.Acciones.ColocarEn(h, b.E.Principal, Modo.EnL, Esquina.ArribaIzq);
            Assert.Equal(h, b.E.ActivaAhora);
            Assert.False(b.E[h].Maximizada);
            Assert.DoesNotContain(h, b.Estado.Sueltas);
        }
    }

    [Fact]
    public void Cambiar_de_esquina_desde_el_panel_la_lleva_a_su_sitio_nuevo()
    {
        var (b, c, esq) = ConGrupo();
        using (b)
        {
            b.Acciones.ColocarEn(esq[0], b.E.Principal, Modo.EnL, Esquina.AbajoDer);
            var central = b.E[c].Marco;
            Assert.Equal(b.Distribucion.Region(Esquina.AbajoDer, b.Area, central, Modo.EnL), b.E[esq[0]].Marco);
            Assert.Equal(b.Distribucion.Region(Esquina.ArribaIzq, b.Area, central, Modo.EnL), b.E[esq[2]].Marco);
        }
    }

    [Fact]
    public void La_central_a_una_esquina_ocupada_deja_de_ir_encima_y_se_recolocan()
    {
        var (b, c, esq) = ConGrupo();
        using (b)
        {
            var central = b.E[c].Marco;
            b.Acciones.ColocarEn(c, b.E.Principal, Modo.EnL, Esquina.ArribaDer);
            Assert.Contains(b.E.Desfijadas, d => d.H == c);
            Assert.Equal(b.Distribucion.Region(Esquina.ArribaDer, b.Area, b.Sesion!.Libre, Modo.EnL), b.E[c].Marco);
            Assert.NotEqual(Cuadrante(Esquina.ArribaDer, b.Area), b.E[esq[1]].Marco);
            Assert.Equal(central, b.Sesion.Libre);
        }
    }

    [Fact]
    public void Elegir_con_una_ventana_que_no_se_gestiona_no_hace_nada()
    {
        using var b = new Banco(automatico: false);
        var (c, _) = b.Cuatro();
        var rara = b.E.Abrir(new Rectangle(10, 10, 100, 100), v => v.Gestionable = false).H;
        b.E.ActivaAhora = c;
        b.Acciones.Elegir(rara, Modo.Molinete);
        Assert.Empty(b.Estado.Sesiones);
        Assert.Equal(c, b.E.ActivaAhora);
    }

    [Fact]
    public void Elegir_activa_la_ventana()
    {
        using var b = new Banco(automatico: false);
        var (c, esq) = b.Cuatro();
        b.E.ActivaAhora = esq[0];
        b.Acciones.Elegir(c, Modo.Molinete);
        Assert.Equal(c, b.E.ActivaAhora);
        Assert.Equal(Modo.Molinete, b.Sesion!.Modo);
    }

    [Fact]
    public void Volver_a_centrar_una_que_se_solto_la_quita_de_las_sueltas()
    {
        var (b, c, _) = ConGrupo();
        using (b)
        {
            b.Acciones.Alternar();
            Assert.Contains(c, b.Estado.Sueltas);
            b.E.Traer(c);
            b.Acciones.Alternar();
            Assert.DoesNotContain(c, b.Estado.Sueltas);
            Assert.Equal(c, b.Sesion!.Centro);
        }
    }

    [Fact]
    public void Centrar_otra_con_el_grupo_formado_la_desmaximiza()
    {
        var (b, _, _) = ConGrupo();
        using (b)
        {
            var otra = b.E.Abrir(new Rectangle(1500, 700, 400, 300), v => v.Maximizada = true).H;
            b.E.Traer(otra);
            b.Acciones.Alternar();
            Assert.Equal(otra, b.Sesion!.Centro);
            Assert.False(b.E[otra].Maximizada);
        }
    }

    [Fact]
    public void Al_soltar_el_tirador_espera_un_momento_y_vuelve_a_mirar()
    {
        var (b, c, _) = ConGrupo();
        using (b)
        {
            b.Temporizador.Parar();
            b.Acciones.EmpezarEstirar(c);
            b.Acciones.TerminarEstirar(c);
            Assert.True(b.Temporizador.EnMarcha);
            Assert.True(b.Plan.Asentando);
            Assert.Contains(c, b.Estado.Tocadas);
        }
    }

    [Fact]
    public void Sacar_los_movimientos_los_olvida()
    {
        var e = new EstadoGrupos();
        e.Tocadas.Add(1);
        e.Arrastradas.Add(1);
        var m = e.SacarMovimientos();
        Assert.Equal([1], m.Tocadas);
        Assert.Contains(1, m.Arrastradas);
        Assert.Empty(e.Tocadas);
        Assert.Empty(e.Arrastradas);
        Assert.Empty(e.SacarMovimientos().Tocadas);
    }

    [Fact]
    public void El_planificador_espera_justo_lo_pedido()
    {
        var reloj = new RelojFalso();
        var t = new TemporizadorFalso();
        var plan = new Planificador(t, reloj);
        Assert.False(plan.Asentando);
        plan.Esperar(100);
        Assert.True(t.EnMarcha);
        reloj.Milisegundos += 99;
        Assert.True(plan.Asentando);
        reloj.Milisegundos += 1;
        Assert.False(plan.Asentando);
        plan.Asentar();
        Assert.True(plan.PorAnotar);
        reloj.Milisegundos += Planificador.EsperaAsentar - 1;
        Assert.True(plan.Asentando);
        plan.Parar();
        Assert.False(t.EnMarcha);
    }
}
