using HyperWindows.Nucleo.Geometria;
using HyperWindows.Nucleo.Plataforma;

namespace HyperWindows.Nucleo.Grupos;

/// <summary>Lo que comparten las piezas del motor: los grupos y las ventanas que el usuario tiene entre manos.</summary>
public sealed class EstadoGrupos
{
    /// <summary>Distribución para los grupos nuevos.</summary>
    public Modo Modo { get; set; } = Modo.EnL;

    /// <summary>Un grupo por monitor, como mucho.</summary>
    public IList<Sesion> Sesiones { get; } = new List<Sesion>();

    /// <summary>Ventanas que el usuario soltó a propósito: no se vuelven a coger hasta que las mueva.</summary>
    public ISet<nint> Sueltas { get; } = new HashSet<nint>();

    /// <summary>Ventana que se está arrastrando o estirando ahora mismo, o 0.</summary>
    public nint Moviendo { get; set; }

    /// <summary>En pausa no se toca ninguna ventana.</summary>
    public bool Activo { get; set; } = true;

    /// <summary>Ventanas movidas, estiradas o restauradas desde la última revisión.</summary>
    public ISet<nint> Tocadas { get; } = new HashSet<nint>();

    /// <summary>De las tocadas, las que el usuario ha llevado a mano (no solo restauradas).</summary>
    public ISet<nint> Arrastradas { get; } = new HashSet<nint>();

    /// <summary>Recoge los movimientos pendientes y los olvida.</summary>
    public Movimientos SacarMovimientos()
    {
        var m = new Movimientos([.. Tocadas], new HashSet<nint>(Arrastradas));
        Tocadas.Clear();
        Arrastradas.Clear();
        return m;
    }

    /// <summary>El grupo de ese monitor, o null.</summary>
    public Sesion? DeMonitor(string monitor) => Sesiones.FirstOrDefault(s => s.Monitor == monitor);

    /// <summary>El grupo cuya central es esa ventana, o null.</summary>
    public Sesion? ConCentro(nint h) => Sesiones.FirstOrDefault(s => s.Centro == h);

    /// <summary>El grupo en el que está la ventana, sea central o no, o null.</summary>
    public Sesion? Con(nint h) => Sesiones.FirstOrDefault(s => s.Contiene(h));

    /// <summary>¿Está la ventana en algún grupo?</summary>
    public bool Contiene(nint h) => Con(h) != null;
}

/// <summary>Cuándo vuelve a mirar el motor. Las aplicaciones tardan en aplicar el tamaño, así que tras colocar se espera a que se asienten.</summary>
public sealed class Planificador(ITemporizador temporizador, IReloj reloj)
{
    /// <summary>Tiempo que se deja a las aplicaciones para ponerse en su sitio.</summary>
    public const int EsperaAsentar = 350;

    long hasta;

    /// <summary>Al vencer hay que anotar dónde han acabado de verdad las ventanas.</summary>
    public bool PorAnotar { get; set; }

    /// <summary>¿Hay que esperar todavía?</summary>
    public bool Asentando => reloj.Milisegundos < hasta;

    /// <summary>Vuelve a mirar en cuanto venza el temporizador.</summary>
    public void Programar() => temporizador.Reprogramar();

    /// <summary>Tras colocar: espera a que se asienten y anota dónde quedan.</summary>
    public void Asentar()
    {
        PorAnotar = true;
        Esperar(EsperaAsentar);
    }

    /// <summary>No mira hasta dentro de <paramref name="ms"/> milisegundos.</summary>
    public void Esperar(int ms)
    {
        hasta = reloj.Milisegundos + ms;
        Programar();
    }

    /// <summary>Deja de esperar.</summary>
    public void Parar() => temporizador.Parar();
}
