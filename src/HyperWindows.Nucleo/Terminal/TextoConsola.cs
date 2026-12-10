namespace HyperWindows.Nucleo.Terminal;

/// <summary>Lo que se ve en una consola: texto y atributos de cada celda, y el cursor.</summary>
/// <param name="Ancho">Columnas.</param>
/// <param name="Alto">Filas.</param>
/// <param name="Texto">Un carácter por celda, fila tras fila.</param>
/// <param name="Atributos">Atributos de cada celda (colores y anchos), como los da Windows.</param>
/// <param name="CursorX">Columna del cursor.</param>
/// <param name="CursorY">Fila del cursor, contada desde arriba de lo que se ve.</param>
/// <param name="CursorVisible">Si el cursor se ve.</param>
public sealed record MarcoConsola(int Ancho, int Alto, string Texto, IReadOnlyList<int> Atributos, int CursorX, int CursorY, bool CursorVisible)
{
    /// <summary>Bit de la segunda mitad de un carácter ancho: no ocupa letra propia.</summary>
    public const int SegundaMitad = 0x200;

    /// <summary>Las filas como texto, sin las segundas mitades ni los espacios del final.</summary>
    public IReadOnlyList<string> Filas() =>
        [.. Enumerable.Range(0, Alto).Select(y => new string([.. Enumerable.Range(y * Ancho, Ancho).Where(i => (Atributos[i] & SegundaMitad) == 0).Select(i => Texto[i])]).TrimEnd())];

    /// <summary>¿Se ve exactamente igual?</summary>
    public bool Igual(MarcoConsola? o) =>
        o != null && (Ancho, Alto, CursorX, CursorY, CursorVisible, Texto) == (o.Ancho, o.Alto, o.CursorX, o.CursorY, o.CursorVisible, o.Texto)
        && Atributos.SequenceEqual(o.Atributos);
}

/// <summary>Convierte y compara el texto de las consolas.</summary>
public static class TextoConsola
{
    /// <summary>Texto de las celdas: los caracteres de control salen como espacios.</summary>
    /// <remarks>Los emojis e iconos de fuera del plano básico llegan en dos celdas, una mitad en cada una: se conservan juntas. Una mitad suelta se borra.</remarks>
    public static string Celdas(IReadOnlyList<char> c)
    {
        var t = new char[c.Count];
        for (int i = 0; i < c.Count; i++)
        {
            if (i + 1 < c.Count && char.IsSurrogatePair(c[i], c[i + 1]))
            {
                (t[i], t[i + 1]) = (c[i], c[i + 1]);
                i++;
            }
            else
            {
                t[i] = c[i] < ' ' || char.IsSurrogate(c[i]) ? ' ' : c[i];
            }
        }

        return new string(t);
    }

    /// <summary>Líneas de un texto, sin retornos de carro ni espacios al final.</summary>
    public static IReadOnlyList<string> Lineas(string t) => [.. t.Replace("\r", "", StringComparison.Ordinal).Split('\n').Select(x => x.TrimEnd())];

    /// <summary>Parte de las filas con texto de <paramref name="a"/> que aparecen igual en <paramref name="b"/> (0…1).</summary>
    /// <remarks>Las filas muy cortas no cuentan, salvo que no haya otras: entonces vale 0,7 si están todas.</remarks>
    public static double Parecido(IReadOnlyList<string> a, IReadOnlyList<string> b)
    {
        var largas = a.Where(s => s.Length > 3).ToList();
        if (largas.Count == 0)
        {
            var conTexto = a.Where(s => s.Length > 0).ToList();
            return conTexto.Count > 0 && conTexto.All(b.Contains) ? 0.7 : 0;
        }

        var y = b.ToHashSet();
        return largas.Count(y.Contains) / (double)largas.Count;
    }
}
