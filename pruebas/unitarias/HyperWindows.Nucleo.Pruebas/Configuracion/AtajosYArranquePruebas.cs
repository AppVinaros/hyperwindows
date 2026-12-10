using HyperWindows.Nucleo.Configuracion;

namespace HyperWindows.Nucleo.Pruebas.Configuracion;

public class AtajoPruebas
{
    static readonly NombresAtajo Nombres = new(t => "Tecla" + t);

    [Fact]
    public void Sin_atajo() => Assert.Equal("Sin atajo", Nombres.Nombre(Atajo.Ninguno));

    [Fact]
    public void Modificadores_en_orden_y_letra() =>
        Assert.Equal("Ctrl+Alt+Mayús+Tecla67", Nombres.Nombre(new Atajo(Atajo.Mayus | Atajo.Alt | Atajo.Control | 'C')));

    [Theory]
    [InlineData(0x25, "Izquierda")]
    [InlineData(0x27, "Derecha")]
    [InlineData(0x26, "Arriba")]
    [InlineData(0x28, "Abajo")]
    [InlineData(0x20, "Espacio")]
    [InlineData(0x0D, "Intro")]
    [InlineData(0x21, "Re Pág")]
    [InlineData(0x22, "Av Pág")]
    [InlineData(0x24, "Inicio")]
    [InlineData(0x23, "Fin")]
    [InlineData(0x2D, "Insert")]
    [InlineData('0', "0")]
    [InlineData('9', "9")]
    [InlineData('/', "Tecla47")]
    [InlineData(':', "Tecla58")]
    public void Teclas_con_nombre_propio(int tecla, string nombre) => Assert.Equal("Alt+" + nombre, Nombres.Nombre(new Atajo(Atajo.Alt | tecla)));

    [Fact]
    public void Partes_del_atajo()
    {
        var a = new Atajo(Atajo.Control | 'K');
        Assert.Equal('K', a.Tecla);
        Assert.True(a.ConControl);
        Assert.False(a.ConAlt);
        Assert.False(a.ConMayus);
        Assert.False(a.Vacio);
        Assert.True(Atajo.Ninguno.Vacio);
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(Atajo.Control | 'K', true)]
    [InlineData(Atajo.Alt | 'K', true)]
    [InlineData(Atajo.Mayus | 'K', false)]
    [InlineData('K', false)]
    public void Valido_solo_con_Ctrl_o_Alt(int valor, bool valido) => Assert.Equal(valido, new Atajo(valor).Valido);
}

sealed class RegistroEnMemoria : IRegistroUsuario
{
    public Dictionary<(string, string), object> Valores { get; } = [];

    public object? Leer(string clave, string nombre) => Valores.GetValueOrDefault((clave, nombre));

    public void Escribir(string clave, string nombre, string valor) => Valores[(clave, nombre)] = valor;

    public void Borrar(string clave, string nombre) => Valores.Remove((clave, nombre));
}

public class ArranquePruebas
{
    const string Exe = @"C:\Programas\HyperWindows\HyperWindows.exe";

    [Fact]
    public void Sin_valor_no_arranca() => Assert.False(new ArranqueConWindows(new RegistroEnMemoria(), Exe).Activo);

    [Fact]
    public void Activar_escribe_la_orden_y_quita_el_veto_del_administrador_de_tareas()
    {
        var r = new RegistroEnMemoria();
        r.Valores[(ArranqueConWindows.ClavePermiso, ArranqueConWindows.Nombre)] = new byte[] { 3, 0, 0 };
        var a = new ArranqueConWindows(r, Exe) { Activo = true };
        Assert.Equal($"\"{Exe}\" --inicio", r.Valores[(ArranqueConWindows.ClaveRun, ArranqueConWindows.Nombre)]);
        Assert.False(r.Valores.ContainsKey((ArranqueConWindows.ClavePermiso, ArranqueConWindows.Nombre)));
        Assert.True(a.Activo);
    }

    [Fact]
    public void Desactivar_borra_el_valor()
    {
        var r = new RegistroEnMemoria();
        var a = new ArranqueConWindows(r, Exe) { Activo = true };
        a.Activo = false;
        Assert.Empty(r.Valores);
        Assert.False(a.Activo);
    }

    [Fact]
    public void Vetado_en_el_administrador_de_tareas_cuenta_como_apagado()
    {
        var r = new RegistroEnMemoria();
        var a = new ArranqueConWindows(r, Exe) { Activo = true };
        r.Valores[(ArranqueConWindows.ClavePermiso, ArranqueConWindows.Nombre)] = new byte[] { 3 };
        Assert.False(a.Activo);
        r.Valores[(ArranqueConWindows.ClavePermiso, ArranqueConWindows.Nombre)] = new byte[] { 2 };
        Assert.True(a.Activo);
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData(new byte[0], true)]
    [InlineData(new byte[] { 2, 0 }, true)]
    [InlineData(new byte[] { 3, 0 }, false)]
    [InlineData(new byte[] { 1 }, false)]
    public void Aprobado_segun_el_primer_byte(byte[]? permiso, bool aprobado) => Assert.Equal(aprobado, ArranqueConWindows.Aprobado(permiso));

    [Fact]
    public void Un_permiso_que_no_es_binario_no_veta() => Assert.True(ArranqueConWindows.Aprobado("texto"));
}
