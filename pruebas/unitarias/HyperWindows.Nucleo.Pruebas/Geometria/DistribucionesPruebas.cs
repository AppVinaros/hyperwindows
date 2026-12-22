using HyperWindows.Nucleo.Configuracion;
using HyperWindows.Nucleo.Geometria;
using HyperWindows.Nucleo.Grupos;
using HyperWindows.Nucleo.Plataforma;
using HyperWindows.Nucleo.Pruebas.Falsos;
using static HyperWindows.Nucleo.Geometria.Rectangulos;

namespace HyperWindows.Nucleo.Pruebas.Geometria;

/// <summary>Una distribución para cada número de ventanas alrededor de la central.</summary>
public class DistribucionesPruebas
{
    static readonly Rectangle Area = new(0, 0, 1920, 1032);
    static readonly Rectangle Habitual = CentroHabitual(Area); // 480, 258, 960 × 516

    static HashSet<Esquina> Con(params Esquina[] e) => [.. e];

    static Rectangle Region(Esquina e, Modo m, HashSet<Esquina> ocupadas, Rectangle? centro = null) =>
        new Distribucion().Region(e, Area, centro ?? Habitual, m, default, ocupadas);

    [Fact]
    public void Cada_numero_tiene_las_suyas()
    {
        Assert.Equal([Modo.EnL, Modo.AlLado], Distribuciones.Para(1));
        Assert.Equal([Modo.EnL, Modo.AlLado], Distribuciones.Para(0));
        Assert.Equal([Modo.EnL, Modo.EnLGirada, Modo.Columnas, Modo.Filas], Distribuciones.Para(2));
        Assert.Equal([Modo.EnL, Modo.EnLGirada, Modo.Columnas, Modo.Filas, Modo.Abanico], Distribuciones.Para(3));
        Assert.Equal([Modo.EnL, Modo.Molinete, Modo.Columnas, Modo.Filas], Distribuciones.Para(4));
        Assert.Equal(Distribuciones.Para(4), Distribuciones.Para(7));
        Assert.True(Distribuciones.Valida(Modo.Abanico, 3));
        Assert.False(Distribuciones.Valida(Modo.Abanico, 4));
    }

    [Theory]
    [InlineData(Modo.EnL, 1, "Detrás")]
    [InlineData(Modo.EnL, 2, "Lado a lado")]
    [InlineData(Modo.EnL, 3, "Fila entera")]
    [InlineData(Modo.EnL, 4, "En L")]
    [InlineData(Modo.EnLGirada, 2, "Arriba y abajo")]
    [InlineData(Modo.EnLGirada, 3, "Columna entera")]
    [InlineData(Modo.EnLGirada, 4, "En L")]
    [InlineData(Modo.AlLado, 1, "Al lado")]
    [InlineData(Modo.Abanico, 3, "Abanico")]
    [InlineData(Modo.Filas, 2, "Filas")]
    [InlineData(Modo.Molinete, 4, "Molinete")]
    [InlineData(Modo.Columnas, 9, "Columnas")]
    public void Nombres(Modo m, int n, string nombre) => Assert.Equal(nombre, Distribuciones.Nombre(m, n));

    [Fact]
    public void Comportamiento_de_cada_una()
    {
        Assert.Equal([Modo.EnL, Modo.EnLGirada], Enum.GetValues<Modo>().Where(Distribuciones.Recorta));
        Assert.Equal([Modo.EnL, Modo.EnLGirada], Enum.GetValues<Modo>().Where(Distribuciones.Encima));
        Assert.Equal([Modo.Columnas, Modo.Filas, Modo.Abanico, Modo.AlLado], Enum.GetValues<Modo>().Where(Distribuciones.EstiraCentral));
        Assert.Equal([Esquina.ArribaIzq, Esquina.ArribaDer, Esquina.AbajoDer], Distribuciones.Puestos(Modo.Abanico));
        Assert.Null(Distribuciones.Puestos(Modo.EnL));
    }

    [Fact]
    public void En_L_girada_con_dos_arriba_y_abajo()
    {
        var dos = Con(Esquina.ArribaIzq, Esquina.AbajoDer);
        Assert.Equal(Rectangle.FromLTRB(0, 0, 1920, 512), Region(Esquina.ArribaIzq, Modo.EnLGirada, dos));
        Assert.Equal(Rectangle.FromLTRB(0, 520, 1920, 1032), Region(Esquina.AbajoDer, Modo.EnLGirada, dos));
    }

