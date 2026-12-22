using HyperWindows.Nucleo.Geometria;
using HyperWindows.Nucleo.Grupos;
using HyperWindows.Nucleo.Plataforma;
using HyperWindows.Nucleo.Pruebas.Falsos;

namespace HyperWindows.Nucleo.Pruebas.Grupos;

/// <summary>Si al estirar queda un hueco, otra ventana lo puede ocupar justo y las demás conservan su tamaño.</summary>
public sealed class HuecosPruebas
{
    static readonly Rectangle Area = new(0, 0, 1920, 1032);

    static Rectangle R(int x1, int y1, int x2, int y2) => Rectangle.FromLTRB(x1, y1, x2, y2);

    /// <summary>Suelta la ventana en ese punto, como lo haría la guía.</summary>
    static void Soltar(Banco b, nint h, Point p)
    {
        var hueco = b.Consulta.Estructura(b.E.Principal, h).LibreEn(p);
        Assert.NotNull(hueco);
        b.Guia.Proximo = new Destino(b.E.Principal, null, null, Hueco: hueco);
        b.Arrastrar(h, b.E[h].Marco with { X = p.X - 50, Y = p.Y - 10 });
        b.Guia.Proximo = null;
    }

    static nint Nueva(Banco b) => b.E.Abrir(R(700, 300, 1300, 700)).H;

    static Dictionary<nint, Rectangle> Sitios(Banco b) => b.Sesion!.Miembros.Select(m => m.Ventana).Append(b.Sesion.Centro).ToDictionary(h => h, h => b.E[h].Marco);

    [Fact]
    public void Sin_huecos_no_se_ofrece_ninguno()
    {
        foreach (var m in new[] { Modo.EnL, Modo.Columnas, Modo.Filas, Modo.Molinete })
        {
            using var b = new Banco(m);
            b.Grupo();
            Assert.Empty(b.Consulta.Estructura(b.E.Principal, Nueva(b)).Libres!);
        }
    }

    [Theory]
    [InlineData(Modo.Columnas)]
    [InlineData(Modo.Molinete)]
    [InlineData(Modo.EnL)]
    public void La_nueva_ocupa_justo_el_hueco_y_las_demas_no_se_mueven(Modo modo)
    {
        using var b = new Banco(modo);
        var (_, esq) = b.Grupo();
        var r = b.E[esq[0]].Marco;
        b.Arrastrar(esq[0], r with { Y = 200, Height = r.Bottom - 200 }); // por el borde de la pantalla: nadie lo sigue
        var antes = Sitios(b);

        var h = Nueva(b);
        Soltar(b, h, new Point(100, 100));
        Assert.Equal(R(r.Left, 0, r.Right, 192), b.E[h].Marco);
        Assert.Equal(5, b.Sesion!.Miembros.Count);
        Assert.All(antes, x => Assert.Equal(x.Value, b.E[x.Key].Marco));

        b.Motor.Refrescar(); // y así se queda
        b.Esperar();
        Assert.Equal(R(r.Left, 0, r.Right, 192), b.E[h].Marco);
        Assert.All(antes, x => Assert.Equal(x.Value, b.E[x.Key].Marco));
    }

    [Fact]
    public void Bajo_la_central_encogida_tambien_y_aunque_falten_ventanas()
    {
        using var b = new Banco(Modo.Columnas);
        b.Motor.Preferir(3, Modo.Filas);
        b.Motor.Preferir(2, Modo.Columnas);
        var (c, esq) = b.Grupo();
        b.E.Cerrar(esq[1]);
        b.Eventos.Lanzar(TipoEvento.Destruye, esq[1]);
        b.E.Cerrar(esq[2]);
        b.Eventos.Lanzar(TipoEvento.Destruye, esq[2]);
        b.Esperar();
        var m = b.E[c].Marco;
        b.Arrastrar(c, m with { Height = 600 });
        var antes = Sitios(b);
        var modo = b.Sesion!.Modo;

        var h = Nueva(b);
        Soltar(b, h, new Point(900, 900));
        Assert.Equal(R(m.Left, 608, m.Right, 1032), b.E[h].Marco);
        Assert.Equal(modo, b.Sesion.Modo); // aunque para tres prefiera otra: no se recoloca nada
        Assert.All(antes, x => Assert.Equal(x.Value, b.E[x.Key].Marco));
    }

