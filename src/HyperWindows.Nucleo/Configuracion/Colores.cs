using System.Globalization;

namespace HyperWindows.Nucleo.Configuracion;

/// <summary>Cómo se dibuja el contorno de cada ventana en L.</summary>
/// <remarks>Los nombres se guardan en los ajustes: no se pueden cambiar.</remarks>
public enum Trazo
{
    /// <summary>Línea continua.</summary>
    Liso,

    /// <summary>A rayas.</summary>
    Rayas,

    /// <summary>A puntos.</summary>
    Puntos,

    /// <summary>Del color elegido a casi transparente, de una esquina de la pantalla a la otra.</summary>
    Degradado,
}

/// <summary>Colores que elige el usuario, guardados como texto «#RRGGBB».</summary>
public static class ColorHex
{
    /// <summary>
    /// Deja el color como «#RRGGBB» en mayúsculas. Admite también «RRGGBB», «#RGB» y espacios alrededor.
    /// Si no es un color, null (se usa el de serie).
    /// </summary>
    public static string? Normalizar(string? texto)
    {
        var t = texto?.Trim().TrimStart('#');
        if (t is { Length: 3 })
        {
            t = string.Concat(t.Select(c => new string(c, 2)));
        }

        return t is { Length: 6 } && int.TryParse(t, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out _)
            ? "#" + t.ToUpperInvariant()
            : null;
    }

    /// <summary>Rojo, verde y azul de un color ya normalizado.</summary>
    public static (int R, int G, int B) Componentes(string hex)
    {
        ArgumentNullException.ThrowIfNull(hex);
        int v = int.Parse(hex.AsSpan(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        return ((v >> 16) & 0xFF, (v >> 8) & 0xFF, v & 0xFF);
    }

    /// <summary>Texto «#RRGGBB» de un color.</summary>
    public static string Texto(int r, int g, int b) => string.Create(CultureInfo.InvariantCulture, $"#{r:X2}{g:X2}{b:X2}");
}
