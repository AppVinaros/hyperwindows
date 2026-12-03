using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using static HyperWindows.Distribucion;
using C = System.Windows.Media.Color;
using P = System.Windows.Point;
using R = System.Drawing.Rectangle;
using Brush = System.Windows.Media.Brush;
using Brushes = System.Windows.Media.Brushes;
using Pen = System.Windows.Media.Pen;
using MouseEventArgs = System.Windows.Input.MouseEventArgs;
using Cursors = System.Windows.Input.Cursors;
using FlowDirection = System.Windows.FlowDirection;
namespace HyperWindows;

enum Escena { Llegada, Arrastrar, Formas, Panel, Final }

/// Escritorio en miniatura del tutorial. Hace una demostración y, si se le pone el ratón encima, deja arrastrar las ventanas.
class Escenario : FrameworkElement
{
    const int Ancho = 1920, Alto = 1080, Titulo = 62, Principal = 4;
    static readonly R Area = new(0, 0, Ancho, Alto);
    static readonly string[] Nombres = ["Navegador", "Correo", "Terminal", "Notas", "Trabajo"];

    static SolidColorBrush B(byte r, byte g, byte b, byte a = 255) { var x = new SolidColorBrush(C.FromArgb(a, r, g, b)); x.Freeze(); return x; }
    static readonly Brush Fondo = B(16, 24, 40), Letra = B(16, 24, 40), Renglon = B(16, 24, 40, 70), Iluminado = B(255, 138, 31, 110), Papel = B(38, 48, 68), Trozo = B(112, 128, 152), Naranja = B(255, 138, 31);
    static readonly Brush[] Colores = [B(190, 205, 222), B(172, 196, 214), B(184, 198, 226), B(200, 212, 220), Naranja];
    static readonly Geometry Flecha = Geometry.Parse("M0,0 L0,68 L16,53 L27,78 L39,73 L28,49 L50,49 Z");

    readonly Rect[] donde = new Rect[5];
    readonly int[] hueco = [0, 1, 2, 3, 4]; // hueco de cada ventana; 4 = centro
    Modo modo = Modo.EnL;
    Escena escena;
    CancellationTokenSource? guion;
    TimeSpan antes;
    int cogida = -1, destino = -1, panelPieza = -1;
    bool fuera, panel, pulsado, enMarcha;
    Vector agarre;
    P raton;
    P? puntero; // el de la demostración

    /// El usuario ha movido una ventana por su cuenta.
    public event Action? Probado;

    public Escenario()
    {
        ClipToBounds = true;
        Colocar(true);
        Loaded += (_, _) => { if (!enMarcha) { enMarcha = true; CompositionTarget.Rendering += Cuadro; } };
        Unloaded += (_, _) => { enMarcha = false; CompositionTarget.Rendering -= Cuadro; guion?.Cancel(); };
    }

    static bool Quieto => !SystemParameters.ClientAreaAnimation; // «Efectos de animación» apagados en Windows
    double K => Math.Min(ActualWidth / Ancho, ActualHeight / Alto);

    public Modo Modo { get => modo; set { modo = value; if (Quieto) Colocar(true); } }

    public void Poner(Escena e)
    {
        escena = e;
        for (int i = 0; i < 5; i++) hueco[i] = i;
        Soltar();
        Arrancar();
    }

    void Soltar() { cogida = destino = panelPieza = -1; fuera = panel = pulsado = false; puntero = null; }

    async void Arrancar()
    {
        guion?.Cancel();
        if (Quieto || escena is Escena.Formas or Escena.Final) { if (Quieto) Colocar(true); return; }
        var t = (guion = new()).Token;
        try
        {
            if (escena == Escena.Llegada) { fuera = true; donde[Principal] = Sitio(Principal); }
            await Task.Delay(700, t);
            while (true)
            {
                if (escena == Escena.Llegada) await Llegada(t);
                else if (escena == Escena.Arrastrar) await Arrastre(t);
                else await ConPanel(t);
            }
        }
        catch (OperationCanceledException) { }
    }

