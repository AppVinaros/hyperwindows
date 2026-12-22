using HyperWindows.Nucleo.Bordes;
using HyperWindows.Nucleo.Configuracion;

namespace HyperWindows.Nucleo.Pruebas.Bordes;

/// <summary>Dibujos, colores y movimiento del borde.</summary>
public sealed class TintaPruebas
{
    const int Rojo = 0xFF0000, Azul = 0x0000FF, Negro = 0x000000;

    static readonly EstiloBorde Base = new() { Linea = Rojo, Fondo = Negro, Grosor = 8, Radio = 0 };

    /// <summary>Colores del borde de arriba de una ventana de 400 × 200, sin las esquinas, fila a fila.</summary>
    static int[] Arriba(EstiloBorde e, double segundos = 0) => Lado(e, 1, segundos);

    static int[] Lado(EstiloBorde e, int tramo, double segundos = 0)
    {
        var c = Cinta.Crear([new(0, 0), new(400, 0), new(400, 200), new(0, 200)], e.Grosor, default)!;
        var tinta = new Tinta(e, c);
        tinta.Poner(segundos);
        var t = c.Tramos[tramo];
        var px = new int[t.Zona.Width * t.Zona.Height];
        tinta.Pintar(t, px);
        return [.. px.Select(p => p & 0xFFFFFF)];
    }

    [Fact]
    public void El_liso_es_de_un_color_y_sin_linea_se_ve_la_separacion()
    {
        Assert.All(Arriba(Base), p => Assert.Equal(Rojo, p));
        Assert.All(Arriba(Base with { Linea = null, Fondo = 0x123456 }), p => Assert.Equal(0x123456, p));
    }

    [Theory]
    [InlineData(Trazo.Rayas, .6)]
    [InlineData(Trazo.Puntos, .39)]
    [InlineData(Trazo.Doble, .75)]
    [InlineData(Trazo.Diagonales, .5)]
    [InlineData(Trazo.Cuadros, .5)]
    [InlineData(Trazo.Zigzag, .51)]
    public void Cada_dibujo_llena_lo_suyo_y_el_segundo_color_el_resto(Trazo t, double lleno)
    {
        double Rojos(int[] p) => p.Average(x => (x >> 16) / 255.0);
        Assert.InRange(Rojos(Arriba(Base with { Trazo = t })), lleno - .04, lleno + .04);
        var dos = Arriba(Base with { Trazo = t, Segundo = Azul });
        Assert.All(dos, p => Assert.InRange((p >> 16) + (p & 255), 250, 256)); // ni un hueco
        Assert.Contains(Azul, dos);
    }

    [Fact]
    public void El_degradado_no_deja_ningun_lado_sin_borde()
    {
        var e = Base with { Trazo = Trazo.Degradado };
        for (int lado = 1; lado < 8; lado += 2)
        {
            Assert.All(Lado(e, lado), p => Assert.True(p >> 16 > 90));
        }

        Assert.Contains(Lado(e with { Segundo = Azul }, 5), p => (p & 255) > 230); // a media vuelta, el segundo color
        Assert.True(Arriba(e)[0] >> 16 > 240);
    }

    [Fact]
    public void El_patron_propio_se_pinta_celda_a_celda()
    {
        string p = "111111111111" + "222222222222" + "000000000000" + "121212121212";
        var px = Arriba(Base with { Trazo = Trazo.Propio, Patron = p, Segundo = Azul });
        int ancho = px.Length / 8;
        Assert.All(px[..(2 * ancho)], x => Assert.Equal(Rojo, x));
        Assert.All(px[(2 * ancho)..(4 * ancho)], x => Assert.Equal(Azul, x));
        Assert.All(px[(4 * ancho)..(6 * ancho)], x => Assert.Equal(Negro, x));
        Assert.Contains(Rojo, px[(6 * ancho)..]);
        Assert.Contains(Azul, px[(6 * ancho)..]);
    }

