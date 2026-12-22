using HyperWindows.Nucleo.Geometria;
using HyperWindows.Nucleo.Plataforma;

namespace HyperWindows.Nucleo.Grupos;

/// <summary>Las piezas con las que trabaja el motor.</summary>
/// <param name="Estado">Grupos y ventanas en juego.</param>
/// <param name="Plan">Cuándo volver a mirar.</param>
/// <param name="Capas">Fondo y orden de apilado.</param>
/// <param name="Cortes">Forma en L.</param>
/// <param name="Colocador">Colocar, crear y soltar grupos.</param>
/// <param name="Revisor">Qué ha querido hacer el usuario.</param>
/// <param name="Detector">Grupos que se forman solos.</param>
/// <param name="Acciones">Lo que el usuario pide a mano.</param>
public sealed record PiezasMotor(
    EstadoGrupos Estado, Planificador Plan, Capas Capas, Cortes Cortes, Colocador Colocador, Revisor Revisor, Detector Detector, Acciones Acciones);

/// <summary>Sigue los movimientos de las ventanas y, al soltarlas, decide qué colocar. Actúa al soltar, no mientras se arrastra.</summary>
public sealed class Motor : IControlMotor, IDisposable
{
    readonly IVentanas ventanas;
    readonly IEventosVentanas eventos;
    readonly ITemporizador temporizador;
    readonly IGuia guia;
    readonly PiezasMotor p;
    readonly Dictionary<nint, Destino> porColocar = []; // soltadas sobre un hueco iluminado

    /// <summary>Crea el motor, deja como estaban las ventanas de una ejecución anterior y empieza a escuchar.</summary>
    public Motor(IVentanas ventanas, IFormas formas, IEventosVentanas eventos, ITemporizador temporizador, IGuia guia, PiezasMotor piezas)
    {
        ArgumentNullException.ThrowIfNull(formas);
        ArgumentNullException.ThrowIfNull(eventos);
        ArgumentNullException.ThrowIfNull(temporizador);
        (this.ventanas, this.eventos, this.temporizador, this.guia, p) = (ventanas, eventos, temporizador, guia, piezas);
        formas.LimpiarRestos();
        eventos.Cambio += AlCambio;
        temporizador.Vencido += AlVencer;
    }

    /// <inheritdoc/>
    public Modo Modo => p.Estado.Modo;

    /// <inheritdoc/>
    public bool Activo
    {
        get => p.Estado.Activo;
        set
        {
            if (p.Estado.Activo == value)
            {
                return;
            }

            p.Estado.Activo = value;
            Reiniciar();
        }
    }

    /// <inheritdoc/>
    public bool Automatico
    {
        get => p.Detector.Automatico;
        set
        {
            p.Detector.Automatico = value;
            MirarSiAutomatico();
        }
    }

    /// <summary>Con el modo automático, lo que ya esté colocado también cuenta.</summary>
    void MirarSiAutomatico()
    {
        if (p.Detector.Automatico && p.Estado.Activo)
        {
            p.Detector.MirarTodas();
            p.Plan.Programar();
        }
    }

    /// <inheritdoc/>
    public bool AdaptarTexto { get => p.Cortes.AdaptarTexto; set => p.Cortes.AdaptarTexto = value; }

    /// <inheritdoc/>
    public bool AjustarOtras
    {
        get => p.Colocador.AjustarOtras;
        set
        {
            if (p.Colocador.AjustarOtras == value)
            {
                return;
            }

            p.Colocador.AjustarOtras = value;
            Refrescar();
        }
    }

    /// <inheritdoc/>
    public bool Huecos { get => guia.Activa; set => guia.Activa = value; }

    /// <inheritdoc/>
    public void Reiniciar()
    {
        foreach (var s in p.Estado.Sesiones.ToList())
        {
            p.Colocador.Soltar(s);
        }

        p.Estado.Sueltas.Clear();
        p.Estado.SacarMovimientos();
        porColocar.Clear();
        p.Detector.Olvidar();
        p.Estado.Moviendo = 0;
        MirarSiAutomatico();
    }

    /// <inheritdoc/>
    public void Refrescar()
    {
        p.Cortes.Remarcar();
        foreach (var s in p.Estado.Sesiones.ToList())
        {
            p.Colocador.Colocar(s);
        }
    }

    /// <inheritdoc/>
    public void CambiarModo(Modo m)
    {
        p.Estado.Modo = m;
        foreach (var s in p.Estado.Sesiones.ToList())
        {
            s.Modo = m;
            p.Colocador.Colocar(s);
        }
    }

    /// <inheritdoc/>
    public void Preferir(int vecinas, Modo? m)
    {
        p.Estado.Fijar(vecinas, m);

        // También los que tienen menos, si siguen a esta.
        foreach (var s in p.Estado.Sesiones.Where(s => s.Modo != p.Estado.ModoPara(s.Miembros.Count)).ToList())
        {
            p.Colocador.Colocar(s);
        }
    }

