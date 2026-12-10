using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using HyperWindows.Nucleo.Geometria;
using HyperWindows.Nucleo.Grupos;
using HyperWindows.Nucleo.Plataforma;
using HyperWindows.Plataforma;

namespace HyperWindows;

/// <summary>
/// Un botón en la barra de tareas por cada grupo, como los grupos de Windows: al pasar el ratón se ve el grupo tal como está,
/// y al pulsarlo se traen todas sus ventanas al frente.
/// </summary>
internal sealed class BotonesGrupo : IDisposable
{
    readonly IConsultaGrupos consulta;
    readonly IPantallas pantallas;
    readonly Dictionary<nint, BotonGrupo> botones = [];
    readonly System.Windows.Forms.Timer reloj = new() { Interval = 1000 };

    public BotonesGrupo(IConsultaGrupos consulta, IPantallas pantallas)
    {
        (this.consulta, this.pantallas) = (consulta, pantallas);
        reloj.Tick += (_, _) => Poner();
    }

    /// <summary>Pone o quita los botones (el ajuste).</summary>
    public void Activar(bool si)
    {
        if (si)
        {
            reloj.Start();
            return;
        }

        reloj.Stop();
        Quitar();
    }

    /// <summary>Crea los botones de los grupos nuevos, quita los de los que ya no están y pone al día el resto.</summary>
    void Poner()
    {
        var grupos = consulta.Grupos().ToDictionary(g => g.Centro);
        foreach (var c in botones.Keys.Where(c => !grupos.ContainsKey(c)).ToList())
        {
            botones[c].Close();
            botones.Remove(c);
        }

        foreach (var (c, g) in grupos)
        {
            if (!botones.TryGetValue(c, out var b))
            {
                botones[c] = b = new BotonGrupo(this);
                b.Mostrar(g);
            }

            b.Poner(g);
        }
    }

    /// <summary>Monitor del grupo: lo que se ve en la miniatura.</summary>
    internal Rectangle Area(GrupoVisible g) => pantallas.De(Win32.Marco(g.Centro)).Area;

    void Quitar()
    {
        foreach (var b in botones.Values)
        {
            b.Close();
        }

        botones.Clear();
    }

    public void Dispose()
    {
        reloj.Dispose();
        Quitar();
    }
}

/// <summary>Ventana sin nada que ver, fuera de la pantalla: solo existe para tener su botón en la barra de tareas.</summary>
internal sealed class BotonGrupo : Form
{
    const int PedirMiniatura = 0x0323; // WM_DWMSENDICONICTHUMBNAIL
    static readonly Dictionary<Modo, Icon> Iconos = [];

    readonly BotonesGrupo dueño;
    GrupoVisible? grupo;

    public BotonGrupo(BotonesGrupo dueño)
    {
        this.dueño = dueño;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = true;
        StartPosition = FormStartPosition.Manual;
        var v = SystemInformation.VirtualScreen;
        Bounds = new Rectangle(v.Left - 400, v.Top, 200, 120); // fuera de todas las pantallas
    }

    protected override bool ShowWithoutActivation => true;

    /// <summary>Lo enseña por primera vez, sin quitar el foco a nadie.</summary>
    public void Mostrar(GrupoVisible g)
    {
        Poner(g);
        Show();
    }

    /// <summary>Pone al día el nombre, el icono y la miniatura.</summary>
    public void Poner(GrupoVisible g)
    {
        grupo = g;
        var texto = $"{DibujoDistribucion.Nombre(g.Modo)} · {Win32.Titulo(g.Centro)}";
        if (Text != texto)
        {
            Text = texto;
        }

        var icono = IconoDe(g.Modo);
        if (Icon != icono)
        {
            Icon = icono;
        }

        if (IsHandleCreated)
        {
            Miniaturas.Caducar(Handle); // que Windows la vuelva a pedir: así se ve como está ahora
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Miniaturas.Preparar(Handle);
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == PedirMiniatura && grupo is { } g)
        {
            long l = m.LParam;
            var max = new Size((int)((l >> 16) & 0xFFFF), (int)(l & 0xFFFF));
            Miniaturas.Entregar(Handle, g, dueño.Area(g), max);
            return;
        }

        base.WndProc(ref m);
    }

    /// <summary>Al pulsar el botón: todas las del grupo al frente, la central la última para que quede activa.</summary>
    protected override void OnActivated(EventArgs e)
    {
        base.OnActivated(e);
        if (grupo is not { } g)
        {
            return;
        }

        foreach (var h in g.Ventanas.Where(h => h != 0 && Win32.IsWindow(h)).Append(g.Centro))
        {
            if (Win32.IsIconic(h))
            {
                Win32.Restaurar(h);
            }

            Win32.SetWindowPos(h, 0, 0, 0, 0, 0, Win32.SoloOrden(h));
        }

        Win32.SetForegroundWindow(g.Centro);
    }

