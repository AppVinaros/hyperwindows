using HyperWindows.Nucleo.Geometria;
using HyperWindows.Nucleo.Grupos;
using HyperWindows.Nucleo.Plataforma;
using HyperWindows.Plataforma;
using Temporizador = System.Windows.Forms.Timer;

namespace HyperWindows;

/// <summary>
/// Mientras se arrastra una ventana con Mayús, ilumina el hueco de la estructura en el que va a caer. Sin Mayús, arrastrar es cosa de
/// Windows, salvo que se suelte en el panel que sale arriba.
/// </summary>
internal sealed class Guia : FormaFlotante, IGuia
{
    readonly IConsultaGrupos grupos;
    readonly IVentanas ventanas;
    readonly Distribucion distribucion;
    readonly PanelAcople panel;
    readonly Temporizador reloj = new() { Interval = 30 };
    nint ventana;
    Rectangle anterior;
    bool mueve; // la lleva de un lado a otro, no la está estirando
    string clave = "";
    Destino? destino;

    public Guia(IConsultaGrupos grupos, IVentanas ventanas, Distribucion distribucion, PanelAcople panel)
        : base("HyperWindows.Guia", Estilos.NoActiva | Estilos.Herramienta | Estilos.Encima | Estilos.PorCapas | Estilos.Transparente)
    {
        (this.grupos, this.ventanas, this.distribucion, this.panel) = (grupos, ventanas, distribucion, panel);
        BackColor = SystemColors.Highlight;
        Opacity = 0.35;
        reloj.Tick += (_, _) => Mirar();
    }

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool Activa { get; set; } = true;

    public void Empezar(nint h)
    {
        if ((!Activa && !panel.Activo) || !ventanas.Gestionable(h))
        {
            return;
        }

        ventana = h;
        anterior = Win32.Marco(h);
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
        panel.TerminarArrastre();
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
            panel.TerminarArrastre();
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
        if (panel.Arrastrar(ventana, p, pantalla) is { } elegido)
        {
            Quitar();
            destino = elegido;
        }
        else if (Activa && ModifierKeys.HasFlag(Keys.Shift) && pantalla.Area.Contains(p))
        {
            Iluminar(p, pantalla, grupos.Estructura(pantalla, ventana));
        }
        else
        {
            Quitar();
        }
    }

    /// <summary>Con Ctrl, además de Mayús, sustituye a la que haya en vez de compartir la esquina con ella.</summary>
    void Iluminar(Point p, Pantalla pantalla, Estructura g)
    {
        Esquina? e = null;
        bool ctrl = ModifierKeys.HasFlag(Keys.Control), sustituye = g.Completo && ctrl;
        if (!ctrl && g.LibreEn(p) is { } libre)
        {
            destino = new Destino(pantalla, null, null, Hueco: libre);
            Ensenar(libre, g.Centro, false);
            return;
        }

        var hueco = g.Centro;
        if (!g.Centro.Contains(p))
        {
            // El abanico no usa una de las esquinas.
            e = Esquinas.Todas.Where(x => Distribuciones.Puestos(g.Modo)?.Contains(x) ?? true)
                .MinBy(x => Rectangulos.Hasta(p, distribucion.Region(x, pantalla.Area, g.Centro, g.Modo, g.Divisiones)));
            hueco = distribucion.Region(e.Value, pantalla.Area, g.Centro, g.Modo, g.Divisiones);
            hueco = sustituye ? hueco : g.Parte(e.Value, hueco, distribucion.Separacion);
        }

        destino = new Destino(pantalla, g.Entra ? null : g.Modo, e, sustituye);
        Ensenar(hueco, g.Centro, e != null);
    }

    void Ensenar(Rectangle hueco, Rectangle centro, bool esquina)
    {
        var nueva = $"{hueco}{centro}{esquina}";
        if (nueva != clave)
        {
            clave = nueva;
            Dar(hueco, centro, esquina);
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
