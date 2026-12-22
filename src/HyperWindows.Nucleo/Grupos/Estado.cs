using HyperWindows.Nucleo.Geometria;
using HyperWindows.Nucleo.Plataforma;

namespace HyperWindows.Nucleo.Grupos;

/// <summary>Distribución elegida para los grupos con <paramref name="Vecinas"/> ventanas alrededor (4: cuatro o más).</summary>
/// <param name="Vecinas">De 1 a 4.</param>
/// <param name="Modo">Distribución.</param>
public readonly record struct Preferencia(int Vecinas, Modo Modo);

/// <summary>Lo que comparten las piezas del motor: los grupos y las ventanas que el usuario tiene entre manos.</summary>
public sealed class EstadoGrupos
{
    readonly Dictionary<int, Modo> preferidas = [];

    /// <summary>El usuario ha elegido otra distribución para un número de ventanas (desde el panel o el atajo), para guardarla.</summary>
    public event EventHandler<Preferencia>? Preferido;

    /// <summary>Distribución de los grupos con cuatro ventanas alrededor o más.</summary>
    public Modo Modo { get; set; } = Modo.EnL;

    /// <summary>La distribución para un grupo con <paramref name="vecinas"/> ventanas alrededor: la que eligió el usuario para ese número o, si no eligió, la de una ventana más, adaptada.</summary>
    public Modo ModoPara(int vecinas)
    {
        if (vecinas >= Sesion.EsquinasLlenas)
        {
            return Distribuciones.Valida(Modo, vecinas) ? Modo : Modo.EnL;
        }

        int n = Math.Max(vecinas, 1);
        return preferidas.TryGetValue(n, out var m) ? m : Distribuciones.Adaptar(ModoPara(n + 1), n);
    }

    /// <summary>Recuerda la distribución elegida para ese número de ventanas. Una que no vale con ese número no se apunta.</summary>
    /// <returns>Si se ha apuntado.</returns>
    public bool Preferir(int vecinas, Modo m)
    {
        if (!Distribuciones.Valida(m, vecinas))
        {
            return false;
        }

        if (ModoPara(vecinas) != m)
        {
            Fijar(vecinas, m);
            Preferido?.Invoke(this, new Preferencia(Math.Clamp(vecinas, 1, Sesion.EsquinasLlenas), m));
        }

        return true;
    }

    /// <summary>Pone la distribución guardada para ese número de ventanas, sin avisar. Null (o una que no vale): la de una ventana más, adaptada.</summary>
    public void Fijar(int vecinas, Modo? m)
    {
        var elegida = m is { } x && Distribuciones.Valida(x, vecinas) ? m : null;
        if (vecinas >= Sesion.EsquinasLlenas)
        {
            Modo = elegida ?? Modo.EnL;
        }
        else if (elegida is { } modo)
        {
            preferidas[Math.Max(vecinas, 1)] = modo;
        }
        else
        {
            preferidas.Remove(Math.Max(vecinas, 1));
        }
    }

    /// <summary>Un grupo por monitor, como mucho.</summary>
    public IList<Sesion> Sesiones { get; } = new List<Sesion>();

    /// <summary>Ventanas que el usuario soltó a propósito: no se vuelven a coger hasta que las mueva.</summary>
    public ISet<nint> Sueltas { get; } = new HashSet<nint>();

    /// <summary>Ventana que se está arrastrando o estirando ahora mismo, o 0.</summary>
    public nint Moviendo { get; set; }

    /// <summary>¿Está el propio programa pidiendo a Windows que acople un grupo? Mientras, las ventanas cambian de sitio sin que sea cosa del usuario.</summary>
    public Func<bool> Acoplando { get; set; } = () => false;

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
