using System.ComponentModel;
using System.Diagnostics;
using System.Windows.Forms.Integration;
using HyperWindows.Nucleo.Actualizaciones;
using HyperWindows.Nucleo.Bordes;
using HyperWindows.Nucleo.Configuracion;
using HyperWindows.Nucleo.Geometria;
using HyperWindows.Nucleo.Grupos;
using HyperWindows.Plataforma;

namespace HyperWindows;

/// <summary>Lo que las ventanas de ajustes y el tutorial necesitan del programa.</summary>
internal interface IAplicacion
{
    /// <summary>Cambia cualquier ajuste.</summary>
    event EventHandler? Cambiado;

    Ajustes Ajustes { get; }

    /// <summary>Ventanas que están ahora en algún grupo.</summary>
    int Colocadas { get; }

    /// <summary>Color del contorno de las ventanas del grupo.</summary>
    Color Linea { get; }

    /// <summary>El contorno entero: colores, dibujo, movimiento y forma.</summary>
    EstiloBorde Borde { get; }

    IArranqueConWindows Arranque { get; }

    /// <summary>¿Otro programa usa ya el atajo de centrar o el de distribución?</summary>
    bool AtajoOcupado(int id);

    /// <summary>Único camino para cambiar algo: lo aplica al momento, lo guarda y avisa a la ventana y al menú.</summary>
    void Cambiar(Ajustes nuevos);

    /// <summary>Mientras se graba un atajo nuevo, los actuales no deben dispararse.</summary>
    void PausarAtajos(bool pausa);

    string Nombre(Atajo a);

    /// <summary>Aplicaciones con alguna ventana abierta, para elegir cuáles no se tocan.</summary>
    IReadOnlyList<string> AplicacionesAbiertas();

    void Ensenar();

    void TutorialVisto();

    void AbrirTerminal();

    /// <summary>Versiones nuevas en GitHub.</summary>
    IActualizaciones Actualizaciones { get; }
}

/// <summary>Cómo arranca: normal, o en las pruebas (sin atajos ni archivo de ajustes).</summary>
internal sealed record OpcionesArranque(bool Prueba);

/// <summary>Lleva cada ajuste a la pieza que lo usa.</summary>
internal sealed class AplicadorAjustes(IControlMotor motor, PanelAcople panel, Distribucion distribucion, FiltroVentanas filtro, Apariencia apariencia)
{
    /// <summary>Ajustes con los que arranca.</summary>
    public void Empezar(Ajustes a)
    {
        ArgumentNullException.ThrowIfNull(a);
        Aspecto(a);
        motor.CambiarModo(a.Modo);
        Preferencias(a);
        (motor.Activo, motor.AdaptarTexto, motor.AjustarOtras, motor.Huecos, motor.Automatico) = (a.Activo, a.Texto, a.Otras, a.Huecos, a.Automatico);
        panel.Activo = a.Activo && a.Panel;
    }

    /// <summary>Aplica solo lo que ha cambiado.</summary>
    public void Aplicar(Ajustes v, Ajustes n)
    {
        ArgumentNullException.ThrowIfNull(v);
        ArgumentNullException.ThrowIfNull(n);
        Aspecto(n);
        Motor(v, n);
        panel.Activo = n.Activo && n.Panel;
        if (!v.MismoAspecto(n))
        {
            motor.Refrescar();
        }

        if (!v.MismasExcluidas(n))
        {
            motor.Reiniciar();
        }
    }

    void Preferencias(Ajustes a)
    {
        for (int n = 1; n < Sesion.EsquinasLlenas; n++)
        {
            motor.Preferir(n, a.ModoCon(n));
        }
    }

    void Motor(Ajustes v, Ajustes n)
    {
        if (v.Modo != n.Modo)
        {
            motor.CambiarModo(n.Modo);
        }

        Preferencias(n);

        if (v.Texto != n.Texto)
        {
            motor.AdaptarTexto = n.Texto;
        }

        (motor.AjustarOtras, motor.Huecos) = (n.Otras, n.Huecos);
        if (v.Automatico != n.Automatico)
        {
            motor.Automatico = n.Automatico;
        }

        motor.Activo = n.Activo;
    }

    void Aspecto(Ajustes a)
    {
        distribucion.Separacion = a.Separacion;
        apariencia.Poner(a);
        distribucion.RadioCorte = Marcos.RadioCorte(apariencia.Estilo, a.Separacion);
        distribucion.MargenCentral = Marcos.MargenCentral(apariencia.Estilo, a.Separacion);
        filtro.Excluidas = [.. a.Excluidas];
    }
}