    [Fact]
    public void Avanza_mueve_el_dibujo_y_vuelve_a_empezar_sin_salto()
    {
        var e = Base with { Trazo = Trazo.Rayas, Animacion = Animacion.Avanza, Velocidad = 1 };
        Assert.NotEqual(Arriba(e), Arriba(e, 1));
        var liso = Base with { Animacion = Animacion.Avanza };
        Assert.False(liso.SeMueve);
        Assert.True(e.SeMueve);
        Assert.False((e with { Linea = null }).SeMueve);
        Assert.False(Base.SeMueve);
        Assert.NotEqual(Arriba(liso with { Trazo = Trazo.Degradado }), Arriba(liso with { Trazo = Trazo.Degradado }, 2));
    }

    [Fact]
    public void Latido_arcoiris_y_cometa()
    {
        var latido = Base with { Animacion = Animacion.Latido, Velocidad = 5 }; // un segundo por latido
        Assert.All(Arriba(latido), p => Assert.Equal(Rojo, p));
        Assert.All(Arriba(latido, .5), p => Assert.InRange(p >> 16, 50, 60)); // casi apagado, pero se ve

        var arco = Base with { Animacion = Animacion.Arcoiris };
        Assert.True(Enumerable.Range(0, 4).SelectMany(i => Lado(arco, (2 * i) + 1)).Distinct().Count() > 300);
        Assert.NotEqual(Arriba(arco), Arriba(arco, 1));

        var cometa = Arriba(Base with { Animacion = Animacion.Cometa });
        Assert.InRange(cometa[100] >> 16, 50, 70); // delante de la luz, apagado
        Assert.Contains(Lado(Base with { Animacion = Animacion.Cometa }, 7), p => p >> 16 > 200); // la estela
    }

    [Fact]
    public void Patrones()
    {
        Assert.Null(Patron.Normalizar(null));
        Assert.Null(Patron.Normalizar("0101"));
        Assert.Null(Patron.Normalizar(new string('3', 48)));
        Assert.Equal(Patron.DeSerie, Patron.Normalizar(Patron.DeSerie));
        var p = Patron.Con(new string('0', 48), 2, 5, 2);
        Assert.Equal(2, Patron.Celda(p, 2, 5));
        Assert.Equal(47, p.Count(c => c == '0'));
        Assert.Equal(new string('0', 48), Patron.Con(p, 2, 5, -1));
    }

    [Fact]
    public void Un_dibujo_engorda_el_borde_lo_justo_para_que_se_vea()
    {
        var a = new Ajustes { Grosor = 2 };
        Assert.Equal((2, 2, 3, 4, 6), (a.ConTrazo(Trazo.Liso).Grosor, a.ConTrazo(Trazo.Rayas).Grosor, a.ConTrazo(Trazo.Puntos).Grosor, a.ConTrazo(Trazo.Zigzag).Grosor, a.ConTrazo(Trazo.Propio).Grosor));
        Assert.Equal(9, (a with { Grosor = 9 }).ConTrazo(Trazo.Propio).Grosor);
    }

    [Fact]
    public void Guardar_cambiar_y_borrar_patrones()
    {
        string otro = new('1', 48), mas = new('2', 48);
        var a = new Ajustes().ConPatronNuevo(Patron.DeSerie).ConPatronNuevo(otro);
        Assert.Equal((Trazo.Propio, otro), (a.Trazo, a.Patron));
        a = a.ConPatron(0, mas);
        Assert.Equal([mas, otro], a.Patrones);
        Assert.Equal(mas, a.Patron);
        Assert.Equal(Trazo.Propio, a.SinPatron(1).Trazo); // no era el que se usaba
        var sin = a.SinPatron(0);
        Assert.Equal((Trazo.Liso, 1), (sin.Trazo, sin.Patrones.Count));

        Assert.Same(a, a.ConPatronNuevo("mal"));
        var llena = a with { Patrones = [.. Enumerable.Repeat(otro, 20), "mal"] };
        Assert.Equal(Patron.Maximo, llena.Patrones.Count);
        Assert.Same(llena, llena.ConPatronNuevo(mas));
        Assert.Empty((a with { Patrones = null! }).Patrones);
    }

