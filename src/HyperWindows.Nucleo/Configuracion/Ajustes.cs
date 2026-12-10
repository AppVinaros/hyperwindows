using HyperWindows.Nucleo.Geometria;

namespace HyperWindows.Nucleo.Configuracion;

/// <summary>Color del contorno que se dibuja alrededor de cada ventana en L.</summary>
/// <remarks>Los nombres se guardan en los ajustes: no se pueden cambiar.</remarks>
public enum Contorno
{
    /// <summary>Sin contorno.</summary>
    Ninguno,

    /// <summary>Gris discreto.</summary>
    Gris,

    /// <summary>El color de énfasis de Windows.</summary>
    Windows,

    /// <summary>Naranja.</summary>
    Naranja,
}

/// <summary>Combinación de teclas: código de tecla virtual y modificadores, con los mismos valores que <c>System.Windows.Forms.Keys</c>.</summary>
/// <param name="Valor">Valor numérico; 0 es «sin atajo».</param>
public readonly record struct Atajo(int Valor)
{
    /// <summary>Bit de la tecla Mayús.</summary>
    public const int Mayus = 0x10000;

    /// <summary>Bit de la tecla Ctrl.</summary>
    public const int Control = 0x20000;

    /// <summary>Bit de la tecla Alt.</summary>
    public const int Alt = 0x40000;

    /// <summary>Parte del valor que es la tecla, sin modificadores.</summary>
    public const int MascaraTecla = 0xFFFF;

    /// <summary>Sin atajo.</summary>
    public static Atajo Ninguno { get; } = new(0);

    /// <summary>¿Es «sin atajo»?</summary>
    public bool Vacio => Valor == 0;

    /// <summary>Código de tecla virtual, sin modificadores.</summary>
    public int Tecla => Valor & MascaraTecla;

    /// <summary>¿Lleva Ctrl?</summary>
    public bool ConControl => (Valor & Control) != 0;

    /// <summary>¿Lleva Alt?</summary>
    public bool ConAlt => (Valor & Alt) != 0;

    /// <summary>¿Lleva Mayús?</summary>
    public bool ConMayus => (Valor & Mayus) != 0;

    /// <summary>Un atajo global tiene que llevar Ctrl o Alt: una tecla suelta dejaría de funcionar en los demás programas.</summary>
    public bool Valido => Vacio || ConControl || ConAlt;

    /// <summary>Crea un atajo con Ctrl+Alt y la tecla dada.</summary>
    public static Atajo CtrlAlt(char letra) => new(Control | Alt | char.ToUpperInvariant(letra));
}

/// <summary>Todo lo que el usuario puede elegir. Se guarda en JSON; lo que falte en el archivo toma el valor de serie.</summary>
public sealed record Ajustes
{
    IReadOnlyList<string> excluidas = [];
    int separacion = Distribucion.SeparacionPorDefecto;

    /// <summary>En pausa no se toca ninguna ventana.</summary>
    public bool Activo { get; init; } = true;

    /// <summary>Distribución.</summary>
    public Modo Modo { get; init; } = Modo.EnL;

    /// <summary>Formar los grupos solo al ver una ventana en el centro con las esquinas ocupadas.</summary>
    public bool Automatico { get; init; } = true;

    /// <summary>Iluminar el hueco al arrastrar.</summary>
    public bool Huecos { get; init; } = true;

    /// <summary>Panel junto al botón de maximizar.</summary>
    public bool Panel { get; init; } = true;

    /// <summary>Hacer fluir el texto de las terminales.</summary>
    public bool Texto { get; init; } = true;

    /// <summary>Dejar en rectángulo las ventanas que no saben ponerse en L.</summary>
    public bool Otras { get; init; }

    /// <summary>Separación entre ventanas, en píxeles (0…<see cref="Distribucion.SeparacionMax"/>).</summary>
    public int Separacion { get => separacion; init => separacion = Math.Clamp(value, 0, Distribucion.SeparacionMax); }

    /// <summary>Color del contorno.</summary>
    public Contorno Contorno { get; init; } = Contorno.Gris;

    /// <summary>Atajo para centrar o soltar la ventana activa.</summary>
    public Atajo AtajoCentrar { get; init; } = Atajo.CtrlAlt('C');

    /// <summary>Atajo para pasar a la siguiente distribución.</summary>
    public Atajo AtajoDistribucion { get; init; } = Atajo.CtrlAlt('D');

    /// <summary>Procesos (sin .exe) cuyas ventanas no se tocan.</summary>
    public IReadOnlyList<string> Excluidas
    {
        get => excluidas;
        init => excluidas = value ?? []; // los archivos antiguos guardan null
    }

    /// <summary>Si el usuario ya ha visto el tutorial.</summary>
    public bool TutorialVisto { get; init; }

    /// <summary>Mejor marca del juego oculto de «Acerca de».</summary>
    public int MejorMarca { get; init; }

    /// <summary>Un botón por grupo en la barra de tareas, con la miniatura del grupo entero.</summary>
    public bool BotonGrupo { get; init; } = true;

    /// <summary>Experimental: meter cada grupo también en un grupo de Windows (el que se ve en la barra de tareas).</summary>
    public bool GruposWindows { get; init; }

    /// <summary>Buscar versiones nuevas en GitHub al arrancar y una vez al día.</summary>
    public bool BuscarActualizaciones { get; init; } = true;

    /// <summary>¿Excluyen las mismas aplicaciones?</summary>
    public bool MismasExcluidas(Ajustes otro)
    {
        ArgumentNullException.ThrowIfNull(otro);
        return Excluidas.SequenceEqual(otro.Excluidas, StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>La distribución siguiente, en el orden del atajo.</summary>
    public static Modo Siguiente(Modo m) => m switch
    {
        Modo.EnL => Modo.Molinete,
        Modo.Molinete => Modo.Columnas,
        _ => Modo.EnL,
    };
}
