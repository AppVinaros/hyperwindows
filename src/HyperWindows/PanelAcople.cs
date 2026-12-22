using System.Drawing.Drawing2D;
using HyperWindows.Nucleo.Geometria;
using HyperWindows.Nucleo.Grupos;
using HyperWindows.Nucleo.Plataforma;
using HyperWindows.Plataforma;
using Microsoft.Win32;
using Temporizador = System.Windows.Forms.Timer;

namespace HyperWindows;

/// <summary>
/// Opciones propias junto a los menús de acoplamiento de Windows 11, que no admiten añadidos: el del botón de maximizar y la barra que
/// sale arriba al arrastrar una ventana.
/// </summary>
internal sealed class PanelAcople : FormaFlotante
{
    const int EsperaSinMenu = 800, MargenCierre = 300;

    readonly IAccionesGrupos acciones;
    readonly IConsultaGrupos grupos;
    readonly IVentanas ventanas;
    readonly IPantallas pantallas;
    readonly Temporizador reloj = new() { Interval = 60 };
    readonly Temporizador entrada = new() { Interval = 15 };
    long entradaDesde;
    int entradaY;
    nint arrastrada; // la que se lleva a la parte de arriba de la pantalla
    nint ventana; // la del botón sobre el que está el ratón
    Rectangle boton;
    long desde, fuera;
    Point ultimo;
    bool enFila; // una casilla al lado de otra, bajo la barra de Windows; si no, una bajo otra
    bool bloqueado, zoomInicial, claro;
    (int Casilla, Esquina? Hueco)? encima;
    Sitio? actual; // el sitio de la ventana al abrir el panel
    IReadOnlyList<Modo> modos = Distribuciones.Completas; // las que encajan con las ventanas de su grupo

    public PanelAcople(IAccionesGrupos acciones, IConsultaGrupos grupos, IVentanas ventanas, IPantallas pantallas)
        : base("HyperWindows.Panel", Estilos.NoActiva | Estilos.Herramienta | Estilos.Encima)
    {
        (this.acciones, this.grupos, this.ventanas, this.pantallas) = (acciones, grupos, ventanas, pantallas);
        DoubleBuffered = true;
        Cursor = Cursors.Hand;
        reloj.Tick += (_, _) => Vigilar();
        entrada.Tick += (_, _) => Entrar();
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
        if (arrastrada != 0)
        {
            return; // lo lleva la guía
        }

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
            entrada.Stop();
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
        entrada.Stop();
        if (Visible)
        {
            Hide();
        }

        (ventana, fuera, bloqueado, encima) = (0, 0, false, null);
    }

    void Mostrar(Rectangle? menu)
    {
        Preparar(ventana, boton.Location);
        enFila = false;
        int w = E(128), alto = E(Margen) + (modos.Count * E(AltoCasilla + Margen));
        var area = PantallasWinForms.En(boton.Location).Area;
        var (x, y) = menu is { } r ? AlLadoDelMenu(r, w, area) : (Math.Clamp(boton.X + 16 - (w / 2), area.Left, area.Right - w), boton.Bottom);
        y = Math.Max(area.Top, Math.Min(y, area.Bottom - alto));
        Bounds = new Rectangle(x, y, w, alto);
        Aparecer(y);
        Invalidate();
    }

    void Preparar(nint h, Point donde)
    {
        claro = TemaClaro();
        _ = Handle;
        Location = donde; // primero al monitor correcto, para leer su escala
        actual = grupos.SitioDe(h);
        modos = Distribuciones.Para(actual?.Vecinas ?? Sesion.EsquinasLlenas);
        encima = null;
    }

    // ---- al arrastrar una ventana a la parte de arriba

    const int EsperaArriba = 200, FranjaArriba = 24, MedioAncho = 420; // la zona en la que Windows abre su barra

    // Medido en Windows 11: sus dibujos miden 98 x 64, van a 12 y la barra acaba hacia los 115. Su ventana no sirve de guía: es transparente
    // y ocupa todo el ancho de la pantalla y 360 de alto.
    const int BajoLaBarra = 124, AnchoDibujo = 98, AltoDibujo = 64, EntreDibujos = 12, MargenFila = 14;