/// <summary>Une el motor, el icono de la bandeja y la ventana de ajustes.</summary>
internal sealed class Programa : ApplicationContext, IAplicacion
{
    const string AvisoAtajoOcupado = "Otro programa ya usa uno de los atajos de teclado. Puedes cambiarlo en HyperWindows, en «Atajos».";
    const string AvisoSinGuardar = "No se han podido guardar los ajustes. Seguirán activos hasta que cierres el programa.";

    readonly OpcionesArranque opciones;
    readonly AplicadorAjustes aplicador;
    readonly IAlmacenAjustes almacen;
    readonly IAccionesGrupos acciones;
    readonly IConsultaGrupos consulta;
    readonly Bandeja bandeja;
    readonly Atajos atajos;
    readonly NombresAtajo nombres;
    readonly VentanasWin32 ventanas;
    readonly Apariencia apariencia;
    readonly Actualizador actualizador;
    readonly GruposWindows gruposWindows;
    readonly BotonesGrupo botones;
    readonly HashSet<int> ocupados = [];
    VentanaAjustes? ventana;
    Bienvenida? bienvenida;

    public Programa(Ajustes inicial, OpcionesArranque opciones, AplicadorAjustes aplicador, IAlmacenAjustes almacen, Servicios s)
    {
        ArgumentNullException.ThrowIfNull(s);
        (Ajustes, this.opciones, this.aplicador, this.almacen) = (inicial, opciones, aplicador, almacen);
        (acciones, consulta, bandeja, atajos, nombres, ventanas, apariencia, Arranque) = (s.Acciones, s.Consulta, s.Bandeja, s.Atajos, s.Nombres, s.Ventanas, s.Apariencia, s.Arranque);
        actualizador = s.Actualizador;
        actualizador.Disponible += (_, v) => bandeja.Ofrecer($"Ya está disponible HyperWindows {LectorVersiones.Texto(v.Numero)}. Pulsa aquí para actualizar.", MostrarActualizacion);
        actualizador.Vigilar(!opciones.Prueba && inicial.BuscarActualizaciones);
        gruposWindows = s.GruposWindows;
        gruposWindows.Activar(!opciones.Prueba && inicial.GruposWindows);
        botones = s.Botones;
        botones.Activar(!opciones.Prueba && inicial.BotonGrupo);
        aplicador.Empezar(inicial);
        bandeja.Preparar(new AccionesBandeja(Mostrar, Cambiar, acciones.Alternar, AbrirTerminal, ExitThread));
        atajos.Pulsado += (_, id) => AlPulsar(id);
        consulta.Preferido += (_, p) => Cambiar(Ajustes.ConModo(p.Vecinas, p.Modo)); // lo elegido en el panel se guarda para ese número de ventanas
        atajos.Recado += (_, r) => AlRecibir(r);
        PonerAtajos();
        if (ocupados.Count > 0)
        {
            bandeja.Avisar(AvisoAtajoOcupado);
        }

        bandeja.Pintar(Ajustes, nombres.Nombre(Ajustes.AtajoCentrar));
    }

    public event EventHandler? Cambiado;

    public Ajustes Ajustes { get; private set; }

    public int Colocadas => consulta.Colocadas;

    public Color Linea => apariencia.Linea;

    public EstiloBorde Borde => apariencia.Estilo;

    public IArranqueConWindows Arranque { get; }

    public IActualizaciones Actualizaciones => actualizador;

    public bool AtajoOcupado(int id) => ocupados.Contains(id);

    public string Nombre(Atajo a) => nombres.Nombre(a);

    public IReadOnlyList<string> AplicacionesAbiertas() =>
        [.. ventanas.Visibles().Select(ventanas.NombreProceso).Where(n => n.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.OrdinalIgnoreCase)];

    void AlPulsar(int id)
    {
        if (id == Atajos.Centrar)
        {
            acciones.Alternar();
        }
        else
        {
            Cambiar(Ajustes.ConModoGeneral(Ajustes.Siguiente(Ajustes.Modo)));
        }
    }

    void AlRecibir(int recado)
    {
        if (recado == Atajos.Abrir)
        {
            Mostrar();
        }
        else
        {
            ExitThread();
        }
    }

    void PonerAtajos()
    {
        if (opciones.Prueba)
        {
            return;
        }

        ocupados.Clear();
        foreach (var (id, a) in new[] { (Atajos.Centrar, Ajustes.AtajoCentrar), (Atajos.Distribucion, Ajustes.AtajoDistribucion) })
        {
            if (!atajos.Registrar(id, a))
            {
                ocupados.Add(id);
            }
        }
    }