    [Fact]
    public void Una_del_grupo_se_puede_llevar_al_hueco_y_deja_libre_su_sitio()
    {
        using var b = new Banco(Modo.Columnas);
        var (c, esq) = b.Grupo();
        b.Arrastrar(c, b.E[c].Marco with { Height = 600 });
        var suyo = b.E[esq[0]].Marco;
        var antes = Sitios(b);
        Soltar(b, esq[0], new Point(900, 900));
        Assert.Equal(608, b.E[esq[0]].Marco.Top);
        Assert.Equal(4, b.Sesion!.Miembros.Count);
        Assert.All(antes.Where(x => x.Key != esq[0]), x => Assert.Equal(x.Value, b.E[x.Key].Marco));
        Assert.Equal(suyo, b.Consulta.Estructura(b.E.Principal, Nueva(b)).LibreEn(new Point(100, 100)));
        Assert.Null(b.Consulta.Estructura(b.E.Principal, c).Libres); // la central, no
    }

    [Fact]
    public void Se_sigue_pudiendo_cambiar_dos_y_al_entrar_otra_fuera_de_los_huecos_se_reparte()
    {
        using var b = new Banco(Modo.Columnas);
        var (c, esq) = b.Grupo();
        b.Arrastrar(c, b.E[c].Marco with { Height = 600 });
        var h = Nueva(b);
        Soltar(b, h, new Point(900, 900));
        var (uno, dos) = (b.E[esq[0]].Marco, b.E[esq[1]].Marco);
        b.Acciones.ColocarEn(esq[0], b.E.Principal, Modo.Columnas, Esquina.ArribaDer);
        b.Esperar();
        Assert.Equal((dos, uno), (b.E[esq[0]].Marco, b.E[esq[1]].Marco));
        Assert.True(b.Sesion!.Rellena);

        b.Acciones.ColocarEn(Nueva(b), b.E.Principal, null, Esquina.AbajoIzq);
        b.Esperar();
        Assert.False(b.Sesion.Rellena);
        Assert.False(b.Sesion.TieneFormas);
        Assert.Equal(6, b.Sesion.Miembros.Count);
    }

    [Fact]
    public void No_se_ofrece_si_no_cabe_o_hay_alguna_minimizada_y_no_entran_mas_de_la_cuenta()
    {
        using var b = new Banco(Modo.Columnas);
        var (c, esq) = b.Grupo();
        b.Arrastrar(c, b.E[c].Marco with { Height = 800 });
        var h = Nueva(b);
        Assert.Single(b.Consulta.Estructura(b.E.Principal, h).Libres!);
        b.E[h].Minimo = new Size(300, 400);
        Assert.Empty(b.Consulta.Estructura(b.E.Principal, h).Libres!);
        b.E[h].Minimo = default;
        b.E[esq[0]].Minimizada = true;
        Assert.Empty(b.Consulta.Estructura(b.E.Principal, h).Libres!);
        b.E[esq[0]].Minimizada = false;

        b.Acciones.Rellenar(c, b.E.Principal, R(480, 808, 1440, 1032)); // la central no va a un hueco
        Assert.False(b.Sesion!.Rellena);
        while (b.Sesion.CabeOtra)
        {
            b.Acciones.ColocarEn(Nueva(b), b.E.Principal, null, Esquina.AbajoIzq);
        }

        b.Acciones.Rellenar(h, b.E.Principal, R(480, 808, 1440, 1032));
        Assert.Null(b.Sesion.Miembro(h));
    }

    [Fact]
    public void Huecos_maximos()
    {
        Assert.Equal([Area], Huecos.De(Area, [], 8, default));
        Assert.Empty(Huecos.De(Area, [Area], 8, new Size(1, 1)));

        // Alrededor de una esquina ocupada queda una L: dos rectángulos que se pisan.
        Assert.Equal([R(968, 0, 1920, 1032), R(0, 508, 1920, 1032)], Huecos.De(Area, [R(0, 0, 960, 500)], 8, new Size(160, 100)).OrderByDescending(r => r.X));
        Assert.Equal([R(0, 0, 1920, 292)], Huecos.De(Area, [R(0, 300, 1920, 950)], 8, new Size(160, 100))); // la tira de abajo es muy baja
    }
}
