using HyperWindows.Nucleo.Geometria;
using HyperWindows.Nucleo.Grupos;
using HyperWindows.Nucleo.Plataforma;
using HyperWindows.Nucleo.Pruebas.Falsos;

namespace HyperWindows.Nucleo.Pruebas.Grupos;

/// <summary>Al soltar en el grupo una ventana de fuera, entra y el grupo pasa a la distribución de una ventana más.</summary>
public sealed class CrecerPruebas
{
    static Rectangle R(int x1, int y1, int x2, int y2) => Rectangle.FromLTRB(x1, y1, x2, y2);

    /// <summary>Grupo al que solo le queda la vecina de arriba a la izquierda.</summary>
    static (nint Centro, nint Vecina) ConUna(Banco b)
    {
        var (c, esq) = b.Grupo();
        foreach (var h in esq.Skip(1))
        {
            b.E.Cerrar(h);
            b.Eventos.Lanzar(TipoEvento.Destruye, h);
            b.Esperar();
        }

        return (c, esq[0]);
    }

    /// <summary>Abre una ventana y la suelta donde diga la guía.</summary>
    static nint Meter(Banco b, Esquina? e)
    {
        var h = b.E.Abrir(R(700, 300, 1300, 700)).H;
        Assert.True(b.Consulta.Estructura(b.E.Principal, h).Entra);
        b.Guia.Proximo = new Destino(b.E.Principal, null, e);
        b.Arrastrar(h, R(720, 300, 1320, 700));
        b.Guia.Proximo = null;
        Assert.NotNull(b.Sesion);
        Assert.True(b.Sesion.Contiene(h));
        return h;
    }

    [Theory]
    [InlineData(Modo.EnL)]
    [InlineData(Modo.Columnas)]
    [InlineData(Modo.Filas)]
    [InlineData(Modo.Molinete)]
    public void De_una_a_cuatro_la_forma_crece_con_cada_ventana(Modo modo)
    {
        using var b = new Banco(modo);
        ConUna(b);
        foreach (var (e, n) in new[] { (Esquina.ArribaDer, 2), (Esquina.AbajoDer, 3), (Esquina.AbajoIzq, 4) })
        {
            Meter(b, e);
            Assert.Equal(n, b.Sesion!.Miembros.Count);
            Assert.Equal(b.Estado.ModoPara(n), b.Sesion.Modo);
        }

        Assert.Equal(modo, b.Sesion!.Modo);
        Assert.Equal(4, b.Sesion.Ocupadas.Count);
        Assert.True(b.Consulta.Estructura(b.E.Principal, 12345) is { Entra: true, Completo: true }); // completo, pero caben más
    }

    [Fact]
    public void Usa_la_elegida_para_una_mas_y_no_apunta_ninguna()
    {
        using var b = new Banco();
        ConUna(b);
        b.Estado.Fijar(2, Modo.Columnas);
        b.Estado.Fijar(3, Modo.Abanico);
        var avisos = new List<Preferencia>();
        b.Consulta.Preferido += (_, x) => avisos.Add(x);
        Meter(b, Esquina.ArribaDer);
        Assert.Equal(Modo.Columnas, b.Sesion!.Modo);
        Meter(b, Esquina.AbajoDer);
        Assert.Equal(Modo.Abanico, b.Sesion!.Modo);
        Meter(b, Esquina.AbajoIzq);
        Assert.Equal(Modo.EnL, b.Sesion!.Modo);
        Assert.Empty(avisos);
    }

    [Fact]
    public void Al_entrar_donde_ya_hay_una_esa_se_aparta_en_su_columna()
    {
        using var b = new Banco(Modo.Columnas);
        var (_, vecina) = ConUna(b);
        Meter(b, Esquina.ArribaDer);
        var nueva = Meter(b, Esquina.ArribaIzq);
        Assert.Equal(R(0, 0, 472, 512), b.E[nueva].Marco);
        Assert.Equal(R(0, 520, 472, 1032), b.E[vecina].Marco);
    }

    [Fact]
    public void En_filas_se_aparta_en_su_fila()
    {
        using var b = new Banco(Modo.Filas);
        var (_, vecina) = ConUna(b);
        Meter(b, Esquina.AbajoDer);
        Meter(b, Esquina.ArribaIzq);
        Assert.Equal(Esquina.ArribaDer, b.Sesion!.Miembro(vecina)!.Esquina);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Con_la_central_casi_a_pantalla_completa_deja_sitio_a_los_dos_lados(bool alCentro)
    {
        using var b = new Banco(Modo.Columnas);
        var (c, _) = ConUna(b);
        b.Acciones.EmpezarEstirar(c);
        b.Acciones.Estirar(c, b.E[c].Marco, Borde.Izq, -2000);
        b.Acciones.TerminarEstirar(c);
        b.Esperar();
        Meter(b, alCentro ? null : Esquina.ArribaDer);
        Assert.Equal(R(328, 0, 1592, 1032), b.E[b.Sesion!.Centro].Marco);
        Assert.Equal(alCentro, b.Sesion.Centro != c);
        Assert.All(b.Sesion.Miembros, m => Assert.Equal(320, b.E[m.Ventana].Marco.Width));
    }

    [Fact]
    public void Una_que_se_saco_a_mano_puede_volver()
    {
        using var b = new Banco(Modo.Columnas);
        ConUna(b);
        var h = Meter(b, Esquina.ArribaDer);
        b.Arrastrar(h, R(900, 200, 1500, 600));
        Assert.Null(b.Sesion?.Miembro(h));
        Assert.True(b.Consulta.Estructura(b.E.Principal, h).Entra);
        b.Guia.Proximo = new Destino(b.E.Principal, null, Esquina.ArribaDer);
        b.Arrastrar(h, R(1000, 200, 1600, 600));
        Assert.NotNull(b.Sesion?.Miembro(h));
        Assert.DoesNotContain(h, b.Estado.Sueltas);
    }

    [Fact]
    public void Sin_grupo_y_sin_distribucion_usa_la_general()
    {
        using var b = new Banco(Modo.Columnas);
        var h = b.E.Abrir(R(0, 0, 500, 400)).H;
        b.Acciones.ColocarEn(h, b.E.Principal, null, null);
        Assert.Equal(R(480, 0, 1440, 1032), b.E[h].Marco);
    }
}
