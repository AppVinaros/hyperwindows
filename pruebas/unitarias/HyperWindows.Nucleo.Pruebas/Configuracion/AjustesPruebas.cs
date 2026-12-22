using HyperWindows.Nucleo.Configuracion;
using HyperWindows.Nucleo.Geometria;

namespace HyperWindows.Nucleo.Pruebas.Configuracion;

/// <summary>Traductor de teclas mínimo, con los nombres de <c>Keys</c> que usan las pruebas.</summary>
sealed class TeclasDePrueba : ITraductorTeclas
{
    static readonly Dictionary<string, int> Nombres = new(StringComparer.Ordinal)
    {
        ["C"] = 0x43,
        ["D"] = 0x44,
        ["F5"] = 0x74,
        ["Control"] = Atajo.Control,
        ["Alt"] = Atajo.Alt,
        ["Shift"] = Atajo.Mayus,
        ["None"] = 0,
    };

    public int? Leer(string texto)
    {
        int v = 0;
        foreach (var p in texto.Split(',', StringSplitOptions.TrimEntries))
        {
            if (!Nombres.TryGetValue(p, out var n))
            {
                return null;
            }

            v |= n;
        }

        return v;
    }

    public string Escribir(int valor) =>
        string.Join(", ", Nombres.Where(n => n.Value != 0 && (n.Value > 0xFFFF ? (valor & n.Value) != 0 : (valor & 0xFFFF) == n.Value)).Select(n => n.Key).DefaultIfEmpty("None"));
}

sealed class ArchivosEnMemoria : IArchivos
{
    public Dictionary<string, string> Contenido { get; } = [];
    public Exception? FalloAlEscribir { get; set; }
    public Exception? FalloAlLeer { get; set; }

    public string Leer(string ruta) => FalloAlLeer is { } e ? throw e : Contenido.TryGetValue(ruta, out var t) ? t : throw new FileNotFoundException(ruta);

    public void Escribir(string ruta, string texto)
    {
        if (FalloAlEscribir is { } e)
        {
            throw e;
        }

        Contenido[ruta] = texto;
    }

    public void Reemplazar(string origen, string destino)
    {
        Contenido[destino] = Contenido[origen];
        Contenido.Remove(origen);
    }
}

public class AjustesPruebas
{
    const string Ruta = "ajustes.json";

    // Archivo tal como lo guarda la versión 1.2.0.
    const string Antiguo = """
        {
          "Activo": true,
          "Modo": "Molinete",
          "Automatico": false,
          "Huecos": true,
          "Panel": true,
          "Texto": true,
          "Otras": false,
          "Separacion": 12,
          "Contorno": "Naranja",
          "AtajoCentrar": "C, Control, Alt",
          "AtajoDistribucion": "F5, Control",
          "Excluidas": null,
          "TutorialVisto": true
        }
        """;

    static (AlmacenAjustes Almacen, ArchivosEnMemoria Archivos) Nuevo()
    {
        var a = new ArchivosEnMemoria();
        return (new AlmacenAjustes(a, Ruta, new TeclasDePrueba()), a);
    }

    [Fact]
    public void Valores_de_serie()
    {
        var a = new Ajustes();
        Assert.True(a.Activo && a.Automatico && a.Huecos && a.Panel && a.Texto);
        Assert.False(a.Otras || a.TutorialVisto);
        Assert.Equal(Modo.EnL, a.Modo);
        Assert.Equal(8, a.Separacion);
        Assert.Equal(Contorno.Gris, a.Contorno);
        Assert.Equal(new Atajo(Atajo.Control | Atajo.Alt | 'C'), a.AtajoCentrar);
        Assert.Equal(new Atajo(Atajo.Control | Atajo.Alt | 'D'), a.AtajoDistribucion);
        Assert.Empty(a.Excluidas);
    }

    [Theory]
    [InlineData(-3, 0)]
    [InlineData(30, 24)]
    [InlineData(10, 10)]
    public void La_separacion_se_limita(int pedida, int queda) => Assert.Equal(queda, new Ajustes { Separacion = pedida }.Separacion);

    [Fact]
    public void Lee_el_archivo_de_la_version_anterior()
    {
        var (almacen, archivos) = Nuevo();
        archivos.Contenido[Ruta] = Antiguo;
        var a = almacen.Leer();
        Assert.Equal(Modo.Molinete, a.Modo);
        Assert.False(a.Automatico);
        Assert.Equal(12, a.Separacion);
        Assert.Equal(Contorno.Naranja, a.Contorno);
        Assert.Equal(Atajo.CtrlAlt('c'), a.AtajoCentrar);
        Assert.Equal(new Atajo(Atajo.Control | 0x74), a.AtajoDistribucion);
        Assert.Empty(a.Excluidas);
        Assert.True(a.TutorialVisto);
    }

