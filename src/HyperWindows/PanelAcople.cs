using System.Drawing.Drawing2D;
using HyperWindows.Nucleo.Geometria;
using HyperWindows.Nucleo.Grupos;
using HyperWindows.Nucleo.Plataforma;
using HyperWindows.Plataforma;
using Microsoft.Win32;
using Temporizador = System.Windows.Forms.Timer;

namespace HyperWindows;

/// <summary>Opciones propias junto al menú de acoplamiento de Windows 11 (ese menú no admite añadidos).</summary>
internal sealed class PanelAcople : FormaFlotante
{
    const int EsperaSinMenu = 800, MargenCierre = 300;

    readonly IAccionesGrupos acciones;
    readonly IConsultaGrupos grupos;
    readonly IVentanas ventanas;
    readonly IPantallas pantallas;
    readonly Temporizador reloj = new() { Interval = 60 };
    nint ventana; // la del botón sobre el que está el ratón
    Rectangle boton;
    long desde, fuera;
    Point ultimo;
    bool bloqueado, zoomInicial, claro;
    (int Casilla, Esquina? Hueco)? encima;

    public PanelAcople(IAccionesGrupos acciones, IConsultaGrupos grupos, IVentanas ventanas, IPantallas pantallas)
        : base("HyperWindows.Panel", Estilos.NoActiva | Estilos.Herramienta | Estilos.Encima)
    {
        (this.acciones, this.grupos, this.ventanas, this.pantallas) = (acciones, grupos, ventanas, pantallas);
        DoubleBuffered = true;
        Cursor = Cursors.Hand;
        reloj.Tick += (_, _) => Vigilar();
    }

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool Activo
    {
        get => reloj.Enabled;
        set
        {
            reloj.Enabled = value;
            if (!value)
            {
                Cerrar();
            }
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Win32.Redondear(Handle);
    }

    void Vigilar()
    {
        var p = Cursor.Position;
        bool quieto = p == ultimo;
        ultimo = p;
        if ((ventana == 0 && quieto) || (Visible && Bounds.Contains(p)))
        {
            fuera = 0;
            return;
        }

        long ahora = Environment.TickCount64;
        nint h = Win32.BotonMaximizar(p, ventanas.Gestionable);
        if (h != 0 && h != ventana)
        {
            Cerrar();
            (ventana, desde, zoomInicial) = (h, ahora, Win32.IsZoomed(h));
            boton = new Rectangle(p.X - 16, p.Y - 10, 32, 24);
        }

        if (ventana != 0)
        {
            Seguir(p, h, ahora);
        }
    }

    void Seguir(Point p, nint h, long ahora)
    {
        // Ha pulsado el botón: ya no quiere el panel hasta que salga y vuelva.
        if (MouseButtons != MouseButtons.None || Win32.IsZoomed(ventana) != zoomInicial)
        {
            bloqueado = true;
            Hide();
        }

        var abierto = Win32.MenuAcople(new Point(boton.X + 16, boton.Y + 10));
        if (h == ventana || (abierto is { } q && q.Contains(p)))
        {
            Encima(abierto, ahora);
            return;
        }

        // Margen para cruzar del botón al panel sin que se cierre.
        if (fuera == 0)
        {
            fuera = ahora;
        }

        if (!Visible || ahora - fuera > MargenCierre)
        {
            Cerrar();
        }
    }

    /// <summary>El ratón sigue en el botón o en el menú de Windows: se abre el panel junto al menú o, si no sale, al rato.</summary>
    void Encima(Rectangle? menu, long ahora)
    {
        fuera = 0;
        if (!Visible && !bloqueado && (menu != null || ahora - desde > EsperaSinMenu))
        {
            Mostrar(menu);
        }
    }

    void Cerrar()
    {
        if (Visible)
        {
            Hide();
        }

        (ventana, fuera, bloqueado, encima) = (0, 0, false, null);
    }

    void Mostrar(Rectangle? menu)
    {
        claro = TemaClaro();
        _ = Handle;
        Location = boton.Location; // primero al monitor correcto, para leer su escala
        int w = E(128), alto = E(362);
        var area = PantallasWinForms.En(boton.Location).Area;
        var (x, y) = menu is { } r ? AlLadoDelMenu(r, w, area) : (Math.Clamp(boton.X + 16 - (w / 2), area.Left, area.Right - w), boton.Bottom);
        y = Math.Max(area.Top, Math.Min(y, area.Bottom - alto));
        Bounds = new Rectangle(x, y, w, alto);
        encima = null;
        Show();
        Invalidate();
    }

    (int X, int Y) AlLadoDelMenu(Rectangle menu, int ancho, Rectangle area)
    {
        int x = menu.Left - E(6) - ancho;
        return (x < area.Left ? menu.Right + E(6) : x, menu.Top);
    }

    static bool TemaClaro()
    {
        using var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
        return k?.GetValue("SystemUsesLightTheme") is 1;
    }

    int E(int v) => v * DeviceDpi / 96;

    Rectangle Casilla(int i)
    {
        int m = E(8), h = (Height - (4 * m)) / 3;
        return new Rectangle(m, m + (i * (h + m)), Width - (2 * m), h);
    }

    Rectangle Dibujo(int i)
    {
        var c = Casilla(i);
        int m = E(7);
        return new Rectangle(c.X + m, c.Y + m, c.Width - (2 * m), c.Height - (2 * m) - E(20));
    }

    /// <summary>Trozo del dibujo bajo el ratón: distribución y hueco (null = centro).</summary>
    (int Casilla, Esquina? Hueco)? Trozo(Point p)
    {
        for (int i = 0; i < DibujoDistribucion.Modos.Count; i++)
        {
            if (Casilla(i).Contains(p))
            {
                return (i, DibujoDistribucion.HuecoEn(p, Dibujo(i), DibujoDistribucion.Modos[i]));
            }
        }

        return null;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        var n = Trozo(e.Location);
        if (n != encima)
        {
            encima = n;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        encima = null;
        Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (Trozo(e.Location) is not { } n || e.Button != MouseButtons.Left)
        {
            return;
        }

        var h = ventana;
        var modo = DibujoDistribucion.Modos[n.Casilla];
        Cerrar();
        if (n.Hueco == null)
        {
            acciones.Elegir(h, modo);
        }
        else
        {
            acciones.ColocarEn(h, pantallas.De(Win32.Marco(h)), modo, n.Hueco);
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var colores = new Colores(claro);
        g.Clear(colores.Fondo);
        using var letra = new Font("Segoe UI", E(12), GraphicsUnit.Pixel);
        var actual = grupos.SitioDe(ventana);
        for (int i = 0; i < DibujoDistribucion.Modos.Count; i++)
        {
            PintarCasilla(g, i, colores, letra, actual);
        }
    }

    void PintarCasilla(Graphics g, int i, Colores colores, Font letra, Sitio? actual)
    {
        var modo = DibujoDistribucion.Modos[i];
        var d = Dibujo(i);
        var centro = DibujoDistribucion.Centro(d, modo);
        bool aqui = encima?.Casilla == i, puesta = actual?.Modo == modo;

        // Como en el menú de Windows: azul el hueco que señalas; a medias, el que ya ocupa.
        Color De(Esquina? h) => aqui && encima!.Value.Hueco == h ? Colores.Acento : puesta && actual!.Value.Esquina == h ? colores.Tenue : colores.Pieza;
        foreach (var z in DibujoDistribucion.Zonas(d, centro, modo))
        {
            Pintar(g, Rectangle.Inflate(z.Zona, -E(1), -E(1)), De(z.Hueco), E(2));
        }

        if (modo == Modo.EnL)
        {
            Pintar(g, Rectangle.Inflate(centro, E(1), E(1)), colores.Fondo, E(3));
        }

        Pintar(g, Rectangle.Inflate(centro, -E(1), -E(1)), De(null), E(2));
        var c = Casilla(i);
        TextRenderer.DrawText(g, Rotulo(modo, aqui, puesta && actual!.Value.Esquina == null), letra, new Rectangle(c.X, d.Bottom + E(3), c.Width, E(20)),
            colores.Texto, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }

    /// <summary>El nombre de la distribución, o el del hueco que señala el ratón («Soltar» si es la central que ya está ahí).</summary>
    string Rotulo(Modo modo, bool aqui, bool esCentral)
    {
        if (!aqui)
        {
            return DibujoDistribucion.Nombre(modo);
        }

        var hueco = encima!.Value.Hueco;
        return hueco == null && esCentral ? "Soltar" : DibujoDistribucion.Nombre(hueco);
    }

    static void Pintar(Graphics g, Rectangle r, Color c, int radio)
    {
        using var b = new SolidBrush(c);
        using var p = new GraphicsPath();
        p.AddRoundedRectangle(r, new Size(radio * 2, radio * 2));
        g.FillPath(b, p);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            reloj.Dispose();
        }

        base.Dispose(disposing);
    }

    /// <summary>Colores del panel según el tema de Windows.</summary>
    readonly record struct Colores(bool Claro)
    {
        public Color Fondo => Claro ? Color.FromArgb(243, 243, 243) : Color.FromArgb(40, 40, 40);

        public Color Pieza => Claro ? Color.FromArgb(205, 205, 205) : Color.FromArgb(88, 88, 88);

        public Color Texto => Claro ? Color.FromArgb(27, 27, 27) : Color.White;

        public static Color Acento => SystemColors.Highlight;

        public Color Tenue => Color.FromArgb((Pieza.R + Acento.R) / 2, (Pieza.G + Acento.G) / 2, (Pieza.B + Acento.B) / 2);
    }
}
