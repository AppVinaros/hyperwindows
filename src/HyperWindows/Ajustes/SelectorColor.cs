using System.Windows.Controls;
using HyperWindows.Nucleo.Configuracion;
using Boton = System.Windows.Controls.Button;
using ColorMedia = System.Windows.Media.Color;

namespace HyperWindows;

/// <summary>Elegir un color con el selector de Windows y enseñarlo en una muestra de los ajustes.</summary>
internal static class SelectorColor
{
    /// <summary>El selector de colores de Windows, empezando en <paramref name="actual"/>. Null si lo cancela.</summary>
    public static string? Pedir(string actual)
    {
        var (r, g, b) = ColorHex.Componentes(actual);
        using var d = new ColorDialog { Color = Color.FromArgb(r, g, b), FullOpen = true, AnyColor = true };
        return d.ShowDialog() == DialogResult.OK ? ColorHex.Texto(d.Color.R, d.Color.G, d.Color.B) : null;
    }

    /// <summary>La separación que se ve ahora: la elegida o la de serie.</summary>
    public static string Separacion(Ajustes a) => a.ColorSeparacion ?? Hex(Apariencia.SeparacionDeSerie);

    /// <summary>La barra que se ve ahora: la elegida o la de serie.</summary>
    public static string Barra(Ajustes a) => a.ColorBarra ?? Hex(Apariencia.BarraDeSerie);

    /// <summary>Pinta la muestra del botón (un recuadro dentro de él) con el color.</summary>
    public static void Muestra(Boton boton, string hex)
    {
        var (r, g, b) = ColorHex.Componentes(hex);
        ((Border)boton.Content).Background = new System.Windows.Media.SolidColorBrush(ColorMedia.FromRgb((byte)r, (byte)g, (byte)b));
    }

    /// <summary>«#RRGGBB».</summary>
    public static string Hex(Color c) => ColorHex.Texto(c.R, c.G, c.B);
}
