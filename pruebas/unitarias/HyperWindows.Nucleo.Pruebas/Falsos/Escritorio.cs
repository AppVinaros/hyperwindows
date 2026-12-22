using HyperWindows.Nucleo.Plataforma;

namespace HyperWindows.Nucleo.Pruebas.Falsos;

/// <summary>Una ventana del escritorio simulado.</summary>
public sealed class VentanaFalsa
{
    public required nint H { get; init; }
    public Rectangle Marco { get; set; }
    public bool Visible { get; set; } = true;
    public bool Minimizada { get; set; }
    public bool Maximizada { get; set; }
    public bool Oculta { get; set; }
    public bool Acoplada { get; set; }
    public bool Gestionable { get; set; } = true;
    public bool Fluye { get; set; }
    public bool WindowsTerminal { get; set; }
    public bool SiempreEncima { get; set; }
    public Size Minimo { get; set; } = new(136, 39);
    public bool Cuelga { get; set; }
}

/// <summary>Escritorio en memoria: ventanas, monitores y lo que el programa les hace.</summary>
public sealed class Escritorio : IVentanas, IOrdenVentanas, IFormas, IPantallas
{
    /// <summary>Bordes invisibles de Windows 11 alrededor del marco.</summary>
    public const int Borde = 7;

    readonly List<VentanaFalsa> orden = []; // de arriba abajo
    nint siguiente = 100;

    public List<Pantalla> Monitores { get; } = [new("\\\\.\\DISPLAY1", new Rectangle(0, 0, 1920, 1032))];
    public nint ActivaAhora { get; set; }
    public HashSet<nint> Fijadas { get; } = [];
    public List<(nint H, nint Tras)> Desfijadas { get; } = [];
    public Dictionary<nint, Rectangle> Recortes { get; } = [];
    public Dictionary<nint, int> Radios { get; } = [];
    public Dictionary<nint, (nint Centro, int Separacion)> Marcas { get; } = [];
    public List<(nint H, Rectangle R)> Movimientos { get; } = [];
    public bool Limpiado { get; private set; }

    /// <summary>Adónde vuelve cada ventana si el programa se cierra de golpe.</summary>
    public Dictionary<nint, Rectangle> Vueltas { get; } = [];

    public Pantalla Principal => Monitores[0];

    public VentanaFalsa Abrir(Rectangle marco, Action<VentanaFalsa>? como = null)
    {
        var v = new VentanaFalsa { H = siguiente++, Marco = marco };
        como?.Invoke(v);
        orden.Insert(0, v);
        return v;
    }

    public VentanaFalsa this[nint h] => orden.First(v => v.H == h);

    public void Cerrar(nint h) => orden.RemoveAll(v => v.H == h);

    public void Traer(nint h)
    {
        var v = this[h];
        orden.Remove(v);
        orden.Insert(0, v);
        ActivaAhora = h;
    }

    VentanaFalsa? Buscar(nint h) => orden.FirstOrDefault(v => v.H == h);

    // ---- IVentanas
    public bool Existe(nint h) => Buscar(h) != null;
    public bool Visible(nint h) => Buscar(h)?.Visible == true;
    public bool Minimizada(nint h) => Buscar(h)?.Minimizada == true;
    public bool Maximizada(nint h) => Buscar(h)?.Maximizada == true;
    public bool EnOtroEscritorio(nint h) => Buscar(h)?.Oculta == true;
    public bool AcopladaPorWindows(nint h) => Buscar(h)?.Acoplada == true;
    public bool Gestionable(nint h) => Buscar(h) is { Gestionable: true, Visible: true, Oculta: false };
    public bool SabeFluir(nint h) => Buscar(h)?.Fluye == true;
    public bool EsWindowsTerminal(nint h) => Buscar(h)?.WindowsTerminal == true;
    public bool SiempreEncima(nint h) => Buscar(h)?.SiempreEncima == true;
    public Rectangle Marco(nint h) => Buscar(h)?.Marco ?? Rectangle.Empty;
    public Rectangle Exterior(nint h)
    {
        var m = Marco(h);
        return Rectangle.FromLTRB(m.Left - Borde, m.Top, m.Right + Borde, m.Bottom + Borde);
    }
    public Size Minimo(nint h) => Buscar(h)?.Minimo ?? Size.Empty;
    public IReadOnlyList<nint> Visibles() => [.. orden.Where(v => Gestionable(v.H) && !v.Minimizada).Select(v => v.H)];
    public nint Activa() => ActivaAhora;
    public void Activar(nint h) => Traer(h);

    public void Mover(nint h, Rectangle marco)
    {
        Movimientos.Add((h, marco));
        if (Buscar(h) is { } v)
        {
            v.Marco = new Rectangle(marco.Location, new Size(Math.Max(marco.Width, v.Minimo.Width), Math.Max(marco.Height, v.Minimo.Height)));
        }
    }

    public void Desmaximizar(nint h)
    {
        if (Buscar(h) is { } v)
        {
            v.Maximizada = false;
        }
    }

    // ---- IOrdenVentanas
    public void Fijar(nint h) => Fijadas.Add(h);

    public void PonerDetras(nint h, nint de)
    {
        var v = this[h];
        orden.Remove(v);
        orden.Insert(de == 0 ? 0 : orden.FindIndex(x => x.H == de) + 1, v);
    }

    /// <summary>De la de más arriba a la de más abajo, todas.</summary>
    public IReadOnlyList<nint> Apiladas => [.. orden.Select(v => v.H)];

    public void Desfijar(nint h, nint tras = 0)
    {
        Fijadas.Remove(h);
        Desfijadas.Add((h, tras));
    }

    // ---- IFormas
    public bool Recortar(nint h, Rectangle hueco, int radio)
    {
        if (Buscar(h)?.Cuelga == true)
        {
            return false;
        }

        if (hueco.IsEmpty)
        {
            Recortes.Remove(h);
        }
        else
        {
            Recortes[h] = hueco;
            Radios[h] = radio;
        }

        return true;
    }

    public void MarcarCorte(nint h, nint centro, int separacion)
    {
        if (centro == 0)
        {
            Marcas.Remove(h);
        }
        else
        {
            Marcas[h] = (centro, separacion);
        }
    }

    public void RecordarVuelta(nint h, Rectangle sitio)
    {
        if (sitio.IsEmpty)
        {
            Vueltas.Remove(h);
        }
        else
        {
            Vueltas[h] = sitio;
        }
    }

    public void LimpiarRestos() => Limpiado = true;

    // ---- IPantallas
    public Pantalla De(Rectangle r) =>
        Monitores.MaxBy(m => { var x = Rectangle.Intersect(m.Area, r); return (long)Math.Max(0, x.Width) * Math.Max(0, x.Height); }) ?? Monitores[0];

    public Pantalla? Buscar(string nombre) => Monitores.FirstOrDefault(m => m.Nombre == nombre);
}