    /// <summary>El dibujo de la distribución, como en el panel del botón de maximizar.</summary>
    static Icon IconoDe(Modo m)
    {
        if (Iconos.TryGetValue(m, out var i))
        {
            return i;
        }

        using var b = new Bitmap(32, 32);
        using (var g = Graphics.FromImage(b))
        {
            var d = new Rectangle(1, 3, 30, 26);
            var c = DibujoDistribucion.Centro(d, m);
            using var vecinas = new SolidBrush(Color.FromArgb(120, 160, 200));
            using var central = new SolidBrush(Color.FromArgb(0, 120, 215));
            foreach (var z in DibujoDistribucion.Zonas(d, c, m))
            {
                g.FillRectangle(vecinas, Rectangle.Inflate(z.Zona, -1, -1));
            }

            g.FillRectangle(central, c);
        }

        return Iconos[m] = Icon.FromHandle(b.GetHicon()); // tres iconos para toda la vida del programa
    }
}

/// <summary>Miniatura propia en la barra de tareas: se dibujan las ventanas del grupo, de la de abajo a la de arriba, con su forma.</summary>
internal static class Miniaturas
{
    const int ForzarIcono = 7, TieneIcono = 10, SinVistazo = 11; // DWMWA_FORCE_ICONIC_REPRESENTATION, HAS_ICONIC_BITMAP, DISALLOW_PEEK
    const uint ContenidoCompleto = 2; // PW_RENDERFULLCONTENT
    const int RegionSimple = 2, RegionCompleja = 3;

    [DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(nint h, int a, ref int v, int n);

    [DllImport("dwmapi.dll")]
    static extern int DwmSetIconicThumbnail(nint h, nint bitmap, uint f);

    [DllImport("dwmapi.dll")]
    static extern int DwmInvalidateIconicBitmaps(nint h);

    [DllImport("user32.dll")]
    static extern bool PrintWindow(nint h, nint dc, uint f);

    [DllImport("user32.dll")]
    static extern int GetWindowRgn(nint h, nint r);

    /// <summary>Le dice a Windows que la miniatura de esta ventana la pone el programa.</summary>
    public static void Preparar(nint h)
    {
        foreach (var a in new[] { ForzarIcono, TieneIcono, SinVistazo })
        {
            int si = 1;
            _ = DwmSetWindowAttribute(h, a, ref si, sizeof(int));
        }
    }

    public static void Caducar(nint h) => _ = DwmInvalidateIconicBitmaps(h);

    /// <summary>Le da a Windows la miniatura: el monitor <paramref name="area"/> reducido a <paramref name="max"/>, con las ventanas del grupo como se ven.</summary>
    public static void Entregar(nint h, GrupoVisible g, Rectangle area, Size max)
    {
        float k = Math.Min((float)max.Width / area.Width, (float)max.Height / area.Height);
        using var b = new Bitmap(Math.Max(1, (int)(area.Width * k)), Math.Max(1, (int)(area.Height * k)), PixelFormat.Format32bppArgb);
        Componer(b, g, area, k);
        nint bmp = b.GetHbitmap(Color.FromArgb(0));
        _ = DwmSetIconicThumbnail(h, bmp, 0);
        Win32.DeleteObject(bmp);
    }

    static void Componer(Bitmap b, GrupoVisible g, Rectangle area, float k)
    {
        using var lienzo = Graphics.FromImage(b);
        lienzo.Clear(Color.FromArgb(255, 32, 32, 32));
        lienzo.InterpolationMode = InterpolationMode.HighQualityBilinear;
        lienzo.ScaleTransform(k, k);
        lienzo.TranslateTransform(-area.X, -area.Y);
        foreach (var h in DeAbajoArriba(g))
        {
            Pintar(lienzo, h);
        }
    }

    static List<nint> DeAbajoArriba(GrupoVisible g)
    {
        var l = new List<nint>();
        Win32.EnumWindows((h, _) =>
        {
            if ((h == g.Centro || g.Ventanas.Contains(h)) && Win32.IsWindowVisible(h) && !Win32.IsIconic(h) && !Win32.IsHungAppWindow(h))
            {
                l.Add(h);
            }

            return true;
        }, 0);
        l.Reverse();
        return l;
    }

    static void Pintar(Graphics lienzo, nint h)
    {
        var w = Win32.Ventana(h);
        if (w.Width <= 0 || w.Height <= 0)
        {
            return;
        }

        using var foto = new Bitmap(w.Width, w.Height, PixelFormat.Format32bppArgb);
        using (var gf = Graphics.FromImage(foto))
        {
            nint dc = gf.GetHdc();
            bool bien = PrintWindow(h, dc, ContenidoCompleto);
            gf.ReleaseHdc(dc);
            if (!bien)
            {
                return;
            }
        }

        using var forma = Forma(h, w);
        lienzo.SetClip(forma, CombineMode.Replace);
        lienzo.IntersectClip(Win32.Marco(h)); // sin los bordes invisibles de alrededor
        lienzo.DrawImage(foto, w.Location);
        lienzo.ResetClip();
    }

    /// <summary>La forma que le ha dado el programa (en L), en coordenadas de pantalla; si no tiene, la ventana entera.</summary>
    static Region Forma(nint h, Rectangle w)
    {
        nint r = Win32.CreateRectRgn(0, 0, 0, 0);
        try
        {
            if (GetWindowRgn(h, r) is RegionSimple or RegionCompleja)
            {
                var forma = Region.FromHrgn(r);
                forma.Translate(w.X, w.Y);
                return forma;
            }

            return new Region(w);
        }
        finally
        {
            Win32.DeleteObject(r);
        }
    }
}
