using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using HyperWindows.Nucleo.Geometria;
using static HyperWindows.Nucleo.Geometria.Rectangulos;
using Brush = System.Windows.Media.Brush;
using Brushes = System.Windows.Media.Brushes;
using C = System.Windows.Media.Color;
using Cursors = System.Windows.Input.Cursors;
using FlowDirection = System.Windows.FlowDirection;
using MouseEventArgs = System.Windows.Input.MouseEventArgs;
using P = System.Windows.Point;
using Pen = System.Windows.Media.Pen;
using R = System.Drawing.Rectangle;
namespace HyperWindows;

internal enum Escena { Llegada, Arrastrar, Anadir, Formas, Panel, Final }

/// Escritorio en miniatura del tutorial. Hace una demostración y, si se le pone el ratón encima, deja arrastrar las ventanas.
internal sealed class Escenario : FrameworkElement, IDisposable
{
    const int Ancho = 1920, Alto = 1080, Titulo = 62, Principal = 4, Nueva = 3;
    static readonly R Area = new(0, 0, Ancho, Alto);
    static readonly Distribucion Geometria = new();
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
    bool fuera, panel, pulsado, enMarcha, saltando, aMano;
    int suelta = -1;     // ventana que aún no está en el grupo
    Rect libre;          // y dónde está
    Vector agarre;
    P raton;
    P? puntero; // el de la demostración

    /// El usuario ha movido una ventana por su cuenta.
    public event Action? Probado;
    /// Empieza un paso; -1 cuando manda el usuario.
    public event Action<int>? PasoCambiado;

    public Escenario()
    {
        ClipToBounds = true;
        Colocar(true);
        // Solo se mueve mientras se ve: en los ajustes puede estar en una sección escondida.
        IsVisibleChanged += (_, _) =>
        {
            if (IsVisible == enMarcha) return;
            enMarcha = IsVisible;
            if (enMarcha) { CompositionTarget.Rendering += Cuadro; VerEntero(); }
            else { CompositionTarget.Rendering -= Cuadro; guion?.Cancel(); }
        };
    }

    static bool Quieto => !SystemParameters.ClientAreaAnimation; // «Efectos de animación» apagados en Windows
    double K => Math.Min(ActualWidth / Ancho, ActualHeight / Alto);

    public Modo Modo { get => modo; set { modo = value; if (Quieto) Colocar(true); } }

    public void Poner(Escena e)
    {
        escena = e;
        Reiniciar();
        if (IsVisible) VerEntero();
    }

    /// <summary>Lo que se hace en cada paso, para rotularlo. Las escenas sin pasos no se pueden ver por partes.</summary>
    public static string[] Pasos(Escena e) => e switch
    {
        Escena.Arrastrar => ["Coge la ventana y mantén Mayús", "Llévala a otro hueco: se ilumina", "Suelta: las dos se cambian el sitio"],
        Escena.Anadir => ["Coge la ventana y mantén Mayús", "Llévala a un hueco: se ilumina", "Suelta: entra y el grupo crece"],
        Escena.Panel => ["Deja el ratón en el botón de maximizar", "Señala un hueco en el dibujo", "Pulsa y se coloca"],
        _ => [],
    };
    Func<CancellationToken, Task>[] Guion() => escena switch
    {
        Escena.Arrastrar => [t => IrACoger(Principal, t), t => IrAHueco(1, t), SoltarAhi],
        Escena.Anadir => [t => IrACoger(Nueva, t), t => IrAHueco(hueco[Nueva], t), SoltarAhi],
        Escena.Panel => [AbrirPanel, t => SenalarPieza(1, t), PulsarPieza],
        _ => [],
    };

    void Soltar() { cogida = destino = panelPieza = -1; fuera = panel = pulsado = aMano = false; puntero = null; }
    void Reiniciar()
    {
        Soltar();
        for (int i = 0; i < 5; i++) hueco[i] = i;
        suelta = escena == Escena.Anadir ? Nueva : -1;
        libre = new Rect(1060, 150, 720, 440);
        if (Quieto) Colocar(true);
    }

    /// <summary>Toda la demostración, una y otra vez.</summary>
    public void VerEntero() => Empezar(async t =>
    {
        if (escena == Escena.Llegada && !Quieto) { fuera = true; donde[Principal] = Sitio(Principal); }
        await Espera(700, t);
        while (!Quieto && escena == Escena.Llegada) await Llegada(t);
        var g = Guion();
        do await Repetir(g, t); while (!Quieto && g.Length > 0);
    });