    /// <summary>
    /// El usuario lleva la ventana por <paramref name="p"/>. Arriba, en el centro, sale el panel bajo la barra de Windows. Mientras se arrastra
    /// el ratón es de la otra aplicación: aquí no llegan sus mensajes, así que se mira dónde está.
    /// </summary>
    /// <returns>Lo que se elegiría al soltar ahí, o null.</returns>
    public Destino? Arrastrar(nint h, Point p, Pantalla pantalla)
    {
        if (!Activo)
        {
            return null;
        }

        if (arrastrada == 0)
        {
            Cerrar();
            arrastrada = h;
        }

        if (!Visible)
        {
            Asomar(p, pantalla.Area);
            return null;
        }

        SeguirArriba(p, pantalla.Area);
        return encima is { } n ? new Destino(pantalla, modos[n.Casilla], n.Hueco) : null;
    }

    /// <summary>Se abre cuando el ratón lleva un momento arriba: a la vez que la barra de Windows.</summary>
    void Asomar(Point p, Rectangle area)
    {
        long ahora = Environment.TickCount64;
        if (!EnLaFranja(p, area))
        {
            desde = 0;
        }
        else if (desde == 0)
        {
            desde = ahora;
        }
        else if (ahora - desde >= EsperaArriba)
        {
            MostrarArriba(p, area);
        }
    }

    void SeguirArriba(Point p, Rectangle area)
    {
        long ahora = Environment.TickCount64;
        if (Cerca(p, area))
        {
            fuera = 0;
        }
        else if (fuera == 0)
        {
            fuera = ahora;
        }
        else if (ahora - fuera > MargenCierre)
        {
            Ocultar();
            return;
        }

        Senalar(Bounds.Contains(p) ? Trozo(PointToClient(p)) : null);
    }

    /// <summary>La ha soltado.</summary>
    public void TerminarArrastre()
    {
        if (arrastrada != 0)
        {
            Ocultar();
            arrastrada = 0;
        }
    }

    void Ocultar()
    {
        Cerrar();
        desde = 0;
    }

    bool EnLaFranja(Point p, Rectangle area) =>
        area.Contains(p) && p.Y < area.Top + E(FranjaArriba) && Math.Abs(p.X - Rectangulos.Medio(area).X) <= E(MedioAncho);

    /// <summary>En el panel o de camino a él, cruzando la barra de Windows.</summary>
    bool Cerca(Point p, Rectangle area)
    {
        int medio = Math.Max(Width / 2, E(MedioAncho)), x = Rectangulos.Medio(area).X;
        return Rectangle.FromLTRB(x - medio, area.Top, x + medio, Bottom + E(Margen)).Contains(p);
    }

    void MostrarArriba(Point p, Rectangle area)
    {
        Preparar(arrastrada, p);
        enFila = true;
        int w = (2 * E(MargenFila)) - E(EntreDibujos) + (modos.Count * E(AnchoDibujo + EntreDibujos)), alto = E(AltoDibujo) + (2 * E(MargenFila));
        int y = area.Top + E(BajoLaBarra);
        Bounds = new Rectangle(Rectangulos.Medio(area).X - (w / 2), y, w, alto);
        Aparecer(y);
        Invalidate();
    }

    void Senalar((int Casilla, Esquina? Hueco)? n)
    {
        if (n != encima)
        {
            encima = n;
            Invalidate();
        }
    }

    /// <summary>Como el menú de diseños de Windows: aparece fundiéndose y subiendo un poco. Sin animaciones en Windows, de golpe.</summary>
    void Aparecer(int y)
    {
        if (!System.Windows.SystemParameters.ClientAreaAnimation)
        {
            Opacity = 1;
            Show();
            return;
        }

        (entradaY, entradaDesde) = (y, Environment.TickCount64);
        Opacity = 0;
        Top = y + E(Subida);
        Show();
        entrada.Start();
    }

    const int DuracionEntrada = 160, Subida = 10;

