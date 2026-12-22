using HyperWindows.Nucleo.Plataforma;

namespace HyperWindows.Plataforma;

/// <summary>Las ventanas de verdad del escritorio, vistas por el motor.</summary>
internal sealed class VentanasWin32(Procesos procesos, FiltroVentanas filtro) : IVentanas, IOrdenVentanas, IFormas
{
    const string PropCorte = "HyperWindows.Corte", PropSeparacion = "HyperWindows.Separacion";
    const string PropVueltaXY = "HyperWindows.VueltaXY", PropVueltaWH = "HyperWindows.VueltaWH";
    const string ClaseWindowsTerminal = "CASCADIA_HOSTING_WINDOW_CLASS";
    const int RestaRegiones = 4;

    // Centrales que este programa mantiene por encima de sus vecinas.
    readonly HashSet<nint> fijadas = [];

    public bool Existe(nint h) => Win32.IsWindow(h);

    public bool Visible(nint h) => Win32.IsWindowVisible(h);

    public bool Minimizada(nint h) => Win32.IsIconic(h);

    public bool Maximizada(nint h) => Win32.IsZoomed(h);

    public bool EnOtroEscritorio(nint h) => Win32.Oculta(h);

    public bool AcopladaPorWindows(nint h) => Win32.Acoplada(h);

    public bool SiempreEncima(nint h) => Win32.SiempreEncima(h);

    public Rectangle Marco(nint h) => Win32.Marco(h);

    public Rectangle Exterior(nint h) => Win32.Ventana(h);

    public Size Minimo(nint h) => Win32.Minimo(h);

    public nint Activa() => Win32.GetForegroundWindow();

    public void Activar(nint h) => Win32.SetForegroundWindow(h);

    public void Mover(nint h, Rectangle marco) => Win32.Mover(h, marco);

    public void Desmaximizar(nint h)
    {
        if (Win32.IsZoomed(h))
        {
            Win32.Restaurar(h);
        }
    }

    /// <summary>¿Es una ventana normal de aplicación, que se puede mover y que el usuario no ha excluido?</summary>
    public bool Gestionable(nint h)
    {
        if (h == 0 || !Win32.IsWindowVisible(h) || Win32.Raiz(h) != h || Win32.Propietaria(h) != 0 || Win32.Oculta(h) || !DeAplicacion(h))
        {
            return false;
        }

        _ = Win32.GetWindowThreadProcessId(h, out var pid);
        return pid != Environment.ProcessId && !procesos.Protegido(pid) && filtro.Admite(procesos.Nombre(pid), Win32.Titulo(h));
    }

    /// <summary>Con borde redimensionable, que no sea de herramientas ni siempre encima (salvo las centrales que fija este programa) ni del escritorio.</summary>
    bool DeAplicacion(nint h) =>
        Win32.Redimensionable(h) && (!Win32.SiempreEncima(h) || fijadas.Contains(h))
        && Win32.Clase(h) is not ("Progman" or "WorkerW" or "Shell_TrayWnd" or "Windows.UI.Core.CoreWindow");

    /// <summary>¿Sabe poner su texto en L? Windows Terminal (con el espejo) y la terminal propia.</summary>
    public bool SabeFluir(nint h) =>
        EsWindowsTerminal(h) || filtro.HaceDeTerminal(Win32.Titulo(h))
        || (Win32.Clase(h).StartsWith("WindowsForms10", StringComparison.Ordinal) && NombreProceso(h) == "HyperWindows");

    public bool EsWindowsTerminal(nint h) => Win32.Clase(h) == ClaseWindowsTerminal;

    /// <summary>De la de más arriba a la de más abajo.</summary>
    public IReadOnlyList<nint> Visibles()
    {
        var l = new List<nint>();
        Win32.EnumWindows((h, _) =>
        {
            if (Gestionable(h) && !Win32.IsIconic(h))
            {
                l.Add(h);
            }

            return true;
        }, 0);
        return l;
    }

    /// <summary>Nombre del proceso de una ventana (para la lista de aplicaciones excluidas).</summary>
    public string NombreProceso(nint h)
    {
        _ = Win32.GetWindowThreadProcessId(h, out var pid);
        return procesos.Nombre(pid);
    }

    public void Fijar(nint h)
    {
        // Se mira la ventana y no solo la lista: si otro programa le ha quitado el «siempre encima», la central
        // seguiría apuntada como fijada y se quedaría detrás de sus vecinas hasta sacarla del grupo.
        if (fijadas.Add(h) | !Win32.SiempreEncima(h))
        {
            Win32.SetWindowPos(h, Win32.Encima, 0, 0, 0, 0, Win32.SoloOrden(h));
        }
    }

    public void Desfijar(nint h, nint tras = 0)
    {
        if (!fijadas.Remove(h) || !Win32.IsWindow(h))
        {
            return;
        }

        Win32.SetWindowPos(h, Win32.NoEncima, 0, 0, 0, 0, Win32.SoloOrden(h));
        if (tras != 0)
        {
            Win32.SetWindowPos(h, tras, 0, 0, 0, 0, Win32.SoloOrden(h));
        }
    }

    public void PonerDetras(nint h, nint de)
    {
        if (de != 0)
        {
            Win32.PonerDebajo(h, de);
        }
        else
        {
            Win32.SetWindowPos(h, 0, 0, 0, 0, 0, Win32.SoloOrden(h)); // 0: HWND_TOP
        }
    }

