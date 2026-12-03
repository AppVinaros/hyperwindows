using System.Drawing.Drawing2D;
namespace HyperWindows;

/// Plancha justo debajo de la central: rellena las separaciones del grupo y dibuja el contorno en L de cada ventana.
class Fondo : Form
{
    const int Radio = 8;
    /// Color del contorno; transparente = sin contorno.
    public static Color Linea = Color.FromArgb(125, 125, 125);

    List<Point[]> contornos = [];
    string clave = "";

    public Fondo()
    {
        Text = "HyperWindows.Fondo";
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        AutoScaleMode = AutoScaleMode.None;
        DoubleBuffered = true;
        BackColor = Color.FromArgb(32, 32, 32);
    }
    protected override bool ShowWithoutActivation => true;
    protected override CreateParams CreateParams
    {
        get { var c = base.CreateParams; c.ExStyle |= 0x08000000 | 0x80; return c; } // no activa, sin botón en la barra de tareas
    }

    public void Seguir(nint centro, List<Rectangle> vecinas, int sep, Rectangle area, bool entero)
    {
        if (!Win32.IsWindowVisible(centro) || Win32.IsIconic(centro) || Win32.IsZoomed(centro) || Win32.Oculta(centro)) { Hide(); return; }
        var hueco = Rectangle.Inflate(Win32.Marco(centro), sep, sep);
        var nueva = area + "" + entero + Linea + hueco + string.Concat(vecinas);
        if (nueva != clave)
        {
            clave = nueva;
            if (Bounds != area) Bounds = area;
            Rectangle Local(Rectangle r) { r.Offset(-area.X, -area.Y); return r; }
            hueco = Local(hueco);
            contornos = vecinas.Select(v => EnL(Local(v), hueco)).ToList();

            // Cubre el hueco y las separaciones, y deja libre el interior de cada L.
            // Con las cuatro esquinas ocupadas cubre también el trozo de L que no usa una aplicación encogida.
            var forma = new Region(entero ? new Rectangle(Point.Empty, area.Size) : hueco);
            foreach (var v in vecinas) forma.Union(Rectangle.Inflate(Local(v), sep, sep));
            forma.Intersect(new Rectangle(Point.Empty, area.Size));
            foreach (var c in contornos) { using var p = Redondear(c, 1); forma.Exclude(p); }
            var vieja = Region;
            Region = forma;
            vieja?.Dispose();
            Invalidate();
        }
        if (!Visible) Show();
        Win32.PonerDebajo(Handle, centro);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        if (Linea.A == 0) return;
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var lapiz = new Pen(Linea, 2);
        foreach (var c in contornos) { using var p = Redondear(c, 0); e.Graphics.DrawPath(lapiz, p); }
    }

    /// Vértices, en el sentido de las agujas del reloj, de la ventana menos el hueco.
    static Point[] EnL(Rectangle r, Rectangle hueco)
    {
        var h = Rectangle.Intersect(r, hueco);
        int i = r.Left, t = r.Top, d = r.Right, b = r.Bottom;
        bool izq = h.Left == i, arr = h.Top == t, der = h.Right == d, aba = h.Bottom == b;
        Point[] Caja(int x1, int y1, int x2, int y2) => [new(x1, y1), new(x2, y1), new(x2, y2), new(x1, y2)];
        if (h.Width <= 0 || h.Height <= 0) return Caja(i, t, d, b);
        // El hueco se lleva un lado entero: sigue siendo un rectángulo, más pequeño.
        if (arr && aba && der) return Caja(i, t, h.Left, b);
        if (arr && aba && izq) return Caja(h.Right, t, d, b);
        if (izq && der && aba) return Caja(i, t, d, h.Top);
        if (izq && der && arr) return Caja(i, h.Bottom, d, b);
        if (der && aba) return [new(i, t), new(d, t), new(d, h.Top), new(h.Left, h.Top), new(h.Left, b), new(i, b)];
        if (izq && aba) return [new(i, t), new(d, t), new(d, b), new(h.Right, b), new(h.Right, h.Top), new(i, h.Top)];
        if (izq && arr) return [new(h.Right, t), new(d, t), new(d, b), new(i, b), new(i, h.Bottom), new(h.Right, h.Bottom)];
        if (der && arr) return [new(i, t), new(h.Left, t), new(h.Left, h.Bottom), new(d, h.Bottom), new(d, b), new(i, b)];
        // Mordisco en mitad de un lado (varias ventanas en la misma esquina): en forma de C.
        if (aba) return [new(i, t), new(d, t), new(d, b), new(h.Right, b), new(h.Right, h.Top), new(h.Left, h.Top), new(h.Left, b), new(i, b)];
        if (arr) return [new(i, t), new(h.Left, t), new(h.Left, h.Bottom), new(h.Right, h.Bottom), new(h.Right, t), new(d, t), new(d, b), new(i, b)];
        if (der) return [new(i, t), new(d, t), new(d, h.Top), new(h.Left, h.Top), new(h.Left, h.Bottom), new(d, h.Bottom), new(d, b), new(i, b)];
        if (izq) return [new(i, t), new(d, t), new(d, b), new(i, b), new(i, h.Bottom), new(h.Right, h.Bottom), new(h.Right, h.Top), new(i, h.Top)];
        return Caja(i, t, d, b);
    }

    /// Contorno con las esquinas redondeadas, metido «dentro» píxeles hacia el interior.
    static GraphicsPath Redondear(Point[] v, int dentro)
    {
        int n = v.Length;
        var q = new PointF[n];
        for (int k = 0; k < n; k++)
        {
            Point a = v[(k + n - 1) % n], p = v[k], s = v[(k + 1) % n];
            // En sentido horario, el interior queda a la derecha de cada lado: normal (-dy, dx).
            int nx = -Math.Sign(p.Y - a.Y) - Math.Sign(s.Y - p.Y), ny = Math.Sign(p.X - a.X) + Math.Sign(s.X - p.X);
            q[k] = new PointF(p.X + nx * dentro, p.Y + ny * dentro);
        }
        var g = new GraphicsPath();
        for (int k = 0; k < n; k++)
        {
            PointF a = q[(k + n - 1) % n], p = q[k], s = q[(k + 1) % n];
            PointF e = Hacia(p, a, Radio), f = Hacia(p, s, Radio);
            g.AddBezier(e, Mezcla(e, p), Mezcla(f, p), f);
        }
        g.CloseFigure();
        return g;
    }
    static PointF Hacia(PointF p, PointF o, float r)
    {
        float dx = o.X - p.X, dy = o.Y - p.Y, l = Math.Max(1, Math.Abs(dx) + Math.Abs(dy));
        r = Math.Min(r, l / 2);
        return new PointF(p.X + dx / l * r, p.Y + dy / l * r);
    }
    static PointF Mezcla(PointF a, PointF p) => new(a.X + (p.X - a.X) * .5523f, a.Y + (p.Y - a.Y) * .5523f);
}