    void Entrar()
    {
        double t = Math.Min(1, (Environment.TickCount64 - entradaDesde) / (double)DuracionEntrada);
        double s = 1 - Math.Pow(1 - t, 3); // frena al final
        Opacity = s;
        Top = entradaY + (int)Math.Round(E(Subida) * (1 - s));
        if (t >= 1)
        {
            entrada.Stop();
        }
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

    // Sin rótulos: la propia forma dice qué distribución es.
    const int Margen = 8, AltoCasilla = 70;

    Rectangle Casilla(int i)
    {
        int m = E(Margen);
        if (enFila)
        {
            int paso = E(AnchoDibujo + EntreDibujos);
            return new Rectangle(E(MargenFila) - (E(EntreDibujos) / 2) + (i * paso), 0, paso, Height); // sin huecos muertos entre una y otra
        }

        int h = (Height - ((modos.Count + 1) * m)) / modos.Count;
        return new Rectangle(m, m + (i * (h + m)), Width - (2 * m), h);
    }

    Rectangle Dibujo(int i)
    {
        var c = Casilla(i);
        if (enFila)
        {
            return new Rectangle(c.X + (E(EntreDibujos) / 2), E(MargenFila), E(AnchoDibujo), E(AltoDibujo));
        }

        int m = E(7);
        return new Rectangle(c.X + m, c.Y + m, c.Width - (2 * m), c.Height - (2 * m));
    }

    /// <summary>Trozo del dibujo bajo el ratón: distribución y hueco (null = centro).</summary>
    (int Casilla, Esquina? Hueco)? Trozo(Point p)
    {
        for (int i = 0; i < modos.Count; i++)
        {
            if (Casilla(i).Contains(p))
            {
                return (i, DibujoDistribucion.HuecoEn(p, Dibujo(i), modos[i], actual?.Ocupadas));
            }
        }

        return null;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (arrastrada == 0)
        {
            Senalar(Trozo(e.Location));
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        if (arrastrada == 0)
        {
            Senalar(null);
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (arrastrada != 0 || Trozo(e.Location) is not { } n || e.Button != MouseButtons.Left)
        {
            return;
        }

        var h = ventana;
        var modo = modos[n.Casilla];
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
        for (int i = 0; i < modos.Count; i++)
        {
            PintarCasilla(g, i, colores);
        }
    }

    void PintarCasilla(Graphics g, int i, Colores colores)
    {
        var modo = modos[i];
        var d = Dibujo(i);
        var grupo = actual?.Ocupadas;
        var centro = DibujoDistribucion.Centro(d, modo, grupo);
        bool aqui = encima?.Casilla == i, puesta = actual?.Modo == modo;

        // Como en el menú de Windows: azul el hueco que señalas; a medias, el que ya ocupa.
        Color De(Esquina? h) => aqui && encima!.Value.Hueco == h ? Colores.Acento : puesta && actual!.Value.Esquina == h ? colores.Tenue : colores.Pieza;
        foreach (var z in DibujoDistribucion.Zonas(d, centro, modo, grupo))
        {
            Pintar(g, Rectangle.Inflate(z.Zona, -E(1), -E(1)), De(z.Hueco), E(2));
        }

        if (Distribuciones.Recorta(modo))
        {
            Pintar(g, Rectangle.Inflate(centro, E(1), E(1)), colores.Fondo, E(3)); // el hueco que corta a las demás
        }

        Pintar(g, Rectangle.Inflate(centro, -E(1), -E(1)), De(null), E(2));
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
            entrada.Dispose();
        }

        base.Dispose(disposing);
    }

    /// <summary>Colores del panel según el tema de Windows.</summary>
    readonly record struct Colores(bool Claro)
    {
        public Color Fondo => Claro ? Color.FromArgb(243, 243, 243) : Color.FromArgb(40, 40, 40);

        public Color Pieza => Claro ? Color.FromArgb(205, 205, 205) : Color.FromArgb(88, 88, 88);

        public static Color Acento => SystemColors.Highlight;

        public Color Tenue => Color.FromArgb((Pieza.R + Acento.R) / 2, (Pieza.G + Acento.G) / 2, (Pieza.B + Acento.B) / 2);
    }
}
