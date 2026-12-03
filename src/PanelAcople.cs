using System.Drawing.Drawing2D;
using Microsoft.Win32;
namespace HyperWindows;

/// Opciones propias junto al menú de acoplamiento de Windows 11 (ese menú no admite añadidos).
class PanelAcople : Form
{
    const int EsperaSinMenu = 800, MargenCierre = 300;
    static readonly Modo[] Modos = [Modo.EnL, Modo.Molinete, Modo.Columnas];

    readonly Motor motor;
    readonly System.Windows.Forms.Timer reloj = new() { Interval = 60 };
    nint ventana;            // la del botón sobre el que está el ratón
    Rectangle boton;
    long desde, fuera;
    Point ultimo;
    bool bloqueado, zoomInicial;
    (int Casilla, Esquina? Hueco)? encima;
    bool claro;

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool Activo { get => reloj.Enabled; set { reloj.Enabled = value; if (!value) Cerrar(); } }

    public PanelAcople(Motor m)
    {
        motor = m;
        Text = "HyperWindows.Panel";
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        AutoScaleMode = AutoScaleMode.None;
        DoubleBuffered = true;
        Cursor = Cursors.Hand;
        reloj.Tick += (_, _) => Vigilar();
    }

    protected override bool ShowWithoutActivation => true;
    protected override CreateParams CreateParams
    {
        get { var c = base.CreateParams; c.ExStyle |= 0x08000000 | 0x80 | 0x8; return c; } // no activa, herramienta, siempre encima
    }
    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Win32.Redondear(Handle); }

    void Vigilar()
    {
        var p = Cursor.Position;
        bool quieto = p == ultimo;
        ultimo = p;
        if (ventana == 0 && quieto) return;
        if (Visible && Bounds.Contains(p)) { fuera = 0; return; }

        long ahora = Environment.TickCount64;
        nint h = Win32.BotonMaximizar(p);
        if (h != 0 && h != ventana)
        {
            Cerrar();
            ventana = h; desde = ahora; zoomInicial = Win32.IsZoomed(h);
            boton = new Rectangle(p.X - 16, p.Y - 10, 32, 24);
        }
        if (ventana == 0) return;
        // Ha pulsado el botón: ya no quiere el panel hasta que salga y vuelva.
        if (MouseButtons != MouseButtons.None || Win32.IsZoomed(ventana) != zoomInicial) { bloqueado = true; Hide(); }

        var abierto = Win32.MenuAcople(new Point(boton.X + 16, boton.Y + 10));
        if (h == ventana || (abierto is { } q && q.Contains(p)))
        {
            fuera = 0;
            if (!Visible && !bloqueado && (abierto != null || ahora - desde > EsperaSinMenu)) Mostrar(abierto);
            return;
        }
        // Margen para cruzar del botón al panel sin que se cierre.
        if (fuera == 0) fuera = ahora;
        if (!Visible || ahora - fuera > MargenCierre) Cerrar();
    }

    void Cerrar() { if (Visible) Hide(); ventana = 0; fuera = 0; bloqueado = false; encima = null; }

    void Mostrar(Rectangle? m)
    {
        using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
            claro = k?.GetValue("SystemUsesLightTheme") is 1;
        _ = Handle;
        var pantalla = Screen.FromPoint(boton.Location);
        Location = boton.Location; // primero al monitor correcto, para leer su escala
        int w = E(128), alto = E(362), hueco = E(6);
        var area = pantalla.WorkingArea;
        int x, y;
        if (m is { } r)
        {
            x = r.Left - hueco - w;
            if (x < area.Left) x = r.Right + hueco;
            y = r.Top;
        }
        else
        {
            x = Math.Clamp(boton.X + 16 - w / 2, area.Left, area.Right - w);
            y = boton.Bottom;
        }
        y = Math.Max(area.Top, Math.Min(y, area.Bottom - alto));
        Bounds = new Rectangle(x, y, w, alto);
        encima = null;
        Show();
        Invalidate();
    }

    int E(int v) => v * DeviceDpi / 96;

    Rectangle Casilla(int i)
    {
        int m = E(8), h = (Height - 4 * m) / 3;
        return new Rectangle(m, m + i * (h + m), Width - 2 * m, h);
    }

    Rectangle Dibujo(int i)
    {
        var c = Casilla(i);
        int m = E(7);
        return new Rectangle(c.X + m, c.Y + m, c.Width - 2 * m, c.Height - 2 * m - E(20));
    }
    static Rectangle CentroDe(Rectangle d, Modo m) =>
        Distribucion.Centro(d, new Rectangle(d.X + d.Width * 3 / 10, d.Y + d.Height * 3 / 10, d.Width * 4 / 10, d.Height * 4 / 10), m);

    /// Trozo del dibujo bajo el ratón: distribución y hueco (null = centro).
    (int Casilla, Esquina? Hueco)? Trozo(Point p)
    {
        for (int i = 0; i < Modos.Length; i++)
        {
            if (!Casilla(i).Contains(p)) continue;
            var d = Dibujo(i);
            if (p.Y >= d.Bottom || CentroDe(d, Modos[i]).Contains(p)) return (i, null); // el rótulo cuenta como el centro
            var t = Trozos(d, CentroDe(d, Modos[i]), Modos[i]);
            return (i, t.MinBy(x => Distribucion.Hasta(p, x.Zona)).Hueco);
        }
        return null;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        var n = Trozo(e.Location);
        if (n != encima) { encima = n; Invalidate(); }
    }
    protected override void OnMouseLeave(EventArgs e) { encima = null; Invalidate(); }
    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (Trozo(e.Location) is not { } n || e.Button != MouseButtons.Left) return;
        var h = ventana;
        Cerrar();
        if (n.Hueco == null) motor.Elegir(h, Modos[n.Casilla]);
        else motor.ColocarEn(h, Screen.FromRectangle(Win32.Marco(h)), Modos[n.Casilla], n.Hueco);
    }

    static string Nombre(Esquina? e) => e switch
    {
        null => "Centro", Esquina.ArribaIzq => "Arriba izq.", Esquina.ArribaDer => "Arriba der.", Esquina.AbajoDer => "Abajo der.", _ => "Abajo izq.",
    };

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var fondo = claro ? Color.FromArgb(243, 243, 243) : Color.FromArgb(40, 40, 40);
        var pieza = claro ? Color.FromArgb(205, 205, 205) : Color.FromArgb(88, 88, 88);
        var texto = claro ? Color.FromArgb(27, 27, 27) : Color.White;
        var acento = SystemColors.Highlight;
        var tenue = Color.FromArgb((pieza.R + acento.R) / 2, (pieza.G + acento.G) / 2, (pieza.B + acento.B) / 2);
        g.Clear(fondo);
        using var letra = new Font("Segoe UI", E(12), GraphicsUnit.Pixel);
        var actual = motor.SitioDe(ventana);

        for (int i = 0; i < Modos.Length; i++)
        {
            var d = Dibujo(i);
            var centro = CentroDe(d, Modos[i]);
            bool aqui = encima?.Casilla == i, puesta = actual?.Modo == Modos[i];
            // Como en el menú de Windows: azul el hueco que señalas; a medias, el que ya ocupa.
            Color De(Esquina? h) => aqui && encima!.Value.Hueco == h ? acento : puesta && actual!.Value.Esquina == h ? tenue : pieza;
            foreach (var (zona, hueco) in Trozos(d, centro, Modos[i])) Pintar(g, Rectangle.Inflate(zona, -E(1), -E(1)), De(hueco), E(2));
            if (Modos[i] == Modo.EnL) Pintar(g, Rectangle.Inflate(centro, E(1), E(1)), fondo, E(3));
            Pintar(g, Rectangle.Inflate(centro, -E(1), -E(1)), De(null), E(2));
            string rotulo = !aqui ? (Modos[i] == Modo.EnL ? "En L" : Modos[i].ToString())
                : encima!.Value.Hueco == null && puesta && actual!.Value.Esquina == null ? "Soltar" : Nombre(encima.Value.Hueco);
            var c = Casilla(i);
            TextRenderer.DrawText(g, rotulo, letra, new Rectangle(c.X, d.Bottom + E(3), c.Width, E(20)), texto, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }

    static (Rectangle Zona, Esquina? Hueco)[] Trozos(Rectangle a, Rectangle c, Modo m)
    {
        int medio = a.Top + a.Height / 2;
        return m switch
        {
            Modo.EnL => [.. Enum.GetValues<Esquina>().Select(e => (Distribucion.Cuadrante(e, a), (Esquina?)e))],
            Modo.Columnas =>
            [
                (Rectangle.FromLTRB(a.Left, a.Top, c.Left, medio), Esquina.ArribaIzq), (Rectangle.FromLTRB(a.Left, medio, c.Left, a.Bottom), Esquina.AbajoIzq),
                (Rectangle.FromLTRB(c.Right, a.Top, a.Right, medio), Esquina.ArribaDer), (Rectangle.FromLTRB(c.Right, medio, a.Right, a.Bottom), Esquina.AbajoDer),
            ],
            _ =>
            [
                (Rectangle.FromLTRB(a.Left, a.Top, c.Right, c.Top), Esquina.ArribaIzq), (Rectangle.FromLTRB(c.Right, a.Top, a.Right, c.Bottom), Esquina.ArribaDer),
                (Rectangle.FromLTRB(c.Left, c.Bottom, a.Right, a.Bottom), Esquina.AbajoDer), (Rectangle.FromLTRB(a.Left, c.Top, c.Left, a.Bottom), Esquina.AbajoIzq),
            ],
        };
    }

    static void Pintar(Graphics g, Rectangle r, Color c, int radio)
    {
        using var b = new SolidBrush(c);
        using var p = new GraphicsPath();
        p.AddRoundedRectangle(r, new Size(radio * 2, radio * 2));
        g.FillPath(b, p);
    }
}
