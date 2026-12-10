using System.Security.Cryptography;
using System.Text.Json;

namespace HyperWindows.Nucleo.Actualizaciones;

/// <summary>La última versión publicada en GitHub.</summary>
/// <param name="Numero">Versión (mayor.menor.revisión).</param>
/// <param name="Instalador">Dirección de descarga del instalador, siempre de las versiones del repositorio.</param>
/// <param name="Pagina">Página de la versión, con sus novedades.</param>
/// <param name="Sha256">Huella del instalador que da GitHub, en hexadecimal; null si no la da (entonces no se instala sola).</param>
public sealed record VersionPublicada(Version Numero, Uri Instalador, Uri Pagina, string? Sha256);

/// <summary>De dónde se sabe cuál es la última versión: la respuesta en JSON de la API de GitHub.</summary>
public interface IFuenteVersiones
{
    /// <summary>La última versión publicada, tal como la devuelve GitHub.</summary>
    Task<string> UltimaPublicada(CancellationToken ct);
}

/// <summary>Resultado de una comprobación.</summary>
public enum Situacion
{
    /// <summary>La instalada es la última (o más nueva).</summary>
    AlDia,

    /// <summary>Hay una versión más nueva.</summary>
    Nueva,

    /// <summary>No se ha podido saber: sin conexión, o la respuesta no se entiende.</summary>
    NoSeSabe,
}

/// <summary>Lo que se sabe tras comprobar.</summary>
/// <param name="Situacion">Si hay versión nueva.</param>
/// <param name="Version">La última publicada, si se ha podido leer.</param>
public sealed record Comprobacion(Situacion Situacion, VersionPublicada? Version);

/// <summary>Lee la respuesta de GitHub sobre la última versión.</summary>
public static class LectorVersiones
{
    /// <summary>Nombre del instalador entre los archivos de la versión.</summary>
    public const string Instalador = "HyperWindows-Instalador.exe";

    /// <summary>La versión publicada, o null si la respuesta no sirve: borrador, versión de prueba, sin instalador o con un instalador de otro sitio.</summary>
    /// <param name="json">Respuesta de <c>/repos/{repositorio}/releases/latest</c>.</param>
    /// <param name="repositorio">Dueño y nombre, como «AppVinaros/hyperwindows».</param>
    public static VersionPublicada? Leer(string json, string repositorio)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            return Leer(doc.RootElement, repositorio);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>La versión con tres números: 1.3 y 1.3.0.0 son la 1.3.0.</summary>
    public static Version Normalizar(Version v)
    {
        ArgumentNullException.ThrowIfNull(v);
        return new Version(v.Major, v.Minor, Math.Max(v.Build, 0));
    }

    /// <summary>Texto de la versión para la interfaz, como «1.3.0».</summary>
    public static string Texto(Version v) => Normalizar(v).ToString(3);

    static VersionPublicada? Leer(JsonElement r, string repositorio)
    {
        if (r.ValueKind != JsonValueKind.Object || Si(r, "draft") || Si(r, "prerelease") || NumeroDe(r) is not { } numero || ArchivoInstalador(r) is not { } archivo)
        {
            return null;
        }

        var descarga = Texto(archivo, "browser_download_url");
        if (descarga == null || !descarga.StartsWith($"https://github.com/{repositorio}/releases/download/", StringComparison.OrdinalIgnoreCase))
        {
            return null; // solo se instala lo que viene de este repositorio
        }

        var pagina = Texto(r, "html_url") is { } h && h.StartsWith("https://github.com/", StringComparison.OrdinalIgnoreCase) ? h : $"https://github.com/{repositorio}/releases/latest";
        return new VersionPublicada(numero, new Uri(descarga), new Uri(pagina), Huella(Texto(archivo, "digest")));
    }

    static Version? NumeroDe(JsonElement r) =>
        Texto(r, "tag_name") is { } etiqueta && Version.TryParse(etiqueta.TrimStart('v', 'V'), out var v) ? Normalizar(v) : null;

    static JsonElement? ArchivoInstalador(JsonElement r)
    {
        if (!r.TryGetProperty("assets", out var archivos) || archivos.ValueKind != JsonValueKind.Array)
        {
            return null;
        }

        foreach (var a in archivos.EnumerateArray())
        {
            if (string.Equals(Texto(a, "name"), Instalador, StringComparison.OrdinalIgnoreCase))
            {
                return a;
            }
        }

        return null;
    }

    /// <summary>«sha256:abc…» → «abc…», solo si son 64 cifras hexadecimales.</summary>
    static string? Huella(string? digest)
    {
        const string Prefijo = "sha256:";
        if (digest == null || !digest.StartsWith(Prefijo, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var h = digest[Prefijo.Length..].ToLowerInvariant();
        return h.Length == 64 && h.All(char.IsAsciiHexDigit) ? h : null;
    }

    static string? Texto(JsonElement e, string nombre) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(nombre, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    static bool Si(JsonElement e, string nombre) => e.TryGetProperty(nombre, out var v) && v.ValueKind == JsonValueKind.True;
}

/// <summary>Pregunta a la fuente si hay una versión más nueva que la instalada.</summary>
public sealed class Comprobador(IFuenteVersiones fuente, Version instalada, string repositorio)
{
    /// <summary>La versión que está funcionando.</summary>
    public Version Instalada { get; } = LectorVersiones.Normalizar(instalada);

    /// <summary>Comprueba. Sin conexión no falla: devuelve <see cref="Situacion.NoSeSabe"/>.</summary>
    public async Task<Comprobacion> Comprobar(CancellationToken ct = default)
    {
        string json;
        try
        {
            json = await fuente.UltimaPublicada(ct).ConfigureAwait(false);
        }
        catch (Exception e) when (e is HttpRequestException or IOException or OperationCanceledException)
        {
            return new Comprobacion(Situacion.NoSeSabe, null);
        }

        var v = LectorVersiones.Leer(json, repositorio);
        return v == null ? new Comprobacion(Situacion.NoSeSabe, null) : new Comprobacion(v.Numero > Instalada ? Situacion.Nueva : Situacion.AlDia, v);
    }
}

/// <summary>Que el aviso de versión nueva salga una sola vez por versión, aunque se compruebe cada día.</summary>
public sealed class AvisoVersiones
{
    Version? avisada;

    /// <summary>¿Hay que avisar de esta comprobación?</summary>
    public bool Toca(Comprobacion c)
    {
        ArgumentNullException.ThrowIfNull(c);
        if (c is not { Situacion: Situacion.Nueva, Version: { } v } || v.Numero == avisada)
        {
            return false;
        }

        avisada = v.Numero;
        return true;
    }
}

/// <summary>Comprueba que el instalador descargado es el que publicó GitHub.</summary>
public static class Huellas
{
    /// <summary>¿Coincide la huella SHA-256 del contenido con la esperada (en hexadecimal)?</summary>
    public static bool Coincide(Stream contenido, string sha256)
    {
        ArgumentNullException.ThrowIfNull(sha256);
        var h = Convert.ToHexString(SHA256.HashData(contenido));
        return string.Equals(h, sha256, StringComparison.OrdinalIgnoreCase);
    }
}
