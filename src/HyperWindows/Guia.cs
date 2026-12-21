using HyperWindows.Nucleo.Geometria;
using HyperWindows.Nucleo.Grupos;
using HyperWindows.Nucleo.Plataforma;
using HyperWindows.Plataforma;
using Temporizador = System.Windows.Forms.Timer;

namespace HyperWindows;

/// <summary>Mientras se arrastra una ventana, ilumina el hueco de la estructura en el que va a caer.</summary>
internal sealed class Guia : FormaFlotante, IGuia
{
    const int SalirDelCentro = 100; // cuánto hay que alejarse para que mover la central no sea solo recolocarla

    readonly IConsultaGrupos grupos;
    readonly IVentanas ventanas;
    readonly Distribucion distribucion;
    readonly Temporizador reloj = new() { Interval = 30 };
    nint ventana;
    Rectangle inicio, anterior;
    bool mueve; // la lleva de un lado a otro, no la está estirando
    string clave = "";
    Destino? destino;

    public Guia(IConsultaGrupos grupos, IVentanas ventanas, Distribucion distribucion)
        : base("HyperWindows.Guia", Estilos.NoActiva | Estilos.Herramienta | Estilos.Encima | Estilos.PorCapas | Estilos.Transparente)
    {
        (this.grupos, this.ventanas, this.distribucion) = (grupos, ventanas, distribucion);
        BackColor = SystemColors.Highlight;
        Opacity = 0.35;
        reloj.Tick += (_, _) => Mirar();
    }

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool Activa { get; set; } = true;

    public void Empezar(nint h)
    {
        if (!Activa || !ventanas.Gestionable(h))
        {
            return;
        }

        ventana = h;
        inicio = anterior = Win32.Marco(h);
        mueve = false;
        destino = null;
        reloj.Start();
    }

    /// <summary>Devuelve el hueco elegido al soltar.</summary>
    public Destino? Terminar(nint h)
    {
        if (h != ventana)
        {
            return null;
        }

        Mirar();
        reloj.Stop();
        var d = destino;
        Quitar();
        ventana = 0;
        return d;
    }

    void Quitar()
    {
        destino = null;
        clave = "";
        if (Visible)
        {
            Hide();
        }
    }

    void Mirar()
    {
        if (!Win32.IsWindow(ventana))
        {
            reloj.Stop();
            Quitar();
            return;
        }

        var r = Win32.Marco(ventana);
        mueve |= r.Location != anterior.Location && r.Size == anterior.Size;
        anterior = r;
        if (!mueve)
        {
            return;
        }

        var p = Cursor.Position;
        var pantalla = PantallasWinForms.En(p);
        var g = grupos.Estructura(pantalla, ventana);
        if (!Ofrecer(p, pantalla, g))
        {
            Quitar();
            return;
        }

        Iluminar(p, pantalla, g);
    }

    /// <summary>
    /// Las del grupo se guían solas, y una de fuera también si al grupo le caben más. Con el grupo completo, solo con Mayús,
    /// para no estorbar al moverla por la pantalla.
    /// Con Ctrl no se guía nada, y la central no se guía hasta que se aleja de donde estaba.
    /// </summary>
    bool Ofrecer(Point p, Pantalla pantalla, Estructura g)
    {
        bool mayus = ModifierKeys.HasFlag(Keys.Shift);
        if (ModifierKeys.HasFlag(Keys.Control) || !pantalla.Area.Contains(p) || (!g.DelGrupo && !g.Entra && !mayus))
        {
            return false;
        }

        return !g.EsCentro || mayus || !Rectangle.Inflate(inicio, SalirDelCentro, SalirDelCentro).Contains(p);
    }

    void Iluminar(Point p, Pantalla pantalla, Estructura g)
    {
        Esquina? e = null;
        var hueco = g.Centro;
        if (!g.Centro.Contains(p))
        {
            // El abanico no usa una de las esquinas.
            e = Esquinas.Todas.Where(x => Distribuciones.Puestos(g.Modo)?.Contains(x) ?? true)
                .MinBy(x => Rectangulos.Hasta(p, distribucion.Region(x, pantalla.Area, g.Centro, g.Modo, g.Divisiones)));
            hueco = distribucion.Region(e.Value, pantalla.Area, g.Centro, g.Modo, g.Divisiones);
        }

        destino = new Destino(pantalla, g.Entra ? null : g.Modo, e);
        var nueva = $"{hueco}{g.Centro}{e}";
        if (nueva != clave)
        {
            clave = nueva;
            Dar(hueco, g.Centro, e != null);
        }

        if (!Visible)
        {
            Show();
        }
    }

    void Dar(Rectangle hueco, Rectangle centro, bool esquina)
    {
        Bounds = hueco;
        var forma = new Region(new Rectangle(Point.Empty, hueco.Size));
        if (esquina)
        {
            var c = Rectangle.Inflate(centro, distribucion.Separacion, distribucion.Separacion);
            c.Offset(-hueco.X, -hueco.Y);
            forma.Exclude(c);
        }

        var vieja = Region;
        Region = forma;
        vieja?.Dispose();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            reloj.Dispose();
        }

        base.Dispose(disposing);
    }
}
