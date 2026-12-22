using HyperWindows.Nucleo.Configuracion;

namespace HyperWindows.Nucleo.Bordes;

/// <summary>Cómo se mueve el borde.</summary>
/// <remarks>Los nombres se guardan en los ajustes: no se pueden cambiar.</remarks>
public enum Animacion
{
    /// <summary>Quieto.</summary>
    Ninguna,

    /// <summary>El dibujo avanza alrededor de la ventana.</summary>
    Avanza,

    /// <summary>Se apaga y se enciende despacio.</summary>
    Latido,

    /// <summary>Todos los colores, girando.</summary>
    Arcoiris,

    /// <summary>Una luz da vueltas y deja estela.</summary>
    Cometa,
}

/// <summary>Todo lo que hace falta para dibujar el borde de una ventana. Los colores van como 0xRRGGBB.</summary>
public sealed record EstiloBorde
{
    /// <summary>Grosor máximo que se permite elegir.</summary>
    public const int GrosorMax = 12;

    /// <summary>Redondeo máximo que se permite elegir.</summary>
    public const int RadioMax = 32;

    /// <summary>Velocidad máxima.</summary>
    public const int VelocidadMax = 5;

    /// <summary>Color del borde. Null: sin borde.</summary>
    public int? Linea { get; init; }

    /// <summary>Segundo color del dibujo. Null: en los huecos se ve la separación.</summary>
    public int? Segundo { get; init; }

    /// <summary>Color de la separación, que es lo que hay debajo.</summary>
    public int Fondo { get; init; }

    /// <summary>Dibujo.</summary>
    public Trazo Trazo { get; init; }

    /// <summary>Celdas del dibujo propio (ver <see cref="Bordes.Patron"/>).</summary>
    public string Patron { get; init; } = Bordes.Patron.DeSerie;

    /// <summary>Movimiento.</summary>
    public Animacion Animacion { get; init; }

    /// <summary>De 1 a <see cref="VelocidadMax"/>.</summary>
    public int Velocidad { get; init; } = 3;

    /// <summary>Grosor, en píxeles.</summary>
    public int Grosor { get; init; } = 2;

    /// <summary>Redondeo de las esquinas de la ventana, en píxeles. 0: en ángulo recto.</summary>
    public int Radio { get; init; } = 8;

    /// <summary>¿Da la vuelta a las esquinas? Si no, solo se dibuja en los lados rectos y en ellas se ve la separación.</summary>
    public bool Esquinas { get; init; } = true;

    /// <summary>¿Lleva borde también la central?</summary>
    public bool Central { get; init; } = true;

    /// <summary>¿Cambia con el tiempo? Una línea lisa que avanza se ve igual que quieta.</summary>
    public bool SeMueve => Linea != null && Animacion != Animacion.Ninguna && !(Animacion == Animacion.Avanza && Trazo == Trazo.Liso);

    /// <summary>Grosor a partir del cual se distingue el dibujo.</summary>
    public static int GrosorMinimo(Trazo t) => t switch
    {
        Trazo.Liso or Trazo.Degradado or Trazo.Rayas => 1,
        Trazo.Puntos => 3,
        Trazo.Propio => 6,
        _ => 4,
    };
}