    void AlCambio(object? origen, EventoVentana ev)
    {
        if (!p.Estado.Activo || ev.Ventana == 0)
        {
            return;
        }

        switch (ev.Tipo)
        {
            case TipoEvento.PrimerPlano: AlActivar(ev.Ventana); break;
            case TipoEvento.EmpiezaMover: AlEmpezar(ev.Ventana); break;
            case TipoEvento.TerminaMover: AlSoltar(ev.Ventana); break;
            case TipoEvento.Restaura: Tocar(ev.Ventana); break;
            default: AlCambiar(ev); break;
        }
    }

    void AlActivar(nint h)
    {
        foreach (var s in p.Estado.Sesiones.ToList())
        {
            p.Capas.Superponer(s);
        }

        p.Detector.Mirar(h);
        p.Plan.Programar();
    }

    void AlEmpezar(nint h)
    {
        p.Estado.Moviendo = h;
        guia.Empezar(h);
        if (p.Estado.Sesiones.FirstOrDefault(s => s.Miembro(h) != null) is { } suya)
        {
            p.Capas.Superponer(suya); // va entera y por encima
            p.Cortes.Recortar();
        }
    }

    void AlSoltar(nint h)
    {
        p.Estado.Moviendo = 0;
        if (guia.Terminar(h) is { } d)
        {
            porColocar[h] = d;
        }

        p.Estado.Arrastradas.Add(h);
        Tocar(h);
    }

    void Tocar(nint h)
    {
        p.Estado.Tocadas.Add(h);
        p.Plan.Programar();
    }

    void AlCambiar(EventoVentana ev)
    {
        if (ev.Ventana == p.Estado.Moviendo && !ventanas.AcopladaPorWindows(ev.Ventana))
        {
            p.Estado.Con(ev.Ventana)?.Desacoplada(ev.Ventana);
        }

        if (ev.Tipo == TipoEvento.Ubicacion && p.Cortes.Afecta(ev.Ventana))
        {
            p.Cortes.Recortar(); // el corte sigue a la central en vivo
        }

        if (p.Estado.Contiene(ev.Ventana))
        {
            p.Plan.Programar();
        }
    }

    void AlVencer(object? origen, EventArgs e)
    {
        if (p.Estado.Moviendo != 0 && ventanas.Existe(p.Estado.Moviendo))
        {
            return; // se adapta al soltar, no mientras se arrastra
        }

        p.Estado.Moviendo = 0;
        if (p.Plan.Asentando || p.Estado.Acoplando())
        {
            return;
        }

        p.Plan.Parar();
        if (p.Plan.PorAnotar)
        {
            Anotar();
        }

        var movimientos = p.Estado.SacarMovimientos();
        if (porColocar.Count > 0)
        {
            ColocarPendientes();
            return;
        }

        foreach (var s in p.Estado.Sesiones.ToList())
        {
            p.Revisor.Revisar(s, movimientos);
        }

        p.Cortes.Marcar();

        // Arrastrar sin Mayús es cosa de Windows: esas no forman grupo hasta que el usuario lo pida.
        p.Estado.Sueltas.UnionWith(movimientos.Arrastradas.Where(h => !p.Estado.Contiene(h)));
        p.Detector.Revisar([.. movimientos.Tocadas.Except(movimientos.Arrastradas)]);
    }

    /// <summary>Las aplicaciones tardan en aplicar el tamaño (y algunas imponen un mínimo): se anota dónde acaban de verdad.</summary>
    void Anotar()
    {
        p.Plan.PorAnotar = false;
        foreach (var s in p.Estado.Sesiones)
        {
            if (!p.Estado.Tocadas.Contains(s.Centro))
            {
                s.EsperadoCentro = ventanas.Marco(s.Centro);
            }

            foreach (var m in s.Miembros.Where(m => !p.Estado.Tocadas.Contains(m.Ventana)))
            {
                m.Esperado = ventanas.Marco(m.Ventana);
            }
        }
    }

    void ColocarPendientes()
    {
        var l = porColocar.ToList();
        porColocar.Clear();
        foreach (var (h, d) in l)
        {
            if (d.Hueco is { } hueco)
            {
                p.Acciones.Rellenar(h, d.Pantalla, hueco);
            }
            else
            {
                p.Acciones.ColocarEn(h, d.Pantalla, d.Modo, d.Esquina, d.Sustituye);
            }
        }

        p.Cortes.Marcar();
        p.Plan.Programar();
    }

    /// <summary>Deja de escuchar y devuelve cada ventana a su sitio.</summary>
    public void Dispose()
    {
        eventos.Cambio -= AlCambio;
        temporizador.Vencido -= AlVencer;
        p.Plan.Parar();
        foreach (var s in p.Estado.Sesiones.ToList())
        {
            p.Colocador.Soltar(s);
        }
    }
}
