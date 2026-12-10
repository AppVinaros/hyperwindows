using HyperWindows.Nucleo.Geometria;
using HyperWindows.Nucleo.Grupos;
using HyperWindows.Nucleo.Plataforma;

namespace HyperWindows.Nucleo.Pruebas.Falsos;

/// <summary>El motor montado sobre el escritorio simulado, igual que lo monta el programa.</summary>
public sealed class Banco : IDisposable
{
    public Escritorio E { get; } = new();
    public RelojFalso Reloj { get; } = new();
    public TemporizadorFalso Temporizador { get; } = new();
    public EventosFalsos Eventos { get; } = new();
    public GuiaFalsa Guia { get; } = new();
    public FondosFalsos Fondos { get; } = new();
    public EspejosFalsos Espejos { get; } = new();
    public AvisosFalsos Avisos { get; } = new();
    public Distribucion Distribucion { get; } = new();
    public EstadoGrupos Estado { get; } = new();
    public Planificador Plan { get; }
    public Capas Capas { get; }
    public Cortes Cortes { get; }
    public Colocador Colocador { get; }
    public Vecindario Vecindario { get; }
    public Revisor Revisor { get; }
    public Detector Detector { get; }
    public Acciones Acciones { get; }
    public ConsultaGrupos Consulta { get; }
    public Motor Motor { get; }

    public Banco(Modo modo = Modo.EnL, bool automatico = true, bool otras = false)
    {
        Estado.Modo = modo;
        Plan = new Planificador(Temporizador, Reloj);
        Capas = new Capas(E, E, E, Fondos, Distribucion, Estado);
        Cortes = new Cortes(E, E, Espejos, Avisos, Distribucion, Estado, Capas);
        Colocador = new Colocador(E, E, Distribucion, new Encaje(Distribucion), Estado, Plan, Capas, Cortes) { AjustarOtras = otras };
        Vecindario = new Vecindario(E, E);
        Revisor = new Revisor(E, Distribucion, Estado, Capas, Colocador);
        Detector = new Detector(E, Distribucion, Estado, Capas, Colocador, Vecindario);
        Acciones = new Acciones(E, E, Avisos, Distribucion, Estado, Plan, Capas, Colocador, Vecindario);
        Consulta = new ConsultaGrupos(Estado, E, E, Distribucion);
        Motor = new Motor(E, E, Eventos, Temporizador, Guia, new PiezasMotor(Estado, Plan, Capas, Cortes, Colocador, Revisor, Detector, Acciones))
        {
            Automatico = automatico,
        };
    }

    public Rectangle Area => E.Principal.Area;

    /// <summary>Cuatro ventanas, una en cada cuadrante, y la central en el centro habitual (la de más arriba).</summary>
    public (nint Centro, nint[] Esquinas) Cuatro(Action<int, VentanaFalsa>? como = null)
    {
        var esquinas = Esquinas.Todas.Select((e, i) => E.Abrir(Rectangulos.Cuadrante(e, Area), v => como?.Invoke(i, v)).H).ToArray();
        var centro = E.Abrir(Rectangulos.CentroHabitual(Area)).H;
        return (centro, esquinas);
    }

    /// <summary>Deja pasar el tiempo hasta que el motor se quede quieto.</summary>
    public void Esperar(int vueltas = 6)
    {
        for (int i = 0; i < vueltas && Temporizador.EnMarcha; i++)
        {
            Reloj.Milisegundos += 400;
            Temporizador.Vencer();
        }
    }

    /// <summary>El usuario arrastra la ventana y la suelta en <paramref name="r"/>.</summary>
    public void Arrastrar(nint h, Rectangle r)
    {
        Eventos.Lanzar(TipoEvento.EmpiezaMover, h);
        E[h].Marco = r;
        Eventos.Lanzar(TipoEvento.Ubicacion, h);
        Eventos.Lanzar(TipoEvento.TerminaMover, h);
        Esperar();
    }

    /// <summary>Forma el grupo con la central en primer plano.</summary>
    public (nint Centro, nint[] Esquinas) Grupo(Action<int, VentanaFalsa>? como = null)
    {
        var g = Cuatro(como);
        E.Traer(g.Centro);
        Eventos.Lanzar(TipoEvento.PrimerPlano, g.Centro);
        Esperar();
        return g;
    }

    public Sesion? Sesion => Estado.Sesiones.FirstOrDefault();

    public void Dispose() => Motor.Dispose();
}