    /// Una vuelta entera al guion, con una pausa tras cada paso.
    async Task Repetir(Func<CancellationToken, Task>[] g, CancellationToken t)
    {
        for (int i = 0; i < g.Length; i++)
        {
            PasoCambiado?.Invoke(i);
            await g[i](t);
            await Espera(i == g.Length - 1 ? 1800 : 600, t);
        }
        if (!Quieto) Reiniciar();
    }

    /// <summary>Un solo paso: se coloca todo como estaría al llegar a él, se hace y se queda ahí.</summary>
    public void VerPaso(int n) => Empezar(async t =>
    {
        var g = Guion();
        saltando = true;
        for (int i = 0; i < n; i++) await g[i](t);
        Colocar(true);
        saltando = false;
        PasoCambiado?.Invoke(n);
        await Espera(300, t);
        await g[n](t);
    });

    async void Empezar(Func<CancellationToken, Task> f)
    {
        guion?.Cancel();
        saltando = false;
        Reiniciar();
        var t = (guion = new()).Token;
        try { await f(t); if (Quieto) Colocar(true); }
        catch (OperationCanceledException) { /* otra escena ha empezado: esta se abandona */ }
    }

    Task Espera(int ms, CancellationToken t) => saltando || Quieto ? Task.CompletedTask : Task.Delay(ms, t);

    async Task Llegada(CancellationToken t)
    {
        fuera = false;
        await Task.Delay(3200, t);
        fuera = true;
        await Task.Delay(1500, t);
    }

    async Task IrACoger(int v, CancellationToken t)
    {
        var r = Sitio(v);
        var asa = new P(r.X + 330, r.Y + Titulo / 2);
        await Llevar(asa, t);
        if (Quieto || saltando) donde[v] = r;
        Coger(v, asa);
    }
    async Task IrAHueco(int h, CancellationToken t)
    {
        var z = Zona(h);
        await Llevar(h == 4 ? new P(Ancho * .5, Alto * .42) : new P(z.X + z.Width * .5, z.Y + z.Height * (h >= 2 ? .6 : .3)), t);
    }
    async Task SoltarAhi(CancellationToken t) { Dejar(); await Espera(500, t); }

    async Task AbrirPanel(CancellationToken t)
    {
        await Llevar(Maximizar(Principal), t);
        await Espera(350, t);
        panel = true;
    }
    async Task SenalarPieza(int h, CancellationToken t)
    {
        var d = Miniatura(Puesta);
        await Llevar(h == 4 ? new P(d.X + d.Width / 2, d.Y + d.Height / 2) : new P(d.Right - 30, d.Y + 24), t);
        panelPieza = h;
    }
    async Task PulsarPieza(CancellationToken t)
    {
        int h = panelPieza;
        pulsado = true;
        await Espera(160, t);
        panel = pulsado = false;
        panelPieza = -1;
        Cambiar(Principal, h);
    }

    async Task Llevar(P a, CancellationToken t)
    {
        var de = puntero ??= new P(Ancho * .5, Alto * .85);
        var reloj = System.Diagnostics.Stopwatch.StartNew();
        const double dura = 750;
        while (!saltando && !Quieto && reloj.ElapsedMilliseconds < dura)
        {
            double x = reloj.ElapsedMilliseconds / dura, s = x * x * (3 - 2 * x);
            var ahora = de + (a - de) * s;
            puntero = ahora;
            if (cogida >= 0) Arrastrar(ahora);
            await Task.Delay(12, t);
        }
        puntero = a;
        if (cogida >= 0) Arrastrar(a);
    }

