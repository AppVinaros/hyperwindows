using System.Globalization;

namespace HyperWindows.Nucleo.Configuracion;

/// <summary>Nombre de un atajo tal como se enseña, en español: «Ctrl+Alt+C».</summary>
/// <param name="nombreTecla">Nombre de las teclas sin traducción propia (el de <c>Keys</c>).</param>
public sealed class NombresAtajo(Func<int, string> nombreTecla)
{
    /// <summary>Texto para «sin atajo».</summary>
    public const string SinAtajo = "Sin atajo";

    // Códigos de tecla virtual con nombre propio en español.
    static readonly Dictionary<int, string> Propios = new()
    {
        [0x25] = "Izquierda",
        [0x27] = "Derecha",
        [0x26] = "Arriba",
        [0x28] = "Abajo",
        [0x20] = "Espacio",
        [0x0D] = "Intro",
        [0x21] = "Re Pág",
        [0x22] = "Av Pág",
        [0x24] = "Inicio",
        [0x23] = "Fin",
        [0x2D] = "Insert",
    };

    /// <summary>Nombre del atajo, con los modificadores delante.</summary>
    public string Nombre(Atajo a)
    {
        if (a.Vacio)
        {
            return SinAtajo;
        }

        return (a.ConControl ? "Ctrl+" : "") + (a.ConAlt ? "Alt+" : "") + (a.ConMayus ? "Mayús+" : "") + Tecla(a.Tecla);
    }

    string Tecla(int t)
    {
        if (t is >= '0' and <= '9')
        {
            return ((char)t).ToString(CultureInfo.InvariantCulture);
        }

        return Propios.TryGetValue(t, out var n) ? n : nombreTecla(t);
    }
}
