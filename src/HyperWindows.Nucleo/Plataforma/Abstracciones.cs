using System.Drawing;

namespace HyperWindows.Nucleo.Plataforma;

/// <summary>Un monitor: su nombre de sistema y la zona de trabajo (sin la barra de tareas).</summary>
/// <param name="Nombre">Nombre del dispositivo, único mientras esté conectado.</param>
/// <param name="Area">Zona de trabajo en coordenadas de pantalla.</param>
public sealed record Pantalla(string Nombre, Rectangle Area);

/// <summary>Consultas y órdenes sobre las ventanas de nivel superior del escritorio.</summary>
/// <remarks>Las ventanas se identifican con su manejador de Windows. Todas las consultas toleran ventanas ya cerradas.</remarks>
public interface IVentanas
{
    /// <summary>¿Sigue abierta?</summary>
    bool Existe(nint h);

    /// <summary>¿Está visible (no escondida)?</summary>
    bool Visible(nint h);

    /// <summary>¿Está minimizada?</summary>
    bool Minimizada(nint h);

    /// <summary>¿Está maximizada?</summary>
    bool Maximizada(nint h);

    /// <summary>¿Está en otro escritorio virtual (o escondida por el sistema)?</summary>
    bool EnOtroEscritorio(nint h);

    /// <summary>¿La ha acoplado Windows (Snap: a un borde, con Win+flechas o con los diseños)?</summary>
    bool AcopladaPorWindows(nint h);

    /// <summary>¿Es una ventana normal que se puede colocar (no herramienta, no fija encima, no excluida, se deja mover)?</summary>
    bool Gestionable(nint h);

    /// <summary>¿Sabe repartir su contenido en L (las terminales)?</summary>
    bool SabeFluir(nint h);

    /// <summary>¿Es una ventana de Windows Terminal, a la que hay que poner un espejo para que su texto fluya?</summary>
    bool EsWindowsTerminal(nint h);

    /// <summary>¿Está marcada como «siempre encima»?</summary>
    bool SiempreEncima(nint h);

    /// <summary>Rectángulo que se ve, sin los bordes invisibles de Windows 11.</summary>
    Rectangle Marco(nint h);

    /// <summary>Rectángulo completo de la ventana, con los bordes invisibles.</summary>
    Rectangle Exterior(nint h);

    /// <summary>Tamaño visible más pequeño que admite la aplicación.</summary>
    Size Minimo(nint h);

    /// <summary>Ventanas gestionables y no minimizadas, de la de más arriba a la de más abajo.</summary>
    IReadOnlyList<nint> Visibles();

    /// <summary>Ventana activa, o 0.</summary>
    nint Activa();

    /// <summary>Pasa la ventana a primer plano.</summary>
    void Activar(nint h);

    /// <summary>Coloca la ventana para que lo que se ve ocupe <paramref name="marco"/>. No roba el foco ni espera a la aplicación.</summary>
    void Mover(nint h, Rectangle marco);

    /// <summary>Si está maximizada, la restaura y espera a que cambien sus bordes.</summary>
    void Desmaximizar(nint h);
}

/// <summary>Orden de apilado: la central se mantiene por encima de sus vecinas mientras se trabaja con el grupo.</summary>
public interface IOrdenVentanas
{
    /// <summary>Pone la ventana por encima de las normales.</summary>
    void Fijar(nint h);

    /// <summary>Deja de mantenerla encima: queda arriba de las normales o, si se da <paramref name="tras"/>, justo debajo de esa.</summary>
    void Desfijar(nint h, nint tras = 0);

    /// <summary>Sube la ventana, sin activarla, justo debajo de <paramref name="de"/>; con 0, arriba de las normales.</summary>
    void PonerDetras(nint h, nint de);
}

/// <summary>Forma de las ventanas en L y marca que les dice a las terminales quién las corta.</summary>
public interface IFormas
{
    /// <summary>Quita a la ventana el hueco (en coordenadas de pantalla). Vacío: vuelve a ser rectangular.</summary>
    /// <param name="h">Ventana.</param>
    /// <param name="hueco">Lo que se quita.</param>
    /// <param name="radio">Redondeo de las esquinas del hueco.</param>
    /// <returns>False si la aplicación no responde y hay que reintentarlo.</returns>
    bool Recortar(nint h, Rectangle hueco, int radio);