    async Task Llegada(CancellationToken t)
    {
        fuera = false;
        await Task.Delay(3200, t);
        fuera = true;
        await Task.Delay(1500, t);
    }

    async Task Arrastre(CancellationToken t)
    {
        foreach (int h in new[] { 1, 4, 3, 4 })
        {
            var r = Sitio(Principal);
            var asa = new P(r.X + 330, r.Y + Titulo / 2);
            puntero ??= new P(Ancho * .5, Alto * .85);
            await Llevar(asa, t);
            Coger(Principal, asa);
            var z = Zona(h);
            await Llevar(h == 4 ? new P(Ancho * .5, Alto * .42) : new P(z.X + z.Width * .55, z.Y + z.Height * .3), t);
            await Task.Delay(450, t);
            Dejar();
            await Task.Delay(1300, t);
        }
    }

    async Task ConPanel(CancellationToken t)
    {
        foreach (int h in new[] { 1, 4 })
        {
            puntero ??= new P(Ancho * .5, Alto * .85);
            await Llevar(Maximizar(Principal), t);
            await Task.Delay(350, t);
            panel = true;
            await Task.Delay(500, t);
            var d = Miniatura(Puesta);
            await Llevar(h == 4 ? new P(d.X + d.Width / 2, d.Y + d.Height / 2) : new P(d.Right - 30, d.Y + 24), t);
            panelPieza = h;
            await Task.Delay(700, t);
            pulsado = true;
            await Task.Delay(160, t);
            panel = pulsado = false;
            panelPieza = -1;
            Cambiar(Principal, h);
            await Task.Delay(1500, t);
        }
    }

    async Task Llevar(P a, CancellationToken t)
    {
        var de = puntero!.Value;
        var reloj = System.Diagnostics.Stopwatch.StartNew();
        const double dura = 750;
        while (reloj.ElapsedMilliseconds < dura)
        {
            double x = reloj.ElapsedMilliseconds / dura, s = x * x * (3 - 2 * x);
            puntero = de + (a - de) * s;
            if (cogida >= 0) Arrastrar(puntero.Value);
            await Task.Delay(12, t);
        }
        puntero = a;
        if (cogida >= 0) Arrastrar(a);
    }

    // ---- geometría
    Rect Zona(int h)
    {
        var c = Centro(Area, CentroHabitual(Area), modo);
        var r = h == 4 ? c : Region((Esquina)h, Area, c, modo);
        return new Rect(r.X, r.Y, r.Width, r.Height);
    }
    Rect Sitio(int v)
    {
        var r = Zona(hueco[v]);
        if (fuera && v == Principal) r.Y = Alto + 60;
        return r;
    }
    void Colocar(bool ya) { for (int i = 0; ya && i < 5; i++) if (i != cogida) donde[i] = Sitio(i); InvalidateVisual(); }
    P Maximizar(int v) { var r = Sitio(v); return new P(r.Right - 92, r.Y + Titulo / 2); }
    Rect Panel()
    {
        var m = Maximizar(Principal);
        return new Rect(Math.Min(m.X - 420, Ancho - 900), m.Y + 46, 860, 220);
    }
    Rect Miniatura(int i) { var p = Panel(); return new Rect(p.X + 30 + i * 276, p.Y + 30, 248, 160); }

    static readonly Modo[] Modos = [Modo.EnL, Modo.Molinete, Modo.Columnas];
    int Puesta => Array.IndexOf(Modos, modo);

    int HuecoEn(P p)
    {
        if (Zona(4).Contains(p)) return 4;
        double Lejos(Rect r) => new Vector(Math.Max(0, Math.Max(r.Left - p.X, p.X - r.Right)), Math.Max(0, Math.Max(r.Top - p.Y, p.Y - r.Bottom))).LengthSquared;
        return Enumerable.Range(0, 4).MinBy(h => Lejos(Zona(h)));
    }
    void Cambiar(int v, int h)
    {
        int otra = Array.IndexOf(hueco, h);
        (hueco[v], hueco[otra]) = (hueco[otra], hueco[v]);
    }
    void Coger(int v, P p) { cogida = v; agarre = p - donde[v].TopLeft; destino = hueco[v]; }
    void Arrastrar(P p) { donde[cogida].Location = p - agarre; destino = HuecoEn(p); }
    void Dejar() { Cambiar(cogida, destino); cogida = destino = -1; if (Quieto) Colocar(true); }

