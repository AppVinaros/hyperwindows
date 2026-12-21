using System.Drawing;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace HyperWindows.Nucleo.Terminal;

/// <summary>Trozo que la central quita a la terminal, en píxeles de su página.</summary>
/// <param name="X1">Izquierda.</param>
/// <param name="Y1">Arriba.</param>
/// <param name="X2">Derecha.</param>
/// <param name="Y2">Abajo.</param>
public sealed record Corte(
    [property: JsonPropertyName("x1")] int X1, [property: JsonPropertyName("y1")] int Y1,
    [property: JsonPropertyName("x2")] int X2, [property: JsonPropertyName("y2")] int Y2)
{
    /// <summary>El corte de un rectángulo.</summary>
    public static Corte De(Rectangle r) => new(r.Left, r.Top, r.Right, r.Bottom);
}

/// <summary>Mensajes del programa a la página de la terminal.</summary>
public static class MensajesPagina
{
    static readonly JsonSerializerOptions Json = new() { DefaultIgnoreCondition = JsonIgnoreCondition.Never };

    /// <summary>Dónde está ahora el corte (null: no hay).</summary>
    public static string Corte(Corte? c) => JsonSerializer.Serialize(new MensajeCorte("corte", c), Json);

    /// <summary>Texto que ha escrito el programa de la consola.</summary>
    public static string Texto(string s) => JsonSerializer.Serialize(new MensajeTexto("texto", s), Json);

    /// <summary>Texto del portapapeles para pegar.</summary>
    public static string Pegar(string s) => JsonSerializer.Serialize(new MensajeTexto("pegar", s), Json);

    /// <summary>Lo que se ve en una Windows Terminal, para el espejo.</summary>
    public static string Marco(MarcoConsola m, bool foco)
    {
        ArgumentNullException.ThrowIfNull(m);
        return JsonSerializer.Serialize(new MensajeMarco("marco", m.Ancho, m.Alto, m.Texto, m.Atributos, m.CursorX, m.CursorY, m.CursorVisible, foco), Json);
    }

    /// <summary>El botón izquierdo sobre el espejo, en píxeles de su ventana. <paramref name="clics"/>: 2 si es doble clic.</summary>
    public static string Raton(EventoRaton evento, int x, int y, int clics = 1) =>
        JsonSerializer.Serialize(new MensajeRaton("raton", evento.ToString().ToLowerInvariant(), x, y, clics), Json);

    sealed record MensajeRaton(
        [property: JsonPropertyName("t")] string Tipo, [property: JsonPropertyName("e")] string Evento,
        [property: JsonPropertyName("x")] int X, [property: JsonPropertyName("y")] int Y, [property: JsonPropertyName("n")] int Clics);

    sealed record MensajeCorte([property: JsonPropertyName("t")] string Tipo, [property: JsonPropertyName("r")] Corte? Corte);

    sealed record MensajeTexto([property: JsonPropertyName("t")] string Tipo, [property: JsonPropertyName("s")] string Texto);

    sealed record MensajeMarco(
        [property: JsonPropertyName("t")] string Tipo, [property: JsonPropertyName("w")] int Ancho, [property: JsonPropertyName("h")] int Alto,
        [property: JsonPropertyName("s")] string Texto, [property: JsonPropertyName("a")] IReadOnlyList<int> Atributos,
        [property: JsonPropertyName("cx")] int CursorX, [property: JsonPropertyName("cy")] int CursorY,
        [property: JsonPropertyName("cv")] bool CursorVisible, [property: JsonPropertyName("foco")] bool Foco);
}

/// <summary>Qué hace el botón izquierdo sobre el espejo.</summary>
public enum EventoRaton
{
    /// <summary>Se pulsa.</summary>
    Abajo,

    /// <summary>Se mueve con el botón pulsado.</summary>
    Mueve,

    /// <summary>Se suelta.</summary>
    Arriba,
}

/// <summary>Qué pide la página de la terminal.</summary>
public enum TipoPeticion
{
    /// <summary>Algo que no se entiende: se ignora.</summary>
    Desconocida,

    /// <summary>Ha cambiado el número de columnas y filas.</summary>
    Tamano,

    /// <summary>El usuario ha pulsado teclas.</summary>
    Teclas,

    /// <summary>Copiar texto al portapapeles.</summary>
    Copiar,

    /// <summary>Quiere lo que hay en el portapapeles.</summary>
    Pegar,

    /// <summary>El programa de la consola ha cambiado el título.</summary>
    Titulo,
}

/// <summary>Una petición de la página de la terminal, ya validada.</summary>
/// <param name="Tipo">Qué pide.</param>
/// <param name="Texto">Teclas, texto a copiar o título.</param>
/// <param name="Columnas">Columnas, entre 10 y 1000.</param>
/// <param name="Filas">Filas, entre 3 y 500.</param>
public sealed record PeticionPagina(TipoPeticion Tipo, string Texto = "", int Columnas = 0, int Filas = 0)
{
    /// <summary>Lee el JSON que manda la página. Nunca falla: lo que no entiende es <see cref="TipoPeticion.Desconocida"/>.</summary>
    public static PeticionPagina Leer(string json)
    {
        try
        {
            using var d = JsonDocument.Parse(json);
            var m = d.RootElement;
            return TipoDe(m) switch
            {
                "tamano" => new PeticionPagina(TipoPeticion.Tamano, "", Math.Clamp(Entero(m, "c"), 10, 1000), Math.Clamp(Entero(m, "f"), 3, 500)),
                "teclas" => new PeticionPagina(TipoPeticion.Teclas, TextoDe(m)),
                "copiar" => new PeticionPagina(TipoPeticion.Copiar, TextoDe(m)),
                "pegar" => new PeticionPagina(TipoPeticion.Pegar),
                "titulo" => new PeticionPagina(TipoPeticion.Titulo, TextoDe(m)),
                _ => new PeticionPagina(TipoPeticion.Desconocida),
            };
        }
        catch (Exception e) when (e is JsonException or InvalidOperationException or FormatException or KeyNotFoundException)
        {
            return new PeticionPagina(TipoPeticion.Desconocida);
        }
    }

    static string? TipoDe(JsonElement m) => m.ValueKind == JsonValueKind.Object && m.TryGetProperty("t", out var t) ? t.GetString() : null;

    static string TextoDe(JsonElement m) => m.TryGetProperty("s", out var s) ? s.GetString() ?? "" : "";

    static int Entero(JsonElement m, string nombre) => m.GetProperty(nombre).GetInt32();
}