    [Fact]
    public void Lo_que_falta_en_el_archivo_toma_el_valor_de_serie()
    {
        var (almacen, archivos) = Nuevo();
        archivos.Contenido[Ruta] = """{ "Modo": "Columnas", "Separacion": 99, "AtajoCentrar": 131140 }""";
        var a = almacen.Leer();
        Assert.Equal(Modo.Columnas, a.Modo);
        Assert.Equal(24, a.Separacion);
        Assert.True(a.Activo);
        Assert.Equal(new Atajo(131140), a.AtajoCentrar);
        Assert.Equal(new Ajustes().AtajoDistribucion, a.AtajoDistribucion);
    }

    [Theory]
    [InlineData("no es json")]
    [InlineData("""{ "Modo": "Triangulo" }""")]
    [InlineData("""{ "AtajoCentrar": "Tecla, Rara" }""")]
    [InlineData("""{ "AtajoCentrar": true }""")]
    [InlineData("null")]
    public void Un_archivo_danado_da_los_de_serie(string contenido)
    {
        var (almacen, archivos) = Nuevo();
        archivos.Contenido[Ruta] = contenido;
        Assert.Equal(new Ajustes(), almacen.Leer());
    }

    [Fact]
    public void Sin_archivo_da_los_de_serie() => Assert.Equal(new Ajustes(), Nuevo().Almacen.Leer());

    [Fact]
    public void Sin_permiso_para_leer_da_los_de_serie()
    {
        var (almacen, archivos) = Nuevo();
        archivos.FalloAlLeer = new UnauthorizedAccessException();
        Assert.Equal(new Ajustes(), almacen.Leer());
    }

    [Fact]
    public void Guardar_y_leer_da_lo_mismo()
    {
        var (almacen, archivos) = Nuevo();
        var a = new Ajustes { Modo = Modo.Columnas, Otras = true, Separacion = 3, Contorno = Contorno.Windows, Excluidas = ["notepad", "Spotify"], AtajoDistribucion = Atajo.Ninguno };
        Assert.True(almacen.Guardar(a));
        Assert.False(archivos.Contenido.ContainsKey(Ruta + ".nuevo"));
        var b = almacen.Leer();
        Assert.True(a.MismasExcluidas(b));
        Assert.Equal(a with { Excluidas = b.Excluidas, Patrones = b.Patrones }, b);
    }

    [Fact]
    public void Guarda_los_atajos_con_el_nombre_de_las_teclas()
    {
        var (almacen, archivos) = Nuevo();
        almacen.Guardar(new Ajustes());
        Assert.Contains("\"AtajoCentrar\": \"C, Control, Alt\"", archivos.Contenido[Ruta], StringComparison.Ordinal);
        Assert.Contains("\"Modo\": \"EnL\"", archivos.Contenido[Ruta], StringComparison.Ordinal);
    }

    [Fact]
    public void Si_no_se_puede_escribir_devuelve_false()
    {
        var (almacen, archivos) = Nuevo();
        archivos.FalloAlEscribir = new IOException();
        Assert.False(almacen.Guardar(new Ajustes()));
        archivos.FalloAlEscribir = new UnauthorizedAccessException();
        Assert.False(almacen.Guardar(new Ajustes()));
    }

    [Fact]
    public void Mismas_excluidas_sin_mirar_mayusculas()
    {
        var a = new Ajustes { Excluidas = ["Notepad"] };
        Assert.True(a.MismasExcluidas(new Ajustes { Excluidas = ["notepad"] }));
        Assert.False(a.MismasExcluidas(new Ajustes()));
        Assert.Throws<ArgumentNullException>(() => a.MismasExcluidas(null!));
    }

    [Theory]
    [InlineData(Modo.EnL, Modo.Molinete)]
    [InlineData(Modo.Molinete, Modo.Columnas)]
    [InlineData(Modo.Columnas, Modo.Filas)]
    [InlineData(Modo.Filas, Modo.EnL)]
    public void Siguiente_distribucion(Modo m, Modo s) => Assert.Equal(s, Ajustes.Siguiente(m));

    [Fact]
    public void Archivos_del_disco_escriben_leen_y_reemplazan()
    {
        var carpeta = Path.Join(Path.GetTempPath(), "hw-pruebas-" + Guid.NewGuid().ToString("N"));
        try
        {
            var d = new ArchivosDelDisco();
            var a = Path.Join(carpeta, "sub", "a.txt");
            var b = Path.Join(carpeta, "sub", "b.txt");
            d.Escribir(a, "uno");
            d.Escribir(b, "dos");
            d.Reemplazar(a, b);
            Assert.Equal("uno", d.Leer(b));
            Assert.False(File.Exists(a));
            Assert.Throws<FileNotFoundException>(() => d.Leer(a));
        }
        finally
        {
            Directory.Delete(carpeta, true);
        }
    }

    [Fact]
    public void Archivos_del_disco_sin_carpeta_escriben_en_la_actual()
    {
        var nombre = "hw-prueba-" + Guid.NewGuid().ToString("N") + ".txt";
        try
        {
            new ArchivosDelDisco().Escribir(nombre, "x");
            Assert.Equal("x", File.ReadAllText(nombre));
        }
        finally
        {
            File.Delete(nombre);
        }
    }
}
