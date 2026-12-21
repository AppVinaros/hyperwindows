using System.Text.Json;
using HyperWindows.Nucleo.Terminal;

namespace HyperWindows.Nucleo.Pruebas.Terminal;

public class TextoConsolaPruebas
{
    [Fact]
    public void Los_caracteres_de_control_salen_como_espacios() => Assert.Equal("a b c", TextoConsola.Celdas(['a', '\t', 'b', (char)31, 'c']));

    [Fact]
    public void Los_emojis_en_dos_celdas_se_conservan()
    {
        var cara = "😀";
        Assert.Equal("x" + cara + "y", TextoConsola.Celdas(['x', cara[0], cara[1], 'y']));
    }

    [Fact]
    public void Una_mitad_suelta_se_borra()
    {
        var cara = "😀";
        Assert.Equal("  a", TextoConsola.Celdas([cara[1], cara[0], 'a']));
        Assert.Equal("a ", TextoConsola.Celdas(['a', cara[0]]));
        Assert.Equal(cara + " ", TextoConsola.Celdas([cara[0], cara[1], cara[1]]));
    }

    [Fact]
    public void El_espacio_se_conserva() => Assert.Equal(" ~", TextoConsola.Celdas([' ', '~']));

    [Fact]
    public void Lineas_sin_retornos_ni_espacios_al_final() => Assert.Equal(["uno", "  dos", ""], TextoConsola.Lineas("uno  \r\n  dos\r\n"));

    [Fact]
    public void Parecido_cuenta_las_filas_largas_que_coinciden()
    {
        Assert.Equal(0.5, TextoConsola.Parecido(["hola mundo", "adios mundo", "ab"], ["hola mundo", "otra cosa"]));
        Assert.Equal(1.0, TextoConsola.Parecido(["hola mundo"], ["x", "hola mundo"]));
    }

    [Fact]
    public void Parecido_con_filas_cortas_vale_0_7_si_estan_todas()
    {
        Assert.Equal(0.7, TextoConsola.Parecido(["ab", "", "cd"], ["cd", "ab"]));
        Assert.Equal(0, TextoConsola.Parecido(["ab", "ce"], ["ab"]));
        Assert.Equal(0, TextoConsola.Parecido(["", ""], ["", "x"]));
        Assert.Equal(0, TextoConsola.Parecido([], ["x"]));
    }

    [Fact]
    public void Parecido_con_filas_de_cuatro_letras_ya_cuentan() => Assert.Equal(0, TextoConsola.Parecido(["abcd"], ["abc"]));
}

public class MarcoConsolaPruebas
{
    static MarcoConsola M(string texto, int[] atr, int cx = 0) => new(3, 2, texto, atr, cx, 1, true);

    [Fact]
    public void Filas_sin_segundas_mitades_ni_espacios_finales()
    {
        var m = M("a一 b  ", [0, 0x100, 0x200, 0, 0, 0]);
        Assert.Equal(["a一", "b"], m.Filas());
    }

    [Fact]
    public void Igual_compara_todo()
    {
        var a = M("abcdef", [1, 2, 3, 4, 5, 6]);
        Assert.True(a.Igual(M("abcdef", [1, 2, 3, 4, 5, 6])));
        Assert.False(a.Igual(null));
        Assert.False(a.Igual(M("abcdeX", [1, 2, 3, 4, 5, 6])));
        Assert.False(a.Igual(M("abcdef", [1, 2, 3, 4, 5, 7])));
        Assert.False(a.Igual(M("abcdef", [1, 2, 3, 4, 5, 6], cx: 1)));
        Assert.False(a.Igual(a with { CursorVisible = false }));
        Assert.False(a.Igual(a with { CursorY = 0 }));
        Assert.False(a.Igual(a with { Ancho = 2 }));
        Assert.False(a.Igual(a with { Alto = 1 }));
    }
}

public class MensajesPruebas
{
    [Fact]
    public void Corte_con_y_sin_rectangulo()
    {
        Assert.Equal("""{"t":"corte","r":{"x1":1,"y1":2,"x2":11,"y2":22}}""", MensajesPagina.Corte(Corte.De(new Rectangle(1, 2, 10, 20))));
        Assert.Equal("""{"t":"corte","r":null}""", MensajesPagina.Corte(null));
    }