    [Fact]
    public void En_L_girada_con_tres_una_columna_entera()
    {
        var tres = Con(Esquina.ArribaIzq, Esquina.ArribaDer, Esquina.AbajoDer);
        Assert.Equal(Rectangle.FromLTRB(0, 0, 956, 1032), Region(Esquina.ArribaIzq, Modo.EnLGirada, tres));
        Assert.Equal(Rectangle.FromLTRB(964, 0, 1920, 512), Region(Esquina.ArribaDer, Modo.EnLGirada, tres));
    }

    [Fact]
    public void En_columnas_solo_se_reparte_la_misma_columna()
    {
        var dos = Con(Esquina.ArribaIzq, Esquina.AbajoDer);
        Assert.Equal(Rectangle.FromLTRB(0, 0, 472, 1032), Region(Esquina.ArribaIzq, Modo.Columnas, dos));
        Assert.Equal(Rectangle.FromLTRB(1448, 0, 1920, 1032), Region(Esquina.AbajoDer, Modo.Columnas, dos));
        var mismoLado = Con(Esquina.ArribaIzq, Esquina.AbajoIzq);
        Assert.Equal(Rectangle.FromLTRB(0, 0, 472, 512), Region(Esquina.ArribaIzq, Modo.Columnas, mismoLado));
    }

    [Fact]
    public void Filas_de_lado_a_lado()
    {
        var todas = Con([.. Esquinas.Todas]);
        Assert.Equal(Rectangle.FromLTRB(0, 0, 956, 250), Region(Esquina.ArribaIzq, Modo.Filas, todas));
        Assert.Equal(Rectangle.FromLTRB(964, 782, 1920, 1032), Region(Esquina.AbajoDer, Modo.Filas, todas));
        var dos = Con(Esquina.ArribaIzq, Esquina.AbajoDer);
        Assert.Equal(Rectangle.FromLTRB(0, 0, 1920, 250), Region(Esquina.ArribaIzq, Modo.Filas, dos));
        Assert.Equal(Rectangle.FromLTRB(0, 782, 1920, 1032), Region(Esquina.AbajoDer, Modo.Filas, dos));
        Assert.Equal(new Rectangle(0, 258, 1920, 516), Centro(Area, Habitual, Modo.Filas));
    }

    [Fact]
    public void Abanico_alrededor_de_la_central()
    {
        var c = Centro(Area, Habitual, Modo.Abanico);
        Assert.Equal(Rectangle.FromLTRB(480, 258, 1440, 1032), c);
        var tres = Con(Esquina.ArribaIzq, Esquina.ArribaDer, Esquina.AbajoDer);
        Assert.Equal(Rectangle.FromLTRB(0, 0, 472, 1032), Region(Esquina.ArribaIzq, Modo.Abanico, tres, c));
        Assert.Equal(Rectangle.FromLTRB(472, 0, 1448, 250), Region(Esquina.ArribaDer, Modo.Abanico, tres, c));
        Assert.Equal(Rectangle.FromLTRB(1448, 0, 1920, 1032), Region(Esquina.AbajoDer, Modo.Abanico, tres, c));
        Assert.Equal(Rectangle.Empty, Region(Esquina.AbajoIzq, Modo.Abanico, Con(Esquina.AbajoIzq), c));
    }

    [Fact]
    public void Al_lado_la_central_se_pega_al_otro_lado()
    {
        var derecha = Con(Esquina.AbajoDer);
        var c = Centro(Area, Habitual, Modo.AlLado, derecha);
        Assert.Equal(new Rectangle(0, 0, 960, 1032), c);
        Assert.Equal(Rectangle.FromLTRB(968, 0, 1920, 1032), Region(Esquina.AbajoDer, Modo.AlLado, derecha, c));

        var izquierda = Con(Esquina.ArribaIzq);
        c = Centro(Area, Habitual, Modo.AlLado, izquierda);
        Assert.Equal(new Rectangle(960, 0, 960, 1032), c);
        Assert.Equal(Rectangle.FromLTRB(0, 0, 952, 1032), Region(Esquina.ArribaIzq, Modo.AlLado, izquierda, c));
        Assert.Equal(new Rectangle(0, 0, 960, 1032), Centro(Area, Habitual, Modo.AlLado)); // sin saber dónde está la otra, a la derecha
    }

