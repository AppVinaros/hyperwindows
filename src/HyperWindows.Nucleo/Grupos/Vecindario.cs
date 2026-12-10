using System.Drawing;
using HyperWindows.Nucleo.Plataforma;

namespace HyperWindows.Nucleo.Grupos;

/// <summary>Busca las ventanas que se ven de verdad alrededor de una central.</summary>
public sealed class Vecindario(IVentanas ventanas, IPantallas pantallas)
{
    // Se mira una rejilla de 10×10 puntos: si se ve menos del 30 %, la ventana está tapada y no cuenta.
    const int Rejilla = 10, MinimoVisto = 30;

    /// <summary>Ventanas del monitor que se ven, sin contar la central. Lo que está tapado o detrás de una maximizada no se toca.</summary>
    public Dictionary<nint, Rectangle> Vecinas(nint centro, Pantalla p)
    {
        var res = new Dictionary<nint, Rectangle>();
        var encima = new List<Rectangle>();
        foreach (var h in ventanas.Visibles().Where(h => h != centro && pantallas.De(ventanas.Marco(h)).Nombre == p.Nombre))
        {
            if (ventanas.Maximizada(h))
            {
                break; // tapa todo lo que haya debajo
            }

            var r = ventanas.Marco(h);
            if (Vistos(r, encima) >= MinimoVisto)
            {
                res[h] = r;
            }

            encima.Add(r);
        }

        return res;
    }

    /// <summary>Cuántos puntos de la rejilla de <paramref name="r"/> no tapa ninguna de las de encima.</summary>
    public static int Vistos(Rectangle r, IReadOnlyCollection<Rectangle> encima)
    {
        int vistos = 0;
        for (int i = 0; i < Rejilla * Rejilla; i++)
        {
            var pt = new Point(r.X + (r.Width * ((2 * (i % Rejilla)) + 1) / (2 * Rejilla)), r.Y + (r.Height * ((2 * (i / Rejilla)) + 1) / (2 * Rejilla)));
            vistos += encima.Any(e => e.Contains(pt)) ? 0 : 1;
        }

        return vistos;
    }

    /// <summary>Una ventana en el centro del monitor que deje sitio a las demás, sin contar <paramref name="excepto"/>; 0 si no hay.</summary>
    public nint CentroEn(Pantalla p, nint excepto) =>
        ventanas.Visibles().FirstOrDefault(x => x != excepto && !ventanas.Maximizada(x) && pantallas.De(ventanas.Marco(x)).Nombre == p.Nombre
            && Geometria.Rectangulos.EnZonaCentral(ventanas.Marco(x), p.Area) && Geometria.Distribucion.DejaSitio(ventanas.Marco(x), p.Area));
}
