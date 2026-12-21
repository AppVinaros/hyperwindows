using System.Drawing;

namespace HyperWindows.Nucleo.Geometria;

/// <summary>Mover un borde de la central sin dejar a las vecinas por debajo de su mínimo, y saber si una ventana se ha estirado o movido.</summary>
public static class Estiramiento
{
    /// <summary>Ancho mínimo de la central al estirarla.</summary>
    public const int AnchoMinCentro = 360;

    /// <summary>Alto mínimo de la central al estirarla.</summary>
    public const int AltoMinCentro = 200;

    /// <summary>Nuevo rectángulo de la central al mover el borde <paramref name="b"/> <paramref name="d"/> píxeles.</summary>
    /// <remarks>Si ya estaba fuera de los límites, no se le obliga a saltar: solo no puede ir a peor.</remarks>
    public static Rectangle Estirar(Rectangle r, Rectangle area, Borde b, int d) => b switch
    {
        Borde.Izq => Rectangle.FromLTRB(Entre(r.Left + d, Math.Min(r.Left, area.Left + Distribucion.AnchoMin), Math.Max(r.Left, r.Right - AnchoMinCentro)), r.Top, r.Right, r.Bottom),
        Borde.Der => Rectangle.FromLTRB(r.Left, r.Top, Entre(r.Right + d, Math.Min(r.Right, r.Left + AnchoMinCentro), Math.Max(r.Right, area.Right - Distribucion.AnchoMin)), r.Bottom),
        Borde.Arriba => Rectangle.FromLTRB(r.Left, Entre(r.Top + d, Math.Min(r.Top, area.Top + Distribucion.AltoMin), Math.Max(r.Top, r.Bottom - AltoMinCentro)), r.Right, r.Bottom),
        _ => Rectangle.FromLTRB(r.Left, r.Top, r.Right, Entre(r.Bottom + d, Math.Min(r.Bottom, r.Top + AltoMinCentro), Math.Max(r.Bottom, area.Bottom - Distribucion.AltoMin))),
    };

    /// <summary>¿Ha estirado el usuario la ventana por un borde o una esquina? Entonces los bordes contrarios siguen donde estaban; si no, la ha llevado a otro sitio.</summary>
    public static bool EsEstirada(Rectangle antes, Rectangle ahora) =>
        antes.Size != ahora.Size && (antes.Left == ahora.Left || antes.Right == ahora.Right) && (antes.Top == ahora.Top || antes.Bottom == ahora.Bottom);

    static int Entre(int v, int min, int max) => Math.Max(min, Math.Min(v, max));
}
