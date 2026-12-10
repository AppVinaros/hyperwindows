using HyperWindows.Nucleo.Arranque;
using HyperWindows.Nucleo.Geometria;

namespace HyperWindows.Nucleo.Pruebas.Arranque;

public class LineaDeOrdenesPruebas
{
    [Fact]
    public void Sin_argumentos_abre_la_ventana() => Assert.Equal(new OrdenAbrir(false, null), LineaDeOrdenes.Leer([]));

    [Fact]
    public void Con_inicio_se_queda_en_la_bandeja() => Assert.Equal(new OrdenAbrir(true, null), LineaDeOrdenes.Leer(["--inicio"]));

    [Fact]
    public void Lo_que_no_se_entiende_abre_la_ventana() => Assert.Equal(new OrdenAbrir(false, null), LineaDeOrdenes.Leer(["--otra", "x"]));

    [Fact]
    public void Salir() => Assert.IsType<OrdenSalir>(LineaDeOrdenes.Leer(["--salir"]));

    [Fact]
    public void Espejo_con_la_ventana() => Assert.Equal(new OrdenEspejo(123456), LineaDeOrdenes.Leer(["--espejo", "123456"]));

    [Theory]
    [InlineData("abc")]
    [InlineData("")]
    public void Espejo_sin_numero_abre_la_ventana(string v) => Assert.Equal(new OrdenAbrir(false, null), LineaDeOrdenes.Leer(["--espejo", v]));

    [Fact]
    public void Espejo_sin_ventana_abre_la_ventana() => Assert.IsType<OrdenAbrir>(LineaDeOrdenes.Leer(["--espejo"]));

    [Theory]
    [InlineData("EnL", Modo.EnL, false)]
    [InlineData("EnLR", Modo.EnL, true)]
    [InlineData("Molinete", Modo.Molinete, false)]
    [InlineData("Columnas", Modo.Columnas, false)]
    public void Modo_de_pruebas(string modo, Modo m, bool otras) =>
        Assert.Equal(new OrdenAbrir(true, new ModoPrueba("PRUEBA-VA", m, otras)), LineaDeOrdenes.Leer(["--solo-titulo", "PRUEBA-VA", modo]));

    [Fact]
    public void Modo_de_pruebas_desconocido_abre_normal() =>
        Assert.Equal(new OrdenAbrir(false, null), LineaDeOrdenes.Leer(["--solo-titulo", "X", "Triangulo"]));

    [Fact]
    public void Modo_de_pruebas_incompleto_abre_normal() =>
        Assert.Equal(new OrdenAbrir(false, null), LineaDeOrdenes.Leer(["--solo-titulo", "X"]));

    [Fact]
    public void Terminal_sin_nada() => Assert.Equal(new OrdenTerminal(null, null, null), LineaDeOrdenes.Leer(["--terminal"]));

    [Fact]
    public void Terminal_con_carpeta_titulo_y_orden() =>
        Assert.Equal(new OrdenTerminal(@"C:\x y", "Mi título", "cmd /k \"echo hola\""),
            LineaDeOrdenes.Leer(["--terminal", "-d", @"C:\x y", "--titulo", "Mi título", "cmd", "/k", "echo hola"]));

    [Fact]
    public void Terminal_la_orden_puede_llevar_guiones() =>
        Assert.Equal(new OrdenTerminal(null, null, "git -d x"), LineaDeOrdenes.Leer(["--terminal", "git", "-d", "x"]));

    [Fact]
    public void Terminal_un_guion_suelto_al_final_es_la_orden() =>
        Assert.Equal(new OrdenTerminal(null, null, "-d"), LineaDeOrdenes.Leer(["--terminal", "-d"]));

    [Fact]
    public void Unir_pone_comillas_solo_si_hay_espacios() => Assert.Equal("a \"b c\" d", LineaDeOrdenes.Unir(["a", "b c", "d"]));

    [Fact]
    public void Programa_por_defecto() => Assert.Equal("powershell.exe -NoLogo", LineaDeOrdenes.ProgramaPorDefecto);
}