    // ---- ratón de verdad
    P Aqui(MouseEventArgs e) { var p = e.GetPosition(this); return new P(p.X / K, p.Y / K); }
    int Bajo(P p) => Orden().Reverse().FirstOrDefault(v => donde[v].Contains(p) && (hueco[v] == 4 || modo != Modo.EnL || !Mordisco().Contains(p)), -1);

    protected override void OnMouseMove(MouseEventArgs e)
    {
        raton = Aqui(e);
        if (cogida >= 0 && IsMouseCaptured) { Arrastrar(raton); if (Quieto) InvalidateVisual(); }
        else Cursor = escena == Escena.Llegada ? null : Bajo(raton) >= 0 ? Cursors.SizeAll : null;
    }
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        if (escena == Escena.Llegada) return;
        raton = Aqui(e);
        guion?.Cancel(); // a partir de aquí manda el usuario
        Soltar();
        int v = Bajo(raton);
        if (v < 0) return;
        CaptureMouse();
        Coger(v, raton);
    }
    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        if (!IsMouseCaptured) return;
        bool cambia = cogida >= 0 && destino != hueco[cogida];
        if (cogida >= 0) Dejar();
        ReleaseMouseCapture();
        if (cambia) Probado?.Invoke();
    }
    protected override void OnLostMouseCapture(MouseEventArgs e) { cogida = destino = -1; }

    // ---- dibujo
    void Cuadro(object? o, EventArgs e)
    {
        var ahora = ((RenderingEventArgs)e).RenderingTime;
        double dt = Math.Min(.05, (ahora - antes).TotalSeconds);
        if (dt <= 0) return;
        antes = ahora;
        if (Quieto) return;
        double f = 1 - Math.Exp(-dt / .085);
        for (int i = 0; i < 5; i++)
        {
            if (i == cogida) continue;
            Rect a = donde[i], b = Sitio(i);
            donde[i] = new Rect(a.X + (b.X - a.X) * f, a.Y + (b.Y - a.Y) * f, a.Width + (b.Width - a.Width) * f, a.Height + (b.Height - a.Height) * f);
        }
        InvalidateVisual();
    }

    IEnumerable<int> Orden() => Enumerable.Range(0, 5).OrderBy(v => v == cogida ? 2 : hueco[v] == 4 ? 1 : 0);
    Rect Mordisco() { var r = donde[Array.IndexOf(hueco, 4)]; r.Inflate(18, 18); return r; }

    protected override void OnRender(DrawingContext d)
    {
        if (K <= 0) return;
        d.PushClip(new RectangleGeometry(new Rect(RenderSize), 10, 10));
        d.PushTransform(new ScaleTransform(K, K));
        d.DrawRectangle(Fondo, null, new Rect(0, 0, Ancho, Alto));
        bool cortar = modo == Modo.EnL && (cogida < 0 || hueco[cogida] == 4);
        foreach (int v in Orden())
        {
            if (v == cogida && destino >= 0) Hueco(d);
            bool corte = cortar && hueco[v] != 4;
            if (corte) d.PushClip(new CombinedGeometry(GeometryCombineMode.Exclude, new RectangleGeometry(donde[v]), new RectangleGeometry(Mordisco(), 16, 16)));
            Ventana(d, v);
            if (corte) d.Pop();
        }
        if (panel) PintarPanel(d);
        if (puntero is { } p)
        {
            d.PushTransform(new TranslateTransform(p.X, p.Y));
            if (cogida >= 0 || pulsado) d.DrawEllipse(Iluminado, null, new P(4, 4), 44, 44);
            d.DrawGeometry(Brushes.White, new Pen(Letra, 5), Flecha);
            d.Pop();
        }
        d.Pop();
        d.Pop();
    }

    void Hueco(DrawingContext d)
    {
        Geometry g = new RectangleGeometry(Zona(destino), 16, 16);
        if (destino != 4 && modo == Modo.EnL) { var c = Zona(4); c.Inflate(18, 18); g = new CombinedGeometry(GeometryCombineMode.Exclude, g, new RectangleGeometry(c, 16, 16)); }
        d.DrawGeometry(Iluminado, new Pen(Naranja, 5), g);
    }

    void Ventana(DrawingContext d, int v)
    {
        var r = donde[v];
        r.Inflate(-5, -5);
        if (r.Width < 60 || r.Height < 60) return;
        d.DrawRoundedRectangle(Colores[v], null, r, 16, 16);
        var t = new FormattedText(Nombres[v], CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, new Typeface("Segoe UI Semibold"), 34, Letra, VisualTreeHelper.GetDpi(this).PixelsPerDip);
        d.DrawText(t, new P(r.X + 24, r.Y + 8));
        var lapiz = new Pen(Letra, 4);
        double y = r.Y + Titulo / 2 - 5, x = r.Right - 40;
        d.DrawLine(lapiz, new P(x - 9, y - 9), new P(x + 9, y + 9));
        d.DrawLine(lapiz, new P(x - 9, y + 9), new P(x + 9, y - 9));
        if (panel && v == Principal) d.DrawRectangle(Renglon, null, new Rect(x - 74, r.Y, 48, Titulo - 8));
        d.DrawRectangle(null, lapiz, new Rect(x - 59, y - 9, 18, 18));
        d.DrawLine(lapiz, new P(x - 110, y), new P(x - 90, y));
        // Renglones: en L, cada uno empieza y acaba donde le deja la ventana central.
        var h = Mordisco();
        bool rodea = modo == Modo.EnL && hueco[v] != 4 && v != cogida;
        double[] largos = [.92, .78, .86, .6, .9, .72, .4];
        int n = 0;
        for (double f = r.Y + Titulo + 26; f < r.Bottom - 26; f += 42, n++)
        {
            double i = r.X + 26, e = r.Right - 26;
            if (rodea && f + 14 > h.Top && f < h.Bottom)
            {
                if (h.Left > r.Left + 60) e = Math.Min(e, h.Left - 26);
                else if (h.Right < r.Right - 60) i = Math.Max(i, h.Right + 26);
            }
            if (e - i > 40) d.DrawRoundedRectangle(Renglon, null, new Rect(i, f, (e - i) * largos[n % largos.Length], 14), 7, 7);
        }
    }

    void PintarPanel(DrawingContext d)
    {
        d.DrawRoundedRectangle(Papel, new Pen(Trozo, 3), Panel(), 18, 18);
        int i = 0;
        foreach (var m in Modos)
        {
            var z = Miniatura(i);
            var area = new R((int)z.X, (int)z.Y, (int)z.Width, (int)z.Height);
            double k = z.Width / Ancho;
            var grande = new R(0, 0, Ancho, (int)(z.Height / k));
            var c = Centro(grande, CentroHabitual(grande), m);
            Rect Aj(R r, double s) => new(area.X + r.X * k + s, area.Y + r.Y * k + s, r.Width * k - 2 * s, r.Height * k - 2 * s);
            foreach (var e in Enum.GetValues<Esquina>())
                d.DrawRoundedRectangle(i == Puesta && panelPieza == (int)e ? Naranja : Trozo, null, Aj(Region(e, grande, c, m), 3), 5, 5);
            if (m == Modo.EnL) d.DrawRoundedRectangle(Papel, null, Aj(c, -7), 6, 6);
            d.DrawRoundedRectangle(i == Puesta && panelPieza == 4 ? Naranja : Trozo, null, Aj(c, m == Modo.EnL ? 0 : 3), 5, 5);
            i++;
        }
    }
}
