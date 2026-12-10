using HyperWindows.Nucleo.Geometria;
using HyperWindows.Nucleo.Grupos;
using HyperWindows.Nucleo.Pruebas.Falsos;
using static HyperWindows.Nucleo.Geometria.Rectangulos;

namespace HyperWindows.Nucleo.Pruebas.Grupos;

/// <summary>Arrastrar las líneas entre vecinas con el tirador.</summary>
public class DividirPruebas
{
    static (Banco B, nint Centro, nint[] Esquinas) ConGrupo(Modo modo = Modo.EnL)
    {
        var b = new Banco(modo, automatico: false);
        var (c, esq) = b.Cuatro();
        b.E.Traer(c);
        b.Acciones.Alternar();
        return (b, c, esq);
    }

    [Fact]
    public void Mover_la_linea_vertical_en_L_recoloca_a_las_vecinas()
    {
        var (b, c, esq) = ConGrupo();
        using (b)
        {
            b.Acciones.Dividir(c, Divisor.CruceX, 720);
            Assert.Equal(0.25, b.Sesion!.Divisiones.CruceX);
            Assert.Equal(716, b.E[esq[0]].Marco.Right);
            Assert.Equal(724, b.E[esq[1]].Marco.Left);
            Assert.Equal(CentroHabitual(b.Area), b.E[c].Marco); // la central no se mueve
        }
    }

    [Fact]
    public void Mover_la_linea_al_mismo_sitio_no_mueve_nada()
    {
        var (b, c, _) = ConGrupo();
        using (b)
        {
            b.Acciones.Dividir(c, Divisor.CruceY, 400);
            int movidas = b.E.Movimientos.Count;
            b.Acciones.Dividir(c, Divisor.CruceY, 400);
            Assert.Equal(movidas, b.E.Movimientos.Count);
        }
    }

    [Fact]
    public void Restablecer_la_devuelve_a_su_sitio()
    {
        var (b, c, esq) = ConGrupo();
        using (b)
        {
            var antes = b.E[esq[0]].Marco;
            b.Acciones.Dividir(c, Divisor.CruceX, 720);
            b.Acciones.Restablecer(c, Divisor.CruceX);
            Assert.Null(b.Sesion!.Divisiones.CruceX);
            Assert.Equal(antes, b.E[esq[0]].Marco);
            int movidas = b.E.Movimientos.Count;
            b.Acciones.Restablecer(c, Divisor.CruceX);
            Assert.Equal(movidas, b.E.Movimientos.Count);
        }
    }

    [Fact]
    public void Solo_se_divide_desde_la_central_de_un_grupo()
    {
        var (b, _, esq) = ConGrupo();
        using (b)
        {
            b.Acciones.Dividir(esq[0], Divisor.CruceX, 720);
            b.Acciones.Restablecer(esq[0], Divisor.CruceX);
            Assert.Equal(default, b.Sesion!.Divisiones);
        }
    }

    [Fact]
    public void Con_el_monitor_desconectado_no_se_divide()
    {
        var (b, c, _) = ConGrupo();
        using (b)
        {
            b.E.Monitores.Clear();
            b.Acciones.Dividir(c, Divisor.CruceX, 720);
            Assert.Equal(default, b.Sesion!.Divisiones);
        }
    }

    [Fact]
    public void En_columnas_se_parte_cada_columna_por_su_lado()
    {
        var (b, c, esq) = ConGrupo(Modo.Columnas);
        using (b)
        {
            b.Acciones.Dividir(c, Divisor.MedioIzq, 258);
            Assert.Equal(258, b.E[esq[0]].Marco.Bottom); // arriba a la izquierda
            Assert.Equal(258, b.E[esq[3]].Marco.Top);    // abajo a la izquierda
            Assert.Equal(516, b.E[esq[1]].Marco.Bottom); // la otra columna, igual
        }
    }

    [Fact]
    public void Lo_movido_se_mantiene_al_revisar_el_grupo()
    {
        var (b, c, esq) = ConGrupo();
        using (b)
        {
            b.Acciones.EmpezarEstirar(c);
            b.Acciones.Dividir(c, Divisor.CruceX, 720);
            b.Acciones.TerminarEstirar(c);
            b.Esperar();
            Assert.Equal(716, b.E[esq[0]].Marco.Right);
            Assert.Single(b.Estado.Sesiones);
        }
    }

    [Fact]
    public void Las_barras_del_grupo_siguen_a_la_linea_movida()
    {
        var (b, c, _) = ConGrupo();
        using (b)
        {
            b.Acciones.Dividir(c, Divisor.CruceX, 720);
            var g = Assert.Single(b.Consulta.Grupos());
            Assert.All(g.Barras.Where(x => x.Divisor == Divisor.CruceX), x => Assert.Equal(720, x.Posicion));
            Assert.Equal(b.Sesion!.Divisiones, b.Consulta.Estructura(b.E.Principal, c).Divisiones);
        }
    }

    [Fact]
    public void Sin_monitor_el_grupo_no_tiene_barras()
    {
        var (b, _, _) = ConGrupo();
        using (b)
        {
            b.E.Monitores.Clear();
            Assert.Empty(Assert.Single(b.Consulta.Grupos()).Barras);
        }
    }

    [Fact]
    public void Al_soltar_una_ventana_cae_en_el_hueco_que_dejan_las_lineas_movidas()
    {
        var (b, c, esq) = ConGrupo();
        using (b)
        {
            b.Acciones.Dividir(c, Divisor.CruceX, 720);
            b.Acciones.ColocarEn(esq[0], b.E.Principal, Modo.EnL, Esquina.ArribaDer);
            Assert.Equal(724, b.E[esq[0]].Marco.Left);
        }
    }
}