    /// <summary>Deja dicho en la ventana qué central la corta y con qué separación. Con <paramref name="centro"/> 0 se borra.</summary>
    void MarcarCorte(nint h, nint centro, int separacion);

    /// <summary>Deja dicho en la ventana adónde vuelve al soltar el grupo, por si el programa se cierra de golpe. Vacío: se borra.</summary>
    void RecordarVuelta(nint h, Rectangle sitio);

    /// <summary>Deja como estaban las ventanas cortadas si la vez anterior el programa se cerró de golpe.</summary>
    void LimpiarRestos();
}

/// <summary>Monitores conectados.</summary>
public interface IPantallas
{
    /// <summary>El monitor que contiene la mayor parte del rectángulo.</summary>
    Pantalla De(Rectangle r);

    /// <summary>El monitor con ese nombre, o null si ya no está conectado.</summary>
    Pantalla? Buscar(string nombre);
}

/// <summary>Reloj monótono, en milisegundos.</summary>
public interface IReloj
{
    /// <summary>Milisegundos desde un origen fijo.</summary>
    long Milisegundos { get; }
}

/// <summary>Temporizador periódico: tras <see cref="Reprogramar"/> salta cada plazo hasta que se le pare.</summary>
public interface ITemporizador
{
    /// <summary>Salta cada vez que vence el plazo.</summary>
    event EventHandler? Vencido;

    /// <summary>Vuelve a contar el plazo desde ahora.</summary>
    void Reprogramar();

    /// <summary>Deja de contar.</summary>
    void Parar();
}

/// <summary>Qué le ha pasado a una ventana.</summary>
public enum TipoEvento
{
    /// <summary>Ha pasado a primer plano.</summary>
    PrimerPlano,

    /// <summary>El usuario empieza a moverla o a cambiarle el tamaño.</summary>
    EmpiezaMover,

    /// <summary>El usuario la ha soltado.</summary>
    TerminaMover,

    /// <summary>Se ha minimizado.</summary>
    Minimiza,

    /// <summary>Se ha restaurado tras estar minimizada.</summary>
    Restaura,

    /// <summary>Se ha cerrado.</summary>
    Destruye,

    /// <summary>Se ha escondido.</summary>
    Esconde,

    /// <summary>Ha cambiado de sitio o de tamaño.</summary>
    Ubicacion,
}

/// <summary>Un cambio en una ventana de nivel superior.</summary>
/// <param name="Tipo">Qué ha pasado.</param>
/// <param name="Ventana">A qué ventana.</param>
public readonly record struct EventoVentana(TipoEvento Tipo, nint Ventana);

/// <summary>Fuente de los cambios en las ventanas del escritorio.</summary>
public interface IEventosVentanas
{
    /// <summary>Salta con cada cambio, en el hilo de la interfaz.</summary>
    event EventHandler<EventoVentana>? Cambio;
}

/// <summary>Plancha bajo la central que tapa las separaciones del grupo y dibuja el contorno de cada ventana en L.</summary>
public interface IFondo : IDisposable
{
    /// <summary>Manejador de la plancha, para que el tirador la trate como parte del grupo.</summary>
    nint Ventana { get; }

    /// <summary>Se ajusta a la central y a sus vecinas. Con <paramref name="entero"/> tapa también los trozos que no usa ninguna.</summary>
    void Seguir(nint centro, IReadOnlyList<Rectangle> vecinas, int separacion, Rectangle area, bool entero);
}

/// <summary>Crea planchas de fondo.</summary>
public interface IFabricaFondos
{
    /// <summary>Una plancha nueva, escondida hasta que se le diga a quién seguir.</summary>
    IFondo Crear();
}

/// <summary>Capas que copian el texto de Windows Terminal y lo recolocan alrededor del corte.</summary>
public interface IEspejos
{
    /// <summary>Pone un espejo a la ventana si no lo tiene.</summary>
    /// <returns>False si no se ha podido.</returns>
    bool Poner(nint h);

    /// <summary>Quita el espejo de la ventana, si lo tiene.</summary>
    void Quitar(nint h);

    /// <summary>Quita todos los espejos.</summary>
    void QuitarTodos();
}

/// <summary>Mensajes breves para el usuario (globos junto al reloj).</summary>
public interface IAvisos
{
    /// <summary>Enseña el mensaje.</summary>
    void Avisar(string texto);
}