    /// <summary>Da a la ventana forma de L quitándole <paramref name="hueco"/> (coordenadas de pantalla). Vacío: vuelve a ser rectangular.</summary>
    public bool Recortar(nint h, Rectangle hueco, int radio)
    {
        if (Win32.IsHungAppWindow(h))
        {
            return false;
        }

        if (hueco.IsEmpty)
        {
            _ = Win32.SetWindowRgn(h, 0, true);
            return true;
        }

        var w = Win32.Ventana(h);
        nint forma = Win32.CreateRectRgn(0, 0, w.Width, w.Height);
        nint quita = Win32.CreateRoundRectRgn(hueco.Left - w.Left, hueco.Top - w.Top, hueco.Right - w.Left + 1, hueco.Bottom - w.Top + 1, radio * 2, radio * 2);
        _ = Win32.CombineRgn(forma, forma, quita, RestaRegiones);
        Win32.DeleteObject(quita);
        if (Win32.SetWindowRgn(h, forma, true) == 0)
        {
            Win32.DeleteObject(forma); // si va bien, la región pasa a ser de Windows
        }

        return true;
    }

    /// <summary>Deja dicho en la ventana quién la corta, para que la terminal haga fluir el texto alrededor.</summary>
    public void MarcarCorte(nint h, nint centro, int separacion)
    {
        if (centro == 0)
        {
            Win32.RemovePropW(h, PropCorte);
            Win32.RemovePropW(h, PropSeparacion);
            return;
        }

        Win32.SetPropW(h, PropSeparacion, separacion + 1); // +1: un 0 no se distingue de «no está»
        Win32.SetPropW(h, PropCorte, centro);
    }

    public void RecordarVuelta(nint h, Rectangle sitio)
    {
        if (sitio.IsEmpty)
        {
            Win32.RemovePropW(h, PropVueltaXY);
            Win32.RemovePropW(h, PropVueltaWH);
            return;
        }

        Win32.SetPropW(h, PropVueltaXY, Juntar(sitio.X, sitio.Y));
        Win32.SetPropW(h, PropVueltaWH, Juntar(sitio.Width, sitio.Height)); // nunca 0: el tamaño no es vacío
    }

    static nint Juntar(int a, int b) => (nint)(((long)a << 32) | (uint)b);

    static Rectangle Vuelta(nint h)
    {
        long xy = Win32.GetPropW(h, PropVueltaXY), wh = Win32.GetPropW(h, PropVueltaWH);
        return wh == 0 ? Rectangle.Empty : new Rectangle((int)(xy >> 32), (int)xy, (int)(wh >> 32), (int)wh);
    }

    /// <summary>Lee la separación que dejó <see cref="MarcarCorte"/>.</summary>
    public static int Separacion(nint h) => Math.Max(0, (int)Win32.GetPropW(h, PropSeparacion) - 1);

    /// <summary>Central que corta a esta ventana, o 0.</summary>
    public static nint Corte(nint h) => Win32.GetPropW(h, PropCorte);

    /// <summary>
    /// Si la vez anterior el programa se cerró de golpe (un fallo, el Administrador de tareas), deja las ventanas como al salir bien:
    /// sin recorte, la central sin ir encima y cada una en el sitio al que volvía al soltar el grupo.
    /// </summary>
    public void LimpiarRestos()
    {
        Win32.EnumWindows((h, _) =>
        {
            if (filtro.DeLaPrueba(Win32.Titulo(h)))
            {
                QuitarCorte(h);
                Devolver(h);
            }

            return true;
        }, 0);
    }

    void QuitarCorte(nint h)
    {
        nint centro = Corte(h);
        if (centro == 0)
        {
            return;
        }

        Recortar(h, Rectangle.Empty, 0);
        MarcarCorte(h, 0, 0);
        if (Win32.IsWindow(centro))
        {
            Win32.SetWindowPos(centro, Win32.NoEncima, 0, 0, 0, 0, Win32.SoloOrden(centro));
        }
    }

    void Devolver(nint h)
    {
        var sitio = Vuelta(h);
        if (sitio.IsEmpty)
        {
            return;
        }

        RecordarVuelta(h, Rectangle.Empty);
        if (!Win32.IsIconic(h) && !Win32.IsZoomed(h))
        {
            Win32.Mover(h, sitio);
        }
    }
}

/// <summary>Qué ventanas no se tocan: las aplicaciones que el usuario ha excluido y, en las pruebas, las que no son de la prueba.</summary>
internal sealed class FiltroVentanas
{
    HashSet<string> excluidas = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Solo para pruebas: limita el programa a ventanas cuyo título empiece así.</summary>
    public string? Prefijo { get; init; }

    /// <summary>Aplicaciones (nombre del proceso, sin .exe) que el usuario no quiere que se toquen.</summary>
    public IReadOnlyCollection<string> Excluidas
    {
        get => excluidas;
        set => excluidas = new HashSet<string>(value, StringComparer.OrdinalIgnoreCase);
    }

    public bool Admite(string proceso, string titulo) => titulo.Length > 0 && !excluidas.Contains(proceso) && DeLaPrueba(titulo);

    /// <summary>Fuera de las pruebas, todas lo son.</summary>
    public bool DeLaPrueba(string titulo) => Prefijo == null || titulo.StartsWith(Prefijo, StringComparison.Ordinal);

    /// <summary>En las pruebas, las ventanas cuyo título acaba en «[L]» hacen de terminal.</summary>
    public bool HaceDeTerminal(string titulo) => Prefijo != null && titulo.EndsWith("[L]", StringComparison.Ordinal);
}
