using System.Text.Json.Serialization;
using HyperWindows.Nucleo.Bordes;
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

    /// <summary>El que elija el usuario (<see cref="Ajustes.ColorContorno"/>).</summary>
    Propio,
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
    string colorContorno = ColorContornoDeSerie;
    string? colorSeparacion, colorBarra, colorSegundo;
    int grosor = 2, radio = Marcos.RadioWindows, velocidad = 3;
    string patron = Bordes.Patron.DeSerie;
    IReadOnlyList<string> patrones = [];

    /// <summary>Color propio del contorno hasta que el usuario elige otro.</summary>
    public const string ColorContornoDeSerie = "#7D7D7D";

    /// <summary>En pausa no se toca ninguna ventana.</summary>
    public bool Activo { get; init; } = true;

    /// <summary>Distribución con cuatro ventanas alrededor o más.</summary>
    public Modo Modo { get; init; } = Modo.EnL;

    /// <summary>Distribución elegida con una sola ventana alrededor. Null: no se ha elegido y sigue a la de una ventana más.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] // las versiones anteriores no saben leer null
    public Modo? ModoCon1 { get; init; }

    /// <summary>Distribución elegida con dos ventanas alrededor. Null: no se ha elegido y sigue a la de una ventana más.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] // las versiones anteriores no saben leer null
    public Modo? ModoCon2 { get; init; }

    /// <summary>Distribución elegida con tres ventanas alrededor. Null: no se ha elegido y sigue a la de una ventana más.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] // las versiones anteriores no saben leer null
    public Modo? ModoCon3 { get; init; }

    /// <summary>La distribución elegida para ese número de ventanas alrededor; null si no se ha elegido o no vale con ese número.</summary>
    public Modo? ModoCon(int vecinas)
    {
        var m = vecinas switch
        {
            <= 1 => ModoCon1,
            2 => ModoCon2,
            3 => ModoCon3,
            _ => Modo,
        };
        return m is { } elegida && Distribuciones.Valida(elegida, vecinas) ? m : null;
    }

    /// <summary>Los mismos ajustes con otra distribución para ese número de ventanas.</summary>
    public Ajustes ConModo(int vecinas, Modo m) => vecinas switch
    {
        <= 1 => this with { ModoCon1 = m },
        2 => this with { ModoCon2 = m },
        3 => this with { ModoCon3 = m },
        _ => this with { Modo = m },
    };

    /// <summary>
    /// Los mismos ajustes con otra distribución general (ajustes, bandeja o atajo). Se olvida lo elegido para menos ventanas:
    /// lo último que se elige vale para todos los grupos, cada uno con su versión.
    /// </summary>
    public Ajustes ConModoGeneral(Modo m) => this with { Modo = m, ModoCon1 = null, ModoCon2 = null, ModoCon3 = null };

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

    /// <summary>Color del contorno cuando es <see cref="Contorno.Propio"/>, como «#RRGGBB». Uno que no sea un color deja el de serie.</summary>
    public string ColorContorno { get => colorContorno; init => colorContorno = ColorHex.Normalizar(value) ?? ColorContornoDeSerie; }

    /// <summary>Cómo se dibuja el contorno.</summary>
    public Trazo Trazo { get; init; } = Trazo.Liso;

    /// <summary>Segundo color del dibujo, como «#RRGGBB». Null: en los huecos se ve la separación.</summary>
    public string? ColorSegundo { get => colorSegundo; init => colorSegundo = ColorHex.Normalizar(value); }

    /// <summary>Grosor del contorno, en píxeles.</summary>
    public int Grosor { get => grosor; init => grosor = Math.Clamp(value, 1, EstiloBorde.GrosorMax); }

    /// <summary>Redondeo de las esquinas, en píxeles.</summary>
    public int Radio { get => radio; init => radio = Math.Clamp(value, 0, EstiloBorde.RadioMax); }

    /// <summary>¿Lleva contorno también en las esquinas? Si no, solo en los lados rectos.</summary>
    public bool ContornoEsquinas { get; init; }

    /// <summary>¿Lleva contorno también la central?</summary>
    public bool ContornoCentral { get; init; } = true;

    /// <summary>Cómo se mueve el contorno.</summary>
    public Animacion Animacion { get; init; }

    /// <summary>Velocidad de la animación, de 1 a <see cref="EstiloBorde.VelocidadMax"/>.</summary>
    public int Velocidad { get => velocidad; init => velocidad = Math.Clamp(value, 1, EstiloBorde.VelocidadMax); }

    /// <summary>El patrón propio que se usa con <see cref="Trazo.Propio"/> (ver <see cref="Bordes.Patron"/>).</summary>
    public string Patron { get => patron; init => patron = Bordes.Patron.Normalizar(value) ?? Bordes.Patron.DeSerie; }

    /// <summary>Los patrones que ha dibujado el usuario, con su nombre (ver <see cref="Bordes.Patron.Guardar"/>).</summary>
    public IReadOnlyList<string> Patrones
    {
        get => patrones;
        init => patrones = value?.Count <= Bordes.Patron.Maximo && value.All(Bordes.Patron.EsGuardado)
            ? value
            : [.. (value ?? []).Where(Bordes.Patron.EsGuardado).Take(Bordes.Patron.Maximo)];
    }

    /// <summary>Otro dibujo. Si con el grosor de ahora no se distinguiría, se engorda lo justo.</summary>
    public Ajustes ConTrazo(Trazo t) => this with { Trazo = t, Grosor = Math.Max(Grosor, EstiloBorde.GrosorMinimo(t)) };

    /// <summary>Guarda un patrón nuevo y lo usa. Si ya no caben más, no cambia nada.</summary>
    public Ajustes ConPatronNuevo(string celdas) => Patrones.Count >= Bordes.Patron.Maximo || Bordes.Patron.Normalizar(celdas) == null
        ? this
        : ConTrazo(Trazo.Propio) with { Patron = celdas, Patrones = [.. Patrones, celdas] };

    /// <summary>Cambia el patrón número <paramref name="cual"/>, que pasa a ser el que se usa. Conserva su nombre.</summary>
    public Ajustes ConPatron(int cual, string celdas) =>
        ConTrazo(Trazo.Propio) with { Patron = celdas, Patrones = [.. Patrones.Select((p, i) => i == cual ? Bordes.Patron.Guardar(celdas, Bordes.Patron.Nombre(p)) : p)] };

    /// <summary>Pone nombre al patrón número <paramref name="cual"/>. Vacío: se queda sin él.</summary>
    public Ajustes ConNombre(int cual, string nombre) =>
        this with { Patrones = [.. Patrones.Select((p, i) => i == cual ? Bordes.Patron.Guardar(Bordes.Patron.Celdas(p), nombre) : p)] };

    /// <summary>Borra el patrón número <paramref name="cual"/>. Si era el que se usaba, la línea vuelve a ser continua.</summary>
    public Ajustes SinPatron(int cual) => this with
    {
        Patrones = [.. Patrones.Where((_, i) => i != cual)],
        Trazo = Trazo == Trazo.Propio && Bordes.Patron.Celdas(Patrones[cual]) == Patron ? Trazo.Liso : Trazo,
    };

    /// <summary>El aspecto de serie, sin perder los patrones dibujados.</summary>
    public Ajustes ConAspectoDeSerie()
    {
        var s = new Ajustes();
        return this with
        {
            Separacion = s.Separacion,
            Contorno = s.Contorno,
            ColorContorno = s.ColorContorno,
            Trazo = s.Trazo,
            ColorSeparacion = null,
            ColorBarra = null,
            ColorSegundo = null,
            Grosor = s.Grosor,
            Radio = s.Radio,
            ContornoEsquinas = s.ContornoEsquinas,
            ContornoCentral = s.ContornoCentral,
            Animacion = s.Animacion,
            Velocidad = s.Velocidad,
        };
    }

    /// <summary>El estilo con el que se dibuja el contorno.</summary>
    /// <param name="linea">Color del contorno, 0xRRGGBB, ya resuelto (puede ser el de Windows). Null: sin contorno.</param>
    /// <param name="separacionDeSerie">Color de la separación si no se ha elegido otro.</param>
    public EstiloBorde Borde(int? linea, int separacionDeSerie) => new()
    {
        Linea = linea,
        Segundo = ColorSegundo is { } s ? ColorHex.Valor(s) : null,
        Fondo = ColorSeparacion is { } f ? ColorHex.Valor(f) : separacionDeSerie,
        Trazo = Trazo,
        Patron = Patron,
        Animacion = Animacion,
        Velocidad = Velocidad,
        Grosor = linea == null ? 1 : Grosor, // sin contorno solo hace falta tapar la junta
        Radio = Radio,
        Esquinas = ContornoEsquinas,
        Central = ContornoCentral,
    };

    /// <summary>Color de la separación entre ventanas, como «#RRGGBB». Null: el de serie, gris oscuro.</summary>
    public string? ColorSeparacion { get => colorSeparacion; init => colorSeparacion = ColorHex.Normalizar(value); }

    /// <summary>Color de la barra que sale al acercar el ratón a una línea, como «#RRGGBB». Null: el de serie, gris claro.</summary>
    public string? ColorBarra { get => colorBarra; init => colorBarra = ColorHex.Normalizar(value); }

    /// <summary>¿Cambia algo de lo que se dibuja alrededor de las ventanas?</summary>
    public bool MismoAspecto(Ajustes otro)
    {
        ArgumentNullException.ThrowIfNull(otro);
        return (Separacion, Contorno, ColorContorno, ColorBarra) == (otro.Separacion, otro.Contorno, otro.ColorContorno, otro.ColorBarra)
            && Borde(0, -1) == otro.Borde(0, -1);
    }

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
    public static Modo Siguiente(Modo m)
    {
        var l = Distribuciones.Completas;
        return l[(l.ToList().IndexOf(m) + 1) % l.Count];
    }
}