    [Fact]
    public void Lo_que_la_distribucion_estira_no_cuenta_como_tamano_de_la_central()
    {
        var antes = Habitual;
        Assert.Equal(new Rectangle(100, 258, 500, 516), Libre(Modo.Columnas, new Rectangle(100, 0, 500, 1032), antes));
        Assert.Equal(new Rectangle(480, 100, 960, 300), Libre(Modo.Filas, new Rectangle(0, 100, 1920, 300), antes));
        Assert.Equal(new Rectangle(400, 200, 700, 516), Libre(Modo.Abanico, new Rectangle(400, 200, 700, 832), antes));
        Assert.Equal(new Rectangle(480, 258, 700, 516), Libre(Modo.AlLado, new Rectangle(0, 0, 700, 1032), antes));
        Assert.Equal(new Rectangle(1, 2, 3, 4), Libre(Modo.EnL, new Rectangle(1, 2, 3, 4), antes));
    }

    [Fact]
    public void Barras_de_las_nuevas()
    {
        var d = new Distribucion();
        var filas = Barras.De(d, Area, Centro(Area, Habitual, Modo.Filas), Modo.Filas, default);
        Assert.Equal([Rectangle.FromLTRB(0, 258, 1920, 258), Rectangle.FromLTRB(0, 774, 1920, 774)], filas.Where(b => b.Borde != null).Select(b => b.Linea));

        var abanico = Barras.De(d, Area, Centro(Area, Habitual, Modo.Abanico), Modo.Abanico, default);
        Assert.Equal([Borde.Izq, Borde.Der, Borde.Arriba], abanico.Select(b => b.Borde!.Value));

        var derecha = Con(Esquina.AbajoDer);
        var lado = Barras.De(d, Area, Centro(Area, Habitual, Modo.AlLado, derecha), Modo.AlLado, default, derecha);
        Assert.Equal(Borde.Der, Assert.Single(lado).Borde);
        var izquierda = Con(Esquina.ArribaIzq);
        lado = Barras.De(d, Area, Centro(Area, Habitual, Modo.AlLado, izquierda), Modo.AlLado, default, izquierda);
        Assert.Equal(Borde.Izq, Assert.Single(lado).Borde);

    }

    [Fact]
    public void Dibujos_con_menos_ventanas()
    {
        var dibujo = new Rectangle(0, 0, 100, 60);
        var abanico = DibujoDistribucion.Zonas(dibujo, DibujoDistribucion.Centro(dibujo, Modo.Abanico), Modo.Abanico);
        Assert.Equal([Esquina.ArribaIzq, Esquina.ArribaDer, Esquina.AbajoDer], abanico.Select(z => z.Hueco));
        Assert.Equal(Rectangle.FromLTRB(30, 0, 70, 18), abanico[1].Zona);

        var lado = DibujoDistribucion.Zonas(dibujo, DibujoDistribucion.Centro(dibujo, Modo.AlLado), Modo.AlLado);
        Assert.Equal(new ZonaDibujo(Rectangle.FromLTRB(40, 0, 100, 60), Esquina.AbajoDer), Assert.Single(lado));
        var izquierda = Con(Esquina.ArribaIzq);
        lado = DibujoDistribucion.Zonas(dibujo, DibujoDistribucion.Centro(dibujo, Modo.AlLado, izquierda), Modo.AlLado, izquierda);
        Assert.Equal(Rectangle.FromLTRB(0, 0, 60, 60), Assert.Single(lado).Zona);

        var dos = Con(Esquina.ArribaIzq, Esquina.AbajoDer);
        var filas = DibujoDistribucion.Zonas(dibujo, DibujoDistribucion.Centro(dibujo, Modo.Filas, dos), Modo.Filas, dos);
        Assert.Equal([Rectangle.FromLTRB(0, 0, 100, 18), Rectangle.FromLTRB(0, 42, 100, 60)], filas.Select(z => z.Zona));
        Assert.Equal(Esquina.AbajoDer, DibujoDistribucion.HuecoEn(new Point(10, 55), dibujo, Modo.Filas, dos));
        Assert.Equal(4, DibujoDistribucion.Ocupadas(Modo.EnL, null).Count);
        Assert.Equal(4, DibujoDistribucion.Ocupadas(Modo.EnL, new HashSet<Esquina>()).Count);
    }

