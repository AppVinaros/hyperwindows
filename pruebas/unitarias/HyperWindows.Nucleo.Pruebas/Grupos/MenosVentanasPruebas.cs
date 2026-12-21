using HyperWindows.Nucleo.Configuracion;
using HyperWindows.Nucleo.Geometria;
using HyperWindows.Nucleo.Grupos;
using HyperWindows.Nucleo.Plataforma;
using HyperWindows.Nucleo.Pruebas.Configuracion;
using HyperWindows.Nucleo.Pruebas.Falsos;

namespace HyperWindows.Nucleo.Pruebas.Grupos;

/// <summary>La distribución elegida se adapta cuando hay menos ventanas, y se puede redimensionar igual.</summary>
public class MenosVentanasPruebas
{
    static Rectangle R(int x1, int y1, int x2, int y2) => Rectangle.FromLTRB(x1, y1, x2, y2);

    static void Cerrar(Banco b, params nint[] ventanas)
    {
        foreach (var h in ventanas)
        {
            b.E.Cerrar(h);
            b.Eventos.Lanzar(TipoEvento.Destruye, h);
            b.Esperar();
        }
    }

    [Theory]
    [InlineData(Modo.EnL, 3, Modo.EnL)]
    [InlineData(Modo.EnLGirada, 1, Modo.EnL)]
    [InlineData(Modo.Columnas, 2, Modo.Columnas)]
    [InlineData(Modo.Columnas, 1, Modo.AlLado)]
    [InlineData(Modo.Filas, 3, Modo.Filas)]
    [InlineData(Modo.Filas, 1, Modo.AlLado)]
    [InlineData(Modo.Molinete, 3, Modo.Columnas)]
    [InlineData(Modo.Abanico, 2, Modo.Columnas)]
    [InlineData(Modo.Molinete, 1, Modo.AlLado)]
    public void La_mas_parecida(Modo elegida, int vecinas, Modo queda) => Assert.Equal(queda, Distribuciones.Adaptar(elegida, vecinas));

    [Fact]
    public void Lo_no_elegido_sigue_a_la_de_una_mas()
    {
        var e = new EstadoGrupos { Modo = Modo.Filas };
        Assert.Equal([Modo.AlLado, Modo.Filas, Modo.Filas, Modo.Filas], new[] { 1, 2, 3, 4 }.Select(e.ModoPara));
        e.Fijar(3, Modo.Abanico);
        Assert.Equal([Modo.AlLado, Modo.Columnas, Modo.Abanico, Modo.Filas], new[] { 1, 2, 3, 4 }.Select(e.ModoPara));
        e.Fijar(3, null);
        Assert.Equal(Modo.Filas, e.ModoPara(3));
        e.Fijar(4, Modo.Abanico); // no vale con cuatro
        Assert.Equal(Modo.EnL, e.Modo);
    }

    [Fact]
    public void Al_cerrar_ventanas_la_elegida_se_adapta()
    {
        using var b = new Banco(Modo.Columnas);
        var (c, esq) = b.Grupo();
        Cerrar(b, esq[1]);
        Assert.Equal(Modo.Columnas, b.Sesion!.Modo);
        Assert.Equal(1032, b.E[esq[2]].Marco.Height); // sola en su columna: entera

        Cerrar(b, esq[2]); // quedan las dos de la izquierda: una pasa a la derecha
        Assert.Equal(R(0, 0, 480, 1032), b.E[esq[0]].Marco);
        Assert.Equal(R(1440, 0, 1920, 1032), b.E[esq[3]].Marco);

        Cerrar(b, esq[3]);
        Assert.Equal(Modo.AlLado, b.Sesion!.Modo);
        Assert.Equal(R(960, 0, 1920, 1032), b.E[c].Marco);
        Assert.Equal(R(0, 0, 952, 1032), b.E[esq[0]].Marco);
    }

    [Fact]
    public void En_filas_ninguna_fila_queda_vacia()
    {
        using var b = new Banco(Modo.Filas);
        var (_, esq) = b.Grupo();
        Cerrar(b, esq[2], esq[3]); // quedan las dos de arriba
        Assert.Equal(R(0, 0, 1920, 250), b.E[esq[0]].Marco);
        Assert.Equal(R(0, 782, 1920, 1032), b.E[esq[1]].Marco);
    }