    [Fact]
    public void Texto_y_pegar()
    {
        Assert.Equal("""{"t":"texto","s":"hola\r\n"}""", MensajesPagina.Texto("hola\r\n"));
        Assert.Equal("""{"t":"pegar","s":"x"}""", MensajesPagina.Pegar("x"));
    }

    [Fact]
    public void Raton_con_evento_posicion_y_clics()
    {
        Assert.Equal("""{"t":"raton","e":"abajo","x":10,"y":20,"n":2}""", MensajesPagina.Raton(EventoRaton.Abajo, 10, 20, 2));
        Assert.Equal("""{"t":"raton","e":"mueve","x":1,"y":2,"n":1}""", MensajesPagina.Raton(EventoRaton.Mueve, 1, 2));
        Assert.Equal("""{"t":"raton","e":"arriba","x":0,"y":0,"n":1}""", MensajesPagina.Raton(EventoRaton.Arriba, 0, 0));
    }

    [Fact]
    public void Marco_con_todos_los_campos()
    {
        var json = MensajesPagina.Marco(new MarcoConsola(2, 1, "ab", [7, 7], 1, 0, true), true);
        using var d = JsonDocument.Parse(json);
        var r = d.RootElement;
        Assert.Equal("marco", r.GetProperty("t").GetString());
        Assert.Equal(2, r.GetProperty("w").GetInt32());
        Assert.Equal(1, r.GetProperty("h").GetInt32());
        Assert.Equal("ab", r.GetProperty("s").GetString());
        Assert.Equal(2, r.GetProperty("a").GetArrayLength());
        Assert.Equal(1, r.GetProperty("cx").GetInt32());
        Assert.Equal(0, r.GetProperty("cy").GetInt32());
        Assert.True(r.GetProperty("cv").GetBoolean());
        Assert.True(r.GetProperty("foco").GetBoolean());
        Assert.Throws<ArgumentNullException>(() => MensajesPagina.Marco(null!, false));
    }

    [Theory]
    [InlineData("""{"t":"tamano","c":80,"f":24}""", TipoPeticion.Tamano, "", 80, 24)]
    [InlineData("""{"t":"tamano","c":1,"f":9999}""", TipoPeticion.Tamano, "", 10, 500)]
    [InlineData("""{"t":"tamano","c":5000,"f":1}""", TipoPeticion.Tamano, "", 1000, 3)]
    [InlineData("""{"t":"teclas","s":"ls\r"}""", TipoPeticion.Teclas, "ls\r", 0, 0)]
    [InlineData("""{"t":"copiar","s":"x"}""", TipoPeticion.Copiar, "x", 0, 0)]
    [InlineData("""{"t":"pegar"}""", TipoPeticion.Pegar, "", 0, 0)]
    [InlineData("""{"t":"titulo","s":"PowerShell"}""", TipoPeticion.Titulo, "PowerShell", 0, 0)]
    [InlineData("""{"t":"titulo"}""", TipoPeticion.Titulo, "", 0, 0)]
    [InlineData("""{"t":"teclas","s":null}""", TipoPeticion.Teclas, "", 0, 0)]
    [InlineData("""{"t":"otra"}""", TipoPeticion.Desconocida, "", 0, 0)]
    [InlineData("""{"t":"tamano"}""", TipoPeticion.Desconocida, "", 0, 0)]
    [InlineData("""{"t":"tamano","c":"a","f":1}""", TipoPeticion.Desconocida, "", 0, 0)]
    [InlineData("""{"x":1}""", TipoPeticion.Desconocida, "", 0, 0)]
    [InlineData("""[1,2]""", TipoPeticion.Desconocida, "", 0, 0)]
    [InlineData("""{"t":5}""", TipoPeticion.Desconocida, "", 0, 0)]
    [InlineData("no es json", TipoPeticion.Desconocida, "", 0, 0)]
    public void Peticiones_de_la_pagina(string json, TipoPeticion tipo, string texto, int c, int f) =>
        Assert.Equal(new PeticionPagina(tipo, texto, c, f), PeticionPagina.Leer(json));
}