    [Fact]
    public void El_estado_recuerda_una_por_numero()
    {
        var e = new EstadoGrupos();
        var avisos = new List<Preferencia>();
        e.Preferido += (_, p) => avisos.Add(p);
        Assert.Equal(Modo.EnL, e.ModoPara(2));
        Assert.False(e.Preferir(2, Modo.Abanico)); // no vale con dos
        Assert.True(e.Preferir(2, Modo.Filas));
        Assert.True(e.Preferir(2, Modo.Filas)); // la misma: no avisa otra vez
        Assert.True(e.Preferir(0, Modo.AlLado));
        Assert.True(e.Preferir(5, Modo.Filas));
        Assert.Equal(Modo.Filas, e.ModoPara(2));
        Assert.Equal(Modo.AlLado, e.ModoPara(1));
        Assert.Equal(Modo.Filas, e.Modo);
        Assert.Equal(Modo.Filas, e.ModoPara(4));
        Assert.Equal([new Preferencia(2, Modo.Filas), new Preferencia(4, Modo.Filas)], avisos); // con una ya salía al lado, siguiendo a las filas

        e.Modo = Modo.Abanico; // a mano y no vale con cuatro: en L
        Assert.Equal(Modo.EnL, e.ModoPara(4));
    }

    [Fact]
    public void Los_ajustes_guardan_una_por_numero()
    {
        var a = new Ajustes().ConModo(1, Modo.AlLado).ConModo(2, Modo.Columnas).ConModo(3, Modo.Abanico).ConModo(4, Modo.Filas);
        Assert.Equal((Modo.AlLado, Modo.Columnas, Modo.Abanico, Modo.Filas), (a.ModoCon1, a.ModoCon2, a.ModoCon3, a.Modo));
        Assert.Equal(Modo.AlLado, a.ModoCon(0));
        Assert.Equal(Modo.Abanico, a.ModoCon(3));
        Assert.Equal(Modo.Filas, a.ModoCon(6));
        Assert.Null(new Ajustes { ModoCon2 = Modo.Molinete }.ModoCon(2)); // no vale con dos
        Assert.Null(new Ajustes().ModoCon(3)); // sin elegir
    }

    static void Cerrar(Banco b, nint h)
    {
        b.E.Cerrar(h);
        b.Eventos.Lanzar(TipoEvento.Destruye, h);
        b.Esperar();
    }

    [Fact]
    public void Al_quedarse_con_tres_usa_la_elegida_para_tres()
    {
        using var b = new Banco();
        var (c, esq) = b.Grupo();
        b.Motor.Preferir(3, Modo.Abanico);
        Assert.Equal(Modo.EnL, b.Sesion!.Modo); // el grupo de cuatro no cambia
        Cerrar(b, esq[3]);

        Assert.Equal(Modo.Abanico, b.Sesion!.Modo);
        Assert.Equal(Rectangle.FromLTRB(480, 258, 1440, 1032), b.E[c].Marco);
        Assert.Equal(Rectangle.FromLTRB(0, 0, 472, 1032), b.E[esq[0]].Marco);
        Assert.Equal(Rectangle.FromLTRB(472, 0, 1448, 250), b.E[esq[1]].Marco);
        Assert.Equal(Rectangle.FromLTRB(1448, 0, 1920, 1032), b.E[esq[2]].Marco);
    }

    [Fact]
    public void En_abanico_se_reparten_de_izquierda_a_derecha()
    {
        using var b = new Banco();
        var (_, esq) = b.Grupo();
        b.Motor.Preferir(3, Modo.Abanico);
        Cerrar(b, esq[1]); // la de arriba a la derecha: quedan dos a la izquierda y una a la derecha
        Assert.Equal(Esquina.ArribaDer, b.Sesion!.Miembro(esq[3])!.Esquina); // la segunda por la izquierda va arriba
        Assert.Equal(Esquina.AbajoDer, b.Sesion!.Miembro(esq[2])!.Esquina);
    }

    [Fact]
    public void Elegir_en_el_panel_vale_para_los_grupos_de_ese_numero()
    {
        using var b = new Banco();
        var (c, esq) = b.Grupo();
        Cerrar(b, esq[1]);
        Cerrar(b, esq[3]);
        var avisos = new List<Preferencia>();
        b.Consulta.Preferido += (_, p) => avisos.Add(p);

        b.Acciones.Elegir(c, Modo.Filas);
        Assert.Equal(Modo.Filas, b.Sesion!.Modo);
        Assert.Equal([new Preferencia(2, Modo.Filas)], avisos);
        Assert.Equal(Rectangle.FromLTRB(0, 0, 1920, 250), b.E[esq[0]].Marco);
        Assert.Equal(Modo.EnL, b.Estado.ModoPara(4));
        b.Motor.Preferir(2, Modo.Filas); // ya lo es: nada
        Assert.Single(avisos);
    }
}