    [Fact]
    public void Se_queda_en_su_sitio_la_que_el_usuario_tiene_entre_manos()
    {
        using var b = new Banco(Modo.Columnas);
        var (_, esq) = b.Grupo();
        b.E.ActivaAhora = esq[3];
        Cerrar(b, esq[1], esq[2]);
        Assert.Equal(Esquina.AbajoIzq, b.Sesion!.Miembro(esq[3])!.Esquina);
        Assert.Equal(Esquina.ArribaDer, b.Sesion.Miembro(esq[0])!.Esquina);
    }

    [Fact]
    public void Elegir_en_el_panel_sin_grupo_y_con_menos_ventanas_se_adapta()
    {
        using var b = new Banco(automatico: false);
        var (c, esq) = b.Cuatro();
        b.E.Cerrar(esq[2]);
        b.E.Cerrar(esq[3]);
        b.Acciones.Elegir(c, Modo.Molinete); // el panel enseña las de cuatro
        Assert.Equal(Modo.Columnas, b.Sesion!.Modo);
        Assert.Equal(Modo.EnL, b.Estado.Modo); // solo para dos
    }

    [Fact]
    public void Cambiar_la_general_cambia_tambien_los_grupos_con_menos()
    {
        using var b = new Banco();
        var (_, esq) = b.Grupo();
        Cerrar(b, esq[3]);
        b.Motor.Preferir(3, Modo.Abanico);
        b.Motor.CambiarModo(Modo.Filas);
        Assert.Equal(Modo.Abanico, b.Sesion!.Modo); // la elegida para tres
        b.Motor.Preferir(3, null);
        Assert.Equal(Modo.Filas, b.Sesion!.Modo);
    }

    [Fact]
    public void Poner_los_ajustes_no_cuenta_como_elegir()
    {
        using var b = new Banco();
        var avisos = 0;
        b.Consulta.Preferido += (_, _) => avisos++;
        b.Motor.Preferir(2, Modo.Filas);
        Assert.Equal(0, avisos);
    }

    [Fact]
    public void La_general_olvida_lo_elegido_para_menos()
    {
        var a = new Ajustes().ConModo(2, Modo.Filas).ConModo(3, Modo.Abanico).ConModoGeneral(Modo.Columnas);
        Assert.Equal((Modo.Columnas, null, null, null), (a.Modo, a.ModoCon1, a.ModoCon2, a.ModoCon3));
    }

    [Fact]
    public void Un_archivo_antiguo_no_cuenta_en_L_como_elegida()
    {
        var archivos = new ArchivosEnMemoria();
        var almacen = new AlmacenAjustes(archivos, "a.json", new TeclasDePrueba());
        archivos.Contenido["a.json"] = """{ "Modo": "Columnas", "ModoCon1": "EnL", "ModoCon2": "EnL", "ModoCon3": "Abanico" }""";
        var a = almacen.Leer();
        Assert.Equal((Modo.Columnas, null, null, Modo.Abanico), (a.Modo, a.ModoCon1, a.ModoCon2, a.ModoCon3));

        almacen.Guardar(a.ConModo(2, Modo.EnL)); // ahora sí la ha elegido
        Assert.DoesNotContain("ModoCon1", archivos.Contenido["a.json"], StringComparison.Ordinal);
        Assert.Equal((null, Modo.EnL, Modo.Abanico), (almacen.Leer().ModoCon1, almacen.Leer().ModoCon2, almacen.Leer().ModoCon3));
    }

    // ---- redimensionar

    [Fact]
    public void Estirar_una_vecina_mueve_el_borde_de_la_central_y_no_la_saca()
    {
        using var b = new Banco(Modo.Columnas);
        var (c, esq) = b.Grupo();
        Cerrar(b, esq[1], esq[2]);
        b.Arrastrar(esq[0], R(0, 0, 600, 1032));
        Assert.Equal(2, b.Sesion!.Miembros.Count);
        Assert.Equal(R(0, 0, 600, 1032), b.E[esq[0]].Marco);
        Assert.Equal(R(600, 0, 1440, 1032), b.E[c].Marco);
        Assert.Equal(R(1440, 0, 1920, 1032), b.E[esq[3]].Marco);
        Assert.Equal(516, b.Sesion.Libre.Height); // al soltar recupera su alto
    }