    [Fact]
    public void Los_patrones_propios_pueden_llevar_nombre()
    {
        string unos = new('1', 48), doses = new('2', 48);
        var a = new Ajustes().ConPatronNuevo(unos).ConPatronNuevo(unos).ConNombre(1, "  Olas  del mar ");
        Assert.Equal(["", "Olas  del mar"], a.Patrones.Select(Patron.Nombre));
        a = a.ConPatron(1, doses); // al pintar no se pierde
        Assert.Equal((unos, doses), (a.Patrones[0], Patron.Celdas(a.Patrones[1])));
        Assert.Equal("Olas  del mar", Patron.Nombre(a.Patrones[1]));
        Assert.Equal(doses, a.Patron);
        Assert.Equal(2, (a with { Patrones = [.. a.Patrones, "corto"] }).Patrones.Count);
        Assert.Equal(Trazo.Liso, a.SinPatron(1).Trazo); // aunque tenga nombre, era el que se usaba
        Assert.Equal("", Patron.Nombre(a.ConNombre(1, " ").Patrones[1]));
        Assert.Equal(Patron.NombreMax, Patron.LimpiarNombre(new string('x', 40)).Length);
        Assert.False(Patron.EsGuardado(null));
        Assert.True(a.MismoAspecto(a.ConNombre(0, "Otro"))); // no hay nada que volver a dibujar
    }

    [Fact]
    public void Sin_borde_en_las_esquinas_se_ve_en_ellas_la_separacion_y_los_lados_siguen_igual()
    {
        Assert.False(new Ajustes().Borde(0xFFFFFF, 0).Esquinas);
        Assert.True((new Ajustes() with { ContornoEsquinas = true }).Borde(0xFFFFFF, 0).Esquinas);
        var cinta = Cinta.Crear([new(0, 0), new(200, 0), new(200, 100), new(0, 100)], 4, new Redondeo(12, 8, 8))!;
        Assert.Equal(4, cinta.Tramos.Count(t => t.Esquina));
        var con = new EstiloBorde { Linea = 0xFF8800, Fondo = 0x202020, Grosor = 4 };
        foreach (var t in cinta.Tramos)
        {
            int[] a = new int[t.Zona.Width * t.Zona.Height], b = [.. a];
            new Tinta(con, cinta).Pintar(t, a);
            new Tinta(con with { Esquinas = false }, cinta).Pintar(t, b);
            Assert.Equal(!t.Esquina, a.SequenceEqual(b));
            Assert.Equal(a.Select(c => (uint)c >> 24), b.Select(c => (uint)c >> 24)); // la ventana se ve igual de redonda
            Assert.True(!t.Esquina || b.All(c => (c & 0xFFFFFF) == 0x202020));
        }
    }

    [Fact]
    public void El_aspecto_de_serie_no_toca_lo_demas_ni_los_patrones()
    {
        var a = new Ajustes { Grosor = 9, Radio = 30, Separacion = 20, ColorSegundo = "#112233", Animacion = Animacion.Cometa, Velocidad = 5, ContornoCentral = false, ContornoEsquinas = true, Otras = true }
            .ConPatronNuevo(Patron.DeSerie);
        var s = a.ConAspectoDeSerie();
        Assert.True(s.MismoAspecto(new Ajustes()));
        Assert.False(s.MismoAspecto(a));
        Assert.True(s.Otras);
        Assert.Single(s.Patrones);
    }

    [Fact]
    public void Los_ajustes_dan_el_estilo_y_no_admiten_valores_fuera_de_sitio()
    {
        var a = new Ajustes { Grosor = 99, Radio = -3, Velocidad = 0, Patron = "x", ColorSegundo = "#0000ff", ColorSeparacion = "#101010" };
        Assert.Equal((EstiloBorde.GrosorMax, 0, 1, Patron.DeSerie), (a.Grosor, a.Radio, a.Velocidad, a.Patron));
        var e = a.Borde(Rojo, Negro);
        Assert.Equal((Rojo, Azul, 0x101010, EstiloBorde.GrosorMax), (e.Linea, e.Segundo, e.Fondo, e.Grosor));
        Assert.Equal(1, a.Borde(null, Negro).Grosor);
        Assert.Equal((Negro, null), (new Ajustes().Borde(Rojo, Negro).Fondo, new Ajustes().Borde(Rojo, Negro).Segundo));
        foreach (var otro in new[] { a with { Radio = 5 }, a with { Animacion = Animacion.Latido }, a with { Patron = new string('1', 48) }, a with { ContornoCentral = false } })
        {
            Assert.False(a.MismoAspecto(otro));
        }
    }
}