    public void PausarAtajos(bool pausa)
    {
        if (!pausa)
        {
            PonerAtajos();
            return;
        }

        atajos.Registrar(Atajos.Centrar, Atajo.Ninguno);
        atajos.Registrar(Atajos.Distribucion, Atajo.Ninguno);
    }

    public void Cambiar(Ajustes nuevos)
    {
        ArgumentNullException.ThrowIfNull(nuevos);
        var v = Ajustes;
        Ajustes = nuevos;
        aplicador.Aplicar(v, nuevos);
        if (v.AtajoCentrar != nuevos.AtajoCentrar || v.AtajoDistribucion != nuevos.AtajoDistribucion)
        {
            PonerAtajos();
        }

        if (!opciones.Prueba && !almacen.Guardar(nuevos))
        {
            bandeja.Avisar(AvisoSinGuardar);
        }

        Barra(v, nuevos);
        if (v.BuscarActualizaciones != nuevos.BuscarActualizaciones)
        {
            actualizador.Vigilar(!opciones.Prueba && nuevos.BuscarActualizaciones);
        }

        bandeja.Pintar(nuevos, nombres.Nombre(nuevos.AtajoCentrar));
        Cambiado?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Lo que aparece en la barra de tareas: el botón propio de cada grupo y el grupo de Windows.</summary>
    void Barra(Ajustes v, Ajustes n)
    {
        if (v.GruposWindows != n.GruposWindows)
        {
            gruposWindows.Activar(!opciones.Prueba && n.GruposWindows);
        }

        if (v.BotonGrupo != n.BotonGrupo)
        {
            botones.Activar(!opciones.Prueba && n.BotonGrupo);
        }
    }

    public void AbrirTerminal()
    {
        try
        {
            Process.Start(Environment.ProcessPath!, "--terminal")?.Dispose();
        }
        catch (Win32Exception)
        {
            bandeja.Avisar("No se ha podido abrir la terminal.");
        }
    }

    /// <summary>Abre la ventana de ajustes; la primera vez, el tutorial.</summary>
    public void Mostrar()
    {
        if (!Ajustes.TutorialVisto && bienvenida == null)
        {
            Ensenar();
            return;
        }

        if (ventana == null)
        {
            PrepararWpf();
            ventana = new VentanaAjustes(this);
            ventana.Closed += (_, _) => ventana = null;
        }

        Traer(ventana);
    }

    /// <summary>Abre los ajustes en «Acerca de», donde está el botón de actualizar.</summary>
    void MostrarActualizacion()
    {
        Mostrar();
        ventana?.IrAAcercaDe();
    }

    public void Ensenar()
    {
        if (bienvenida == null)
        {
            PrepararWpf();
            bienvenida = new Bienvenida(this);
            bienvenida.Closed += (_, _) => bienvenida = null;
        }

        Traer(bienvenida);
    }

    public void TutorialVisto()
    {
        if (!Ajustes.TutorialVisto)
        {
            Cambiar(Ajustes with { TutorialVisto = true });
        }
    }

    static void PrepararWpf()
    {
        if (System.Windows.Application.Current == null)
        {
            _ = new System.Windows.Application { ShutdownMode = System.Windows.ShutdownMode.OnExplicitShutdown, ThemeMode = System.Windows.ThemeMode.System };
        }
    }

    static void Traer(System.Windows.Window v)
    {
        if (!v.IsVisible)
        {
            ElementHost.EnableModelessKeyboardInterop(v); // el bucle de mensajes es de WinForms
            v.Show();
        }

        if (v.WindowState == System.Windows.WindowState.Minimized)
        {
            v.WindowState = System.Windows.WindowState.Normal;
        }

        v.Activate();
    }

    protected override void ExitThreadCore()
    {
        bienvenida?.Close();
        ventana?.Close();
        base.ExitThreadCore();
    }
}

/// <summary>Las piezas que usa <see cref="Programa"/>, juntas para no tener un constructor kilométrico.</summary>
internal sealed record Servicios(
    IAccionesGrupos Acciones, IConsultaGrupos Consulta, Bandeja Bandeja, Atajos Atajos, NombresAtajo Nombres,
    VentanasWin32 Ventanas, Apariencia Apariencia, IArranqueConWindows Arranque, Tirador Tirador, Actualizador Actualizador, GruposWindows GruposWindows, BotonesGrupo Botones);