    [Fact]
    public void Estirar_en_columnas_entre_dos_vecinas_mueve_su_linea()
    {
        using var b = new Banco(Modo.Columnas);
        var (_, esq) = b.Grupo();
        Cerrar(b, esq[1]);
        var arriba = b.E[esq[0]].Marco;
        b.Arrastrar(esq[0], arriba with { Height = arriba.Height - 200 });
        Assert.Equal(arriba.Height - 200, b.E[esq[0]].Marco.Height);
        Assert.Equal(1032 - (516 - 200), b.E[esq[3]].Marco.Height);
    }

    [Fact]
    public void Estirar_en_L_con_dos_reparte_la_pantalla()
    {
        using var b = new Banco();
        var (_, esq) = b.Grupo();
        Cerrar(b, esq[2], esq[3]);
        Assert.Equal(R(0, 0, 956, 1032), b.E[esq[0]].Marco);
        b.Arrastrar(esq[0], R(0, 0, 756, 1032));
        Assert.Equal(R(0, 0, 756, 1032), b.E[esq[0]].Marco);
        Assert.Equal(R(764, 0, 1920, 1032), b.E[esq[1]].Marco);
    }

    [Fact]
    public void Estirar_en_filas_parte_la_fila_por_otro_sitio()
    {
        using var b = new Banco(Modo.Filas);
        var (_, esq) = b.Grupo();
        Cerrar(b, esq[2]);
        b.Arrastrar(esq[0], R(0, 0, 756, 250));
        Assert.Equal(R(0, 0, 756, 250), b.E[esq[0]].Marco);
        Assert.Equal(R(764, 0, 1920, 250), b.E[esq[1]].Marco);
        Assert.Equal(R(0, 782, 1920, 1032), b.E[esq[3]].Marco);
    }

    [Fact]
    public void Estirar_la_de_al_lado_y_la_central()
    {
        using var b = new Banco(Modo.Columnas);
        var (c, esq) = b.Grupo();
        Cerrar(b, esq[1], esq[2], esq[3]);
        b.Arrastrar(esq[0], R(0, 0, 752, 1032));
        Assert.Equal(R(760, 0, 1920, 1032), b.E[c].Marco);
        b.Arrastrar(c, R(1100, 0, 1920, 1032));
        Assert.Equal(R(0, 0, 1092, 1032), b.E[esq[0]].Marco);
        b.Arrastrar(c, R(10, 0, 1920, 1032)); // ni estirándola del todo deja a la otra sin sitio
        Assert.Equal(R(0, 0, 312, 1032), b.E[esq[0]].Marco);
    }

    [Fact]
    public void Estirar_por_el_borde_de_la_pantalla_la_devuelve_a_su_sitio()
    {
        using var b = new Banco(Modo.Columnas);
        var (_, esq) = b.Grupo();
        Cerrar(b, esq[1], esq[2]);
        b.Arrastrar(esq[0], R(100, 0, 480, 1032));
        Assert.Equal(R(0, 0, 480, 1032), b.E[esq[0]].Marco);
        Assert.NotNull(b.Sesion!.Miembro(esq[0]));
    }

    [Fact]
    public void Las_lineas_de_las_filas_solo_salen_si_separan_dos_ventanas()
    {
        var area = new Rectangle(0, 0, 1920, 1032);
        var centro = Rectangulos.Centro(area, Rectangulos.CentroHabitual(area), Modo.Filas);
        var tres = new HashSet<Esquina> { Esquina.ArribaIzq, Esquina.ArribaDer, Esquina.AbajoIzq };
        var div = default(Divisiones).Con(Divisor.MedioArriba, 480, area, centro).Con(Divisor.MedioAbajo, 1440, area, centro);
        var d = new Distribucion();
        Assert.Equal([R(480, 0, 480, 250)], Barras.De(d, area, centro, Modo.Filas, div, tres).Where(x => x.Divisor != null).Select(x => x.Linea));
        Assert.Equal([R(480, 0, 480, 250), R(1440, 782, 1440, 1032)], Barras.De(d, area, centro, Modo.Filas, div).Where(x => x.Divisor != null).Select(x => x.Linea));
        Assert.Equal(default, div.Sin(Divisor.MedioArriba).Sin(Divisor.MedioAbajo));

        var columna = Rectangulos.Centro(area, Rectangulos.CentroHabitual(area), Modo.Columnas);
        Assert.Equal([Divisor.MedioIzq], Barras.De(d, area, columna, Modo.Columnas, default, tres).Where(x => x.Divisor != null).Select(x => x.Divisor!.Value));
    }
}
