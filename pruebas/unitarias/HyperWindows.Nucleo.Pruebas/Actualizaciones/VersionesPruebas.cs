using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using HyperWindows.Nucleo.Actualizaciones;

namespace HyperWindows.Nucleo.Pruebas.Actualizaciones;

/// <summary>Saber si hay versión nueva en GitHub y fiarse solo del instalador publicado.</summary>
public class VersionesPruebas
{
    const string Repo = "AppVinaros/hyperwindows";
    const string Huella = "81ac1f68e691fa998ddf532ea91220033521337ebffe192791175c87c7c5b2cf";

    static string Respuesta(
        string etiqueta = "v1.3.0",
        string nombre = LectorVersiones.Instalador,
        string url = $"https://github.com/{Repo}/releases/download/v1.3.0/HyperWindows-Instalador.exe",
        string? digest = "sha256:" + Huella,
        bool borrador = false,
        bool prueba = false,
        string pagina = $"https://github.com/{Repo}/releases/tag/v1.3.0") =>
        $$"""
        {
          "tag_name": "{{etiqueta}}",
          "draft": {{(borrador ? "true" : "false")}},
          "prerelease": {{(prueba ? "true" : "false")}},
          "html_url": "{{pagina}}",
          "assets": [
            { "name": "otra-cosa.zip", "browser_download_url": "https://github.com/{{Repo}}/releases/download/v1.3.0/otra-cosa.zip" },
            { "name": "{{nombre}}", "browser_download_url": "{{url}}"{{(digest == null ? "" : $", \"digest\": \"{digest}\"")}} }
          ]
        }
        """;

    [Fact]
    public void Lee_la_version_el_instalador_la_pagina_y_la_huella()
    {
        var v = LectorVersiones.Leer(Respuesta(), Repo)!;

        Assert.Equal(new Version(1, 3, 0), v.Numero);
        Assert.Equal($"https://github.com/{Repo}/releases/download/v1.3.0/HyperWindows-Instalador.exe", v.Instalador.AbsoluteUri);
        Assert.Equal($"https://github.com/{Repo}/releases/tag/v1.3.0", v.Pagina.AbsoluteUri);
        Assert.Equal(Huella, v.Sha256);
    }

    [Theory]
    [InlineData("1.3", 1, 3, 0)]
    [InlineData("V2.0.1", 2, 0, 1)]
    [InlineData("v1.3.0.7", 1, 3, 0)]
    public void La_etiqueta_se_queda_en_tres_numeros(string etiqueta, int a, int b, int c) =>
        Assert.Equal(new Version(a, b, c), LectorVersiones.Leer(Respuesta(etiqueta: etiqueta), Repo)!.Numero);

    [Fact]
    public void No_sirven_borradores_ni_versiones_de_prueba()
    {
        Assert.Null(LectorVersiones.Leer(Respuesta(borrador: true), Repo));
        Assert.Null(LectorVersiones.Leer(Respuesta(prueba: true), Repo));
    }

    [Theory]
    [InlineData("vnueva")]
    [InlineData("")]
    public void Sin_numero_de_version_no_sirve(string etiqueta) => Assert.Null(LectorVersiones.Leer(Respuesta(etiqueta: etiqueta), Repo));

    [Fact]
    public void Sin_instalador_no_sirve() => Assert.Null(LectorVersiones.Leer(Respuesta(nombre: "HyperWindows.zip"), Repo));

    [Fact]
    public void El_nombre_del_instalador_no_distingue_mayusculas() =>
        Assert.NotNull(LectorVersiones.Leer(Respuesta(nombre: "hyperwindows-instalador.EXE"), Repo));

    [Theory]
    [InlineData("https://github.com/otro/hyperwindows/releases/download/v1.3.0/HyperWindows-Instalador.exe")]
    [InlineData("https://ejemplo.com/AppVinaros/hyperwindows/releases/download/v1.3.0/HyperWindows-Instalador.exe")]
    [InlineData("http://github.com/AppVinaros/hyperwindows/releases/download/v1.3.0/HyperWindows-Instalador.exe")]
    public void Solo_se_acepta_el_instalador_de_este_repositorio(string url) => Assert.Null(LectorVersiones.Leer(Respuesta(url: url), Repo));

    [Theory]
    [InlineData(null)]
    [InlineData("sha512:" + Huella)]
    [InlineData("sha256:corta")]
    [InlineData("sha256:zz1f68e691fa998ddf532ea91220033521337ebffe192791175c87c7c5b2cf")]
    public void Sin_huella_valida_no_hay_huella(string? digest) => Assert.Null(LectorVersiones.Leer(Respuesta(digest: digest), Repo)!.Sha256);

    [Fact]
    public void La_huella_se_guarda_en_minusculas() =>
        Assert.Equal(Huella, LectorVersiones.Leer(Respuesta(digest: "SHA256:" + Huella.ToUpperInvariant()), Repo)!.Sha256);

    [Fact]
    public void Una_pagina_que_no_es_de_github_se_cambia_por_la_de_versiones() =>
        Assert.Equal($"https://github.com/{Repo}/releases/latest", LectorVersiones.Leer(Respuesta(pagina: "https://malo.example/x"), Repo)!.Pagina.AbsoluteUri);

