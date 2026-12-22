namespace HyperWindows.Nucleo.Bordes;

/// <summary>
/// Dibujo hecho por el usuario: una cuadrícula que se repite a lo largo del borde. Se guarda como texto, una fila tras otra
/// (la primera, la de fuera): «0» hueco, «1» color del borde, «2» segundo color.
/// </summary>
public static class Patron
{
    /// <summary>Filas: lo que hay de fuera a dentro del borde.</summary>
    public const int Filas = 4;

    /// <summary>Columnas: lo que tarda en repetirse.</summary>
    public const int Columnas = 12;

    /// <summary>Cuántos se pueden guardar.</summary>
    public const int Maximo = 12;

    /// <summary>El que se ve al crear uno: flechas.</summary>
    public const string DeSerie = "110000110000" + "011000011000" + "011000011000" + "110000110000";

    /// <summary>El texto tal cual si es un patrón; null si no lo es.</summary>
    public static string? Normalizar(string? celdas) =>
        celdas is { Length: Filas * Columnas } && celdas.All(c => c is >= '0' and <= '2') ? celdas : null;

    /// <summary>Letras que caben en el nombre.</summary>
    public const int NombreMax = 24;

    /// <summary>Un patrón guardado son sus celdas y, detrás, el nombre si lo tiene.</summary>
    public static string Guardar(string celdas, string? nombre) => celdas + LimpiarNombre(nombre);

    /// <summary>Las celdas de un patrón guardado.</summary>
    public static string Celdas(string guardado)
    {
        ArgumentNullException.ThrowIfNull(guardado);
        return guardado[..Math.Min(guardado.Length, Filas * Columnas)];
    }

    /// <summary>El nombre de un patrón guardado. Vacío: no tiene.</summary>
    public static string Nombre(string guardado) => LimpiarNombre(guardado?[Celdas(guardado).Length..]);

    /// <summary>¿Es un patrón guardado, con nombre o sin él?</summary>
    public static bool EsGuardado(string? guardado) => guardado != null && Normalizar(Celdas(guardado)) != null;

    /// <summary>El nombre sin espacios de más y sin pasarse de largo.</summary>
    public static string LimpiarNombre(string? nombre)
    {
        var n = (nombre ?? "").Trim();
        return n.Length > NombreMax ? n[..NombreMax].TrimEnd() : n;
    }

    /// <summary>Qué hay en una celda: 0, 1 o 2.</summary>
    public static int Celda(string celdas, int fila, int columna)
    {
        ArgumentNullException.ThrowIfNull(celdas);
        return celdas[(fila * Columnas) + columna] - '0';
    }

    /// <summary>El mismo patrón con otra cosa en una celda.</summary>
    public static string Con(string celdas, int fila, int columna, int valor)
    {
        ArgumentNullException.ThrowIfNull(celdas);
        int i = (fila * Columnas) + columna;
        return string.Concat(celdas.AsSpan(0, i), [(char)('0' + Math.Clamp(valor, 0, 2))], celdas.AsSpan(i + 1));
    }
}
