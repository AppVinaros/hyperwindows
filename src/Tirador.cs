using System.Drawing.Drawing2D;
namespace HyperWindows;

enum Borde { Izq, Der, Arriba, Abajo }

/// Barra que aparece sobre los bordes de la central para cambiarle el tamaño, como la de la pantalla partida.
class Tirador : Form
{
    const int Alcance = 6, Esquina = 18, Espera = 100;

    readonly Motor motor;
    readonly System.Windows.Forms.Timer reloj = new() { Interval = 40 };
    (nint Centro, Borde Borde)? actual;
    Rectangle inicio;
    Point agarre;
    bool arrastrando;
    long desde;

    public Tirador(Motor m)
    {
        motor = m;
        Text = "HyperWindows.Tirador";
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        AutoScaleMode = AutoScaleMode.None;
        DoubleBuffered = true;
        ResizeRedraw = true;
        BackColor = Color.FromArgb(32, 32, 32);
        reloj.Tick += (_, _) => Vigilar();
        reloj.Start();
    }

    protected override bool ShowWithoutActivation => true;
    protected override CreateParams CreateParams
    {
        get { var c = base.CreateParams; c.ExStyle |= 0x08000000 | 0x80 | 0x8; return c; }
    }

    bool Vertical => actual?.Borde is Borde.Izq or Borde.Der;

    void Vigilar()
    {
        if (arrastrando) return;
        var p = Cursor.Position;
        var cerca = MouseButtons == MouseButtons.None ? Buscar(p) : null;
        if (cerca == null) { actual = null; if (Visible) Hide(); return; }
        if (cerca != actual) { actual = cerca; desde = Environment.TickCount64; if (Visible) Hide(); return; }
        if (Environment.TickCount64 - desde < Espera) return; // solo de paso: no molestar
        Situar(Win32.Marco(cerca.Value.Centro));
        if (!Visible) Show();
    }

    (nint Centro, Borde Borde)? Buscar(Point p)
    {
        foreach (var (centro, modo, grupo) in motor.Grupos())
        {
            if (!Win32.IsWindowVisible(centro) || Win32.IsIconic(centro) || Win32.IsZoomed(centro) || Win32.Oculta(centro)) continue;
            var r = Win32.Marco(centro);
            if (!Rectangle.Inflate(r, Alcance, Alcance).Contains(p)) continue;
            // Las puntas se dejan libres: ahí Windows ya deja estirar en diagonal.
            Borde? b = null;
            if (p.Y > r.Top + Esquina && p.Y < r.Bottom - Esquina)
                b = Math.Abs(p.X - r.Left) <= Alcance ? Borde.Izq : Math.Abs(p.X - r.Right) <= Alcance ? Borde.Der : null;
            if (b == null && modo != Modo.Columnas && p.X > r.Left + Esquina && p.X < r.Right - Esquina)
                b = Math.Abs(p.Y - r.Top) <= Alcance ? Borde.Arriba : Math.Abs(p.Y - r.Bottom) <= Alcance ? Borde.Abajo : null;
            if (b == null) continue;
            // Que no haya otra aplicación por delante.
            var debajo = Win32.RaizEn(p);
            if (debajo == Handle || debajo == centro || grupo.Contains(debajo)) return (centro, b.Value);
        }
        return null;
    }

    void Situar(Rectangle r)
    {
        int g = Math.Max(6, 8 * DeviceDpi / 96);
        Bounds = actual!.Value.Borde switch
        {
            Borde.Izq => new Rectangle(r.Left - g / 2, r.Top + Esquina, g, r.Height - 2 * Esquina),
            Borde.Der => new Rectangle(r.Right - g / 2, r.Top + Esquina, g, r.Height - 2 * Esquina),
            Borde.Arriba => new Rectangle(r.Left + Esquina, r.Top - g / 2, r.Width - 2 * Esquina, g),
            _ => new Rectangle(r.Left + Esquina, r.Bottom - g / 2, r.Width - 2 * Esquina, g),
        };
        Cursor = Vertical ? Cursors.SizeWE : Cursors.SizeNS;
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left || actual == null) return;
        arrastrando = true;
        agarre = Cursor.Position;
        inicio = Win32.Marco(actual.Value.Centro);
        motor.EmpezarEstirar(actual.Value.Centro);
        Invalidate();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (!arrastrando) return;
        var p = Cursor.Position;
        var r = motor.Estirar(actual!.Value.Centro, inicio, actual.Value.Borde, Vertical ? p.X - agarre.X : p.Y - agarre.Y);
        if (!r.IsEmpty) Situar(r);
    }

    protected override void OnMouseUp(MouseEventArgs e) => Terminar();
    protected override void OnMouseCaptureChanged(EventArgs e) { base.OnMouseCaptureChanged(e); if (!Capture) Terminar(); }

    void Terminar()
    {
        if (!arrastrando) return;
        arrastrando = false;
        motor.TerminarEstirar(actual!.Value.Centro);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        int largo = 44 * DeviceDpi / 96, grueso = 4 * DeviceDpi / 96;
        var r = Vertical ? new Rectangle((Width - grueso) / 2, (Height - largo) / 2, grueso, largo) : new Rectangle((Width - largo) / 2, (Height - grueso) / 2, largo, grueso);
        using var b = new SolidBrush(arrastrando ? SystemColors.Highlight : Color.FromArgb(200, 200, 200));
        using var p = new GraphicsPath();
        p.AddRoundedRectangle(r, new Size(grueso, grueso));
        g.FillPath(b, p);
    }
}