    // ---- geometría
    Rect Zona(int h)
    {
        var c = Centro(Area, CentroHabitual(Area), modo);
        var r = h == 4 ? c : Geometria.Region((Esquina)h, Area, c, modo);
        return new Rect(r.X, r.Y, r.Width, r.Height);
    }
    Rect Sitio(int v)
    {
        if (v == suelta) return libre;
        var r = Zona(hueco[v]);
        if (suelta >= 0 && hueco[v] != 4)
        {
            // Mientras falta una, su esquina se la queda otra, como en el programa.
            var ocupadas = Enumerable.Range(0, 5).Where(x => x != suelta && hueco[x] != 4).Select(x => (Esquina)hueco[x]).ToHashSet();
            var a = Geometria.Region((Esquina)hueco[v], Area, Centro(Area, CentroHabitual(Area), modo), modo, default, ocupadas);
            r = new Rect(a.X, a.Y, a.Width, a.Height);
        }
        if (fuera && v == Principal) r.Y = Alto + 60;
        return r;
    }
    void Colocar(bool ya)
    {
        for (int i = 0; ya && i < 5; i++)
        {
            if (i != cogida) donde[i] = Sitio(i);
        }
        InvalidateVisual();
    }
    P Maximizar(int v) { var r = Sitio(v); return new P(r.Right - 92, r.Y + Titulo / 2); }
    Rect Panel()
    {
        var m = Maximizar(Principal);
        return new Rect(Math.Min(m.X - 420, Ancho - 900), m.Y + 46, 860, 220);
    }
    Rect Miniatura(int i) { var p = Panel(); return new Rect(p.X + 30 + i * 276.0, p.Y + 30, 248, 160); }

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
    void Coger(int v, P p) { cogida = v; agarre = p - donde[v].TopLeft; destino = v == suelta ? -1 : hueco[v]; }
    // Al usuario se le pide Mayús, como en el programa; el guion ya la enseña pulsada.
    bool SinMayus => aMano && !Keyboard.Modifiers.HasFlag(ModifierKeys.Shift);
    void Arrastrar(P p) { donde[cogida].Location = p - agarre; destino = SinMayus || cogida == suelta && (donde[cogida].TopLeft - libre.TopLeft).Length < 40 ? -1 : HuecoEn(p); }
    void Dejar()
    {
        if (destino < 0) { if (cogida == suelta) libre = donde[cogida]; } // sin Mayús, o casi sin moverla
        else { Cambiar(cogida, destino); if (cogida == suelta) suelta = -1; }
        cogida = destino = -1;
        if (Quieto) Colocar(true);
    }

