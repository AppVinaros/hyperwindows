using System.Drawing;

namespace HyperWindows.Nucleo.Juego;

/// <summary>Una ventanita que sube flotando.</summary>
/// <param name="Id">Número único, para seguirla al dibujarla.</param>
/// <param name="Sitio">Dónde está, en el campo de juego.</param>
/// <param name="Color">Cuál de los colores del juego lleva (0…<see cref="CierraVentanas.Colores"/>-1).</param>
public sealed record Burbuja(int Id, RectangleF Sitio, int Color);

/// <summary>
/// El juego oculto de «Acerca de»: desde abajo suben ventanitas y hay que cerrarlas antes de que lleguen arriba.
/// Cada vez suben más deprisa y salen más a menudo; si se escapan <see cref="Vidas"/>, se acaba.
/// </summary>
/// <param name="campo">Tamaño del campo de juego.</param>
/// <param name="azar">Número al azar entre 0 y 1 (se inyecta para poder probarlo).</param>
public sealed class CierraVentanas(SizeF campo, Func<double> azar)
{
    /// <summary>Ventanas que se pueden escapar antes de perder.</summary>
    public const int Vidas = 3;

    /// <summary>Cuántos colores distintos hay.</summary>
    public const int Colores = 4;

    /// <summary>Tamaño de cada ventanita.</summary>
    public static readonly SizeF Tamano = new(84, 60);

    const float VelocidadInicial = 70, AcelerarPorPunto = 7; // píxeles por segundo
    const double CadenciaInicial = 1.1, CadenciaMinima = 0.3, AcortarPorPunto = 0.03; // segundos entre ventanas

    readonly List<Burbuja> burbujas = [];
    double hastaLaSiguiente;
    int siguienteId;

    /// <summary>Las que están en juego, de la más antigua (debajo) a la más nueva (encima).</summary>
    public IReadOnlyList<Burbuja> Burbujas => burbujas;

    /// <summary>Ventanas cerradas.</summary>
    public int Puntos { get; private set; }

    /// <summary>Ventanas que han llegado arriba.</summary>
    public int Escapadas { get; private set; }

    /// <summary>Se acaba al escaparse <see cref="Vidas"/>.</summary>
    public bool Terminado => Escapadas >= Vidas;

    /// <summary>A qué velocidad suben ahora, en píxeles por segundo.</summary>
    public float Velocidad => VelocidadInicial + (Puntos * AcelerarPorPunto);

    /// <summary>Cada cuánto sale una nueva, en segundos.</summary>
    public double Cadencia => Math.Max(CadenciaMinima, CadenciaInicial - (Puntos * AcortarPorPunto));

    /// <summary>Pasa el tiempo: suben, se escapan las que llegan arriba y salen nuevas.</summary>
    public void Avanzar(double segundos)
    {
        if (Terminado || segundos <= 0)
        {
            return;
        }

        float dy = (float)(Velocidad * segundos);
        for (int i = burbujas.Count - 1; i >= 0; i--)
        {
            var b = burbujas[i];
            var r = b.Sitio with { Y = b.Sitio.Y - dy };
            if (r.Bottom <= 0)
            {
                burbujas.RemoveAt(i);
                Escapadas++;
            }
            else
            {
                burbujas[i] = b with { Sitio = r };
            }
        }

        hastaLaSiguiente -= segundos;
        if (hastaLaSiguiente <= 0 && !Terminado)
        {
            Soltar();
            hastaLaSiguiente = Cadencia;
        }
    }

    /// <summary>Pulsa en un punto: cierra la ventana de más arriba que haya ahí. ¿Ha cerrado alguna?</summary>
    public bool Pulsar(PointF p)
    {
        if (Terminado)
        {
            return false;
        }

        int i = burbujas.FindLastIndex(b => b.Sitio.Contains(p));
        if (i < 0)
        {
            return false;
        }

        burbujas.RemoveAt(i);
        Puntos++;
        return true;
    }

    void Soltar()
    {
        float x = (float)(azar() * Math.Max(0, campo.Width - Tamano.Width));
        int color = Math.Clamp((int)(azar() * Colores), 0, Colores - 1);
        burbujas.Add(new Burbuja(siguienteId++, new RectangleF(new PointF(x, campo.Height), Tamano), color));
    }
}
