using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace HyperWindows.Nucleo.Configuracion;

/// <summary>Acceso a archivos de texto, para poder probar sin tocar el disco.</summary>
public interface IArchivos
{
    /// <summary>Lee el archivo entero.</summary>
    /// <exception cref="IOException">Si no existe o no se puede leer.</exception>
    string Leer(string ruta);

    /// <summary>Escribe el archivo entero, creando la carpeta si hace falta.</summary>
    void Escribir(string ruta, string texto);

    /// <summary>Mueve un archivo, reemplazando el de destino.</summary>
    void Reemplazar(string origen, string destino);
}

/// <summary>Archivos del disco.</summary>
public sealed class ArchivosDelDisco : IArchivos
{
    /// <inheritdoc/>
    public string Leer(string ruta) => File.ReadAllText(ruta);

    /// <inheritdoc/>
    public void Escribir(string ruta, string texto)
    {
        if (Path.GetDirectoryName(ruta) is { Length: > 0 } carpeta)
        {
            Directory.CreateDirectory(carpeta);
        }

        File.WriteAllText(ruta, texto);
    }

    /// <inheritdoc/>
    public void Reemplazar(string origen, string destino) => File.Move(origen, destino, true);
}

/// <summary>Traduce las teclas al texto con que se guardan (el nombre de <c>Keys</c>, como «C, Control, Alt»).</summary>
public interface ITraductorTeclas
{
    /// <summary>Lee el texto guardado; null si no es una combinación conocida.</summary>
    int? Leer(string texto);

    /// <summary>Texto con que se guarda la combinación.</summary>
    string Escribir(int valor);
}

/// <summary>Lee y guarda los ajustes.</summary>
public interface IAlmacenAjustes
{
    /// <summary>Los ajustes guardados; los de serie si no hay o están dañados.</summary>
    Ajustes Leer();

    /// <summary>Guarda los ajustes. Devuelve false si no se ha podido.</summary>
    bool Guardar(Ajustes ajustes);
}

/// <summary>Ajustes en un archivo JSON, compatible con el de las versiones anteriores.</summary>
public sealed class AlmacenAjustes : IAlmacenAjustes
{
    // Con esta marca, «EnL» en ModoCon1..3 es una elección. Sin ella (hasta la 1.4) se guardaba aunque nadie la hubiera elegido.
    const string MarcaElegidas = "FormasElegidas";

    readonly IArchivos archivos;
    readonly string ruta;
    readonly JsonSerializerOptions json;

    /// <summary>Crea el almacén sobre <paramref name="ruta"/>.</summary>
    public AlmacenAjustes(IArchivos archivos, string ruta, ITraductorTeclas teclas)
    {
        (this.archivos, this.ruta) = (archivos, ruta);
        json = new JsonSerializerOptions { WriteIndented = true, Converters = { new JsonStringEnumConverter(), new ConversorAtajo(teclas) } };
    }

    /// <inheritdoc/>
    public Ajustes Leer()
    {
        try
        {
            var nodo = JsonNode.Parse(archivos.Leer(ruta));
            QuitarNoElegidas(nodo as JsonObject);
            return nodo.Deserialize<Ajustes>(json) ?? new Ajustes();
        }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException or NotSupportedException)
        {
            return new Ajustes();
        }
    }

    /// <inheritdoc/>
    public bool Guardar(Ajustes ajustes)
    {
        string nuevo = ruta + ".nuevo";
        try
        {
            var nodo = JsonSerializer.SerializeToNode(ajustes, json)!.AsObject();
            nodo[MarcaElegidas] = true;
            archivos.Escribir(nuevo, nodo.ToJsonString(json));
            archivos.Reemplazar(nuevo, ruta); // un corte a mitad no deja el archivo a medias
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    static void QuitarNoElegidas(JsonObject? o)
    {
        if (o == null || o.ContainsKey(MarcaElegidas))
        {
            return;
        }

        foreach (var n in new[] { nameof(Ajustes.ModoCon1), nameof(Ajustes.ModoCon2), nameof(Ajustes.ModoCon3) })
        {
            if (o[n]?.ToString() == nameof(Geometria.Modo.EnL))
            {
                o.Remove(n);
            }
        }
    }

    /// <summary>Guarda los atajos con el nombre de las teclas; lee también números.</summary>
    sealed class ConversorAtajo(ITraductorTeclas teclas) : JsonConverter<Atajo>
    {
        public override Atajo Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) => reader.TokenType switch
        {
            JsonTokenType.Number => new Atajo(reader.GetInt32()),
            JsonTokenType.String => new Atajo(teclas.Leer(reader.GetString() ?? "") ?? throw new JsonException("Atajo desconocido")),
            _ => throw new JsonException("Atajo con formato desconocido"),
        };

        public override void Write(Utf8JsonWriter writer, Atajo value, JsonSerializerOptions options) => writer.WriteStringValue(teclas.Escribir(value.Valor));
    }
}