    // ---- ratón de verdad
    P Aqui(MouseEventArgs e) { var p = e.GetPosition(this); return new P(p.X / K, p.Y / K); }
    int Bajo(P p) => Orden().Reverse().FirstOrDefault(v => donde[v].Contains(p) && (v == suelta || hueco[v] == 4 || modo != Modo.EnL || !Mordisco().Contains(p)), -1);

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
        PasoCambiado?.Invoke(-1);
        int v = Bajo(raton);
        if (v < 0) return;
        CaptureMouse();
        aMano = true;
        Coger(v, raton);
        Arrastrar(raton);
    }
    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        if (!IsMouseCaptured) return;
        bool cambia = cogida >= 0 && SoltarCogida();
        ReleaseMouseCapture();
        if (cambia) Probado?.Invoke();
    }

    /// Deja la ventana que lleva el usuario. Dice si ha cambiado de hueco o ha entrado en el grupo.
    bool SoltarCogida()
    {
        Arrastrar(raton);
        bool cambia = destino >= 0 && (cogida == suelta || destino != hueco[cogida]);
        Dejar();
        return cambia;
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

    IEnumerable<int> Orden() => Enumerable.Range(0, 5).OrderBy(v => v == cogida ? 3 : v == suelta ? 2 : hueco[v] == 4 ? 1 : 0);
    Rect Mordisco() { var r = donde[Array.IndexOf(hueco, 4)]; r.Inflate(18, 18); return r; }

    protected override void OnRender(DrawingContext d)
    {
        if (K <= 0) return;
        d.PushClip(new RectangleGeometry(new Rect(RenderSize), 10, 10));
        d.PushTransform(new ScaleTransform(K, K));
        d.DrawRectangle(Fondo, null, new Rect(0, 0, Ancho, Alto));
        Ventanas(d);
        if (panel) PintarPanel(d);
        if (puntero is { } p) Puntero(d, p);
        d.Pop();
        d.Pop();
    }

    /// Las ventanas de abajo arriba; en L, las de alrededor con el mordisco de la central.
    void Ventanas(DrawingContext d)
    {
        bool cortar = modo == Modo.EnL && (cogida < 0 || cogida == suelta || hueco[cogida] == 4);
        foreach (int v in Orden())
        {
            if (v == cogida && destino >= 0) Hueco(d);
            Ventana(d, v, cortar && hueco[v] != 4 && v != suelta);
        }
    }

    void Ventana(DrawingContext d, int v, bool corte)
    {
        if (corte) d.PushClip(new CombinedGeometry(GeometryCombineMode.Exclude, new RectangleGeometry(donde[v]), new RectangleGeometry(Mordisco(), 16, 16)));
        Ventana(d, v);
        if (corte) d.Pop();
    }

    void Puntero(DrawingContext d, P p)
    {
        d.PushTransform(new TranslateTransform(p.X, p.Y));
        if (cogida >= 0 || pulsado) d.DrawEllipse(Iluminado, null, new P(4, 4), 44, 44);
        d.DrawGeometry(Brushes.White, new Pen(Letra, 5), Flecha);
        if (cogida >= 0) Tecla(d);
        d.Pop();
    }

    /// La tecla que hay que mantener, junto al puntero.
    void Tecla(DrawingContext d)
    {
        var t = new FormattedText("Mayús", CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, new Typeface("Segoe UI Semibold"), 40, Letra, VisualTreeHelper.GetDpi(this).PixelsPerDip);
        var r = new Rect(72, 40, t.Width + 48, 72);
        d.DrawRoundedRectangle(Letra, null, new Rect(r.X, r.Y + 8, r.Width, r.Height), 14, 14);
        d.DrawRoundedRectangle(Brushes.White, new Pen(Letra, 4), r, 14, 14);
        d.DrawText(t, new P(r.X + 24, r.Y + 8));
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
        Botones(d, r, v);
        Renglones(d, r, v);
    }

    /// Cerrar, maximizar (resaltado si el panel está abierto) y minimizar.
    void Botones(DrawingContext d, Rect r, int v)
    {
        var lapiz = new Pen(Letra, 4);
        double y = r.Y + Titulo / 2 - 5, x = r.Right - 40;
        d.DrawLine(lapiz, new P(x - 9, y - 9), new P(x + 9, y + 9));
        d.DrawLine(lapiz, new P(x - 9, y + 9), new P(x + 9, y - 9));
        if (panel && v == Principal) d.DrawRectangle(Renglon, null, new Rect(x - 74, r.Y, 48, Titulo - 8));
        d.DrawRectangle(null, lapiz, new Rect(x - 59, y - 9, 18, 18));
        d.DrawLine(lapiz, new P(x - 110, y), new P(x - 90, y));
    }

    void Renglones(DrawingContext d, Rect r, int v)
    {
        // Renglones: en L, cada uno empieza y acaba donde le deja la ventana central.
        var h = Mordisco();
        bool rodea = modo == Modo.EnL && hueco[v] != 4 && v != cogida && v != suelta;
        double[] largos = [.92, .78, .86, .6, .9, .72, .4];
        int n = 0;
        for (double f = r.Y + Titulo + 26; f < r.Bottom - 26; f += 42, n++)
        {
            foreach (var (i, e) in rodea && f + 14 > h.Top && f < h.Bottom ? Rodear(r, h) : [(r.X + 26, r.Right - 26)])
                if (e - i > 40) d.DrawRoundedRectangle(Renglon, null, new Rect(i, f, (e - i) * largos[n % largos.Length], 14), 7, 7);
        }
    }

    /// Dónde empieza y acaba un renglón que pasa junto a la central: a un lado de ella o a los dos.
    static (double Inicio, double Fin)[] Rodear(Rect r, Rect h)
    {
        double i = r.X + 26, e = r.Right - 26;
        bool izq = h.Left > r.Left + 60, der = h.Right < r.Right - 60;
        return (izq, der) switch
        {
            (true, true) => [(i, Math.Min(e, h.Left - 26)), (Math.Max(i, h.Right + 26), e)],
            (true, _) => [(i, Math.Min(e, h.Left - 26))],
            (_, true) => [(Math.Max(i, h.Right + 26), e)],
            _ => [(i, e)],
        };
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
            foreach (var e in Esquinas.Todas)
                d.DrawRoundedRectangle(i == Puesta && panelPieza == (int)e ? Naranja : Trozo, null, Aj(Geometria.Region(e, grande, c, m), 3), 5, 5);
            if (m == Modo.EnL) d.DrawRoundedRectangle(Papel, null, Aj(c, -7), 6, 6);
            d.DrawRoundedRectangle(i == Puesta && panelPieza == 4 ? Naranja : Trozo, null, Aj(c, m == Modo.EnL ? 0 : 3), 5, 5);
            i++;
        }
    }

    /// <summary>Para la demostración al cerrar la ventana que la contiene.</summary>
    public void Dispose()
    {
        CompositionTarget.Rendering -= Cuadro;
        guion?.Cancel();
        guion?.Dispose();
        guion = null;
    }
}