    [Theory]
    [InlineData("no es json")]
    [InlineData("[]")]
    [InlineData("""{ "tag_name": 13 }""")]
    [InlineData("""{ "tag_name": "v1.3.0" }""")]
    [InlineData("""{ "tag_name": "v1.3.0", "assets": {} }""")]
    [InlineData("""{ "tag_name": "v1.3.0", "assets": [ 5, { "name": "HyperWindows-Instalador.exe" } ] }""")]
    [InlineData("""{ "message": "API rate limit exceeded" }""")]
    public void Una_respuesta_que_no_se_entiende_no_sirve(string json) => Assert.Null(LectorVersiones.Leer(json, Repo));

    [Fact]
    public void Texto_de_version_con_tres_numeros()
    {
        Assert.Equal("1.3.0", LectorVersiones.Texto(new Version(1, 3)));
        Assert.Equal("1.3.2", LectorVersiones.Texto(new Version(1, 3, 2, 9)));
        Assert.Throws<ArgumentNullException>(() => LectorVersiones.Normalizar(null!));
    }

    sealed class Fuente(Func<string> respuesta) : IFuenteVersiones
    {
        public int Veces { get; private set; }

        public Task<string> UltimaPublicada(CancellationToken ct)
        {
            Veces++;
            return Task.FromResult(respuesta());
        }
    }

    [Theory]
    [InlineData("1.2.0", Situacion.Nueva)]
    [InlineData("1.3.0", Situacion.AlDia)]
    [InlineData("1.3", Situacion.AlDia)]
    [InlineData("1.3.0.0", Situacion.AlDia)]
    [InlineData("1.4.0", Situacion.AlDia)]
    public async Task Compara_con_la_instalada(string instalada, Situacion esperada)
    {
        var c = await new Comprobador(new Fuente(() => Respuesta()), Version.Parse(instalada), Repo).Comprobar();

        Assert.Equal(esperada, c.Situacion);
        Assert.Equal(new Version(1, 3, 0), c.Version!.Numero);
    }

    [Fact]
    public void La_instalada_se_guarda_con_tres_numeros() =>
        Assert.Equal(new Version(1, 2, 0), new Comprobador(new Fuente(() => ""), new Version(1, 2, 0, 0), Repo).Instalada);

    public static TheoryData<Exception> Fallos => [new HttpRequestException(), new IOException(), new TaskCanceledException()];

    [Theory]
    [MemberData(nameof(Fallos))]
    public async Task Sin_conexion_no_se_sabe(Exception fallo)
    {
        var c = await new Comprobador(new Fuente(() => throw fallo), new Version(1, 2, 0), Repo).Comprobar();

        Assert.Equal(new Comprobacion(Situacion.NoSeSabe, null), c);
    }

    [Fact]
    public async Task Con_una_respuesta_rara_no_se_sabe() =>
        Assert.Equal(Situacion.NoSeSabe, (await new Comprobador(new Fuente(() => "{}"), new Version(1, 2, 0), Repo).Comprobar()).Situacion);

    [Fact]
    public async Task Otros_fallos_no_se_esconden() =>
        await Assert.ThrowsAsync<InvalidOperationException>(() => new Comprobador(new Fuente(() => throw new InvalidOperationException()), new Version(1, 2, 0), Repo).Comprobar());

    [Fact]
    public void Se_avisa_una_vez_por_version()
    {
        var aviso = new AvisoVersiones();
        var v13 = LectorVersiones.Leer(Respuesta(), Repo)!;
        var v14 = LectorVersiones.Leer(Respuesta(etiqueta: "v1.4.0"), Repo)!;

        Assert.False(aviso.Toca(new Comprobacion(Situacion.AlDia, v13)));
        Assert.False(aviso.Toca(new Comprobacion(Situacion.NoSeSabe, null)));
        Assert.True(aviso.Toca(new Comprobacion(Situacion.Nueva, v13)));
        Assert.False(aviso.Toca(new Comprobacion(Situacion.Nueva, v13)));
        Assert.True(aviso.Toca(new Comprobacion(Situacion.Nueva, v14)));
        Assert.Throws<ArgumentNullException>(() => aviso.Toca(null!));
    }

    [Fact]
    public void La_huella_comprueba_el_contenido()
    {
        var datos = Encoding.UTF8.GetBytes("instalador");
        var buena = Convert.ToHexString(SHA256.HashData(datos));

        using var minusculas = new MemoryStream(datos);
        using var mayusculas = new MemoryStream(datos);
        using var cambiado = new MemoryStream(Encoding.UTF8.GetBytes("cambiado"));
        using var sinHuella = new MemoryStream(datos);
        Assert.True(Huellas.Coincide(minusculas, buena.ToLowerInvariant()));
        Assert.True(Huellas.Coincide(mayusculas, buena));
        Assert.False(Huellas.Coincide(cambiado, buena));
        Assert.Throws<ArgumentNullException>(() => Huellas.Coincide(sinHuella, null!));
    }
}
