using System.Runtime.InteropServices;
using System.Text;
namespace HyperWindows;

/// Capa que enseña, estrechada, la franja de una ventana que queda junto a la central. Es una copia en vivo de Windows:
/// sirve para cualquier programa. El ratón se traduce a la posición de verdad y se manda a la ventana.
class Doblez : Form
{
    [StructLayout(LayoutKind.Sequential)] struct RECT { public int L, T, R, B; }
    [StructLayout(LayoutKind.Sequential)] struct MINIATURA { public uint Campos; public RECT Destino, Origen; public byte Opacidad; public int Visible, SoloCliente; }
    [DllImport("dwmapi.dll")] static extern int DwmRegisterThumbnail(nint destino, nint origen, out nint t);
    [DllImport("dwmapi.dll")] static extern int DwmUnregisterThumbnail(nint t);
    [DllImport("dwmapi.dll")] static extern int DwmUpdateThumbnailProperties(nint t, ref MINIATURA p);
    [DllImport("user32.dll")] static extern nint ChildWindowFromPointEx(nint h, Point p, uint f);
    [DllImport("user32.dll")] static extern bool ScreenToClient(nint h, ref Point p);
    [DllImport("user32.dll")] static extern bool PostMessageW(nint h, uint m, nint w, nint l);
    [DllImport("user32.dll")] static extern nint SendMessageTimeoutW(nint h, uint m, nint w, nint l, uint f, uint ms, out nint res);
    [DllImport("user32.dll", EntryPoint = "GetClassLongPtrW")] static extern nint GetClassLongPtr(nint h, int i);

    const int CLIENTE = 1, TITULO = 2, MINIMIZAR = 8, MAXIMIZAR = 9, CERRAR = 20;

    readonly nint ventana;
    nint miniatura;
    Rectangle origen, destino, marco; // en coordenadas de pantalla
    nint pulsada;                     // hijo que recibió el botón: se queda el ratón hasta soltarlo
    int zona;                         // parte de la barra de título pulsada
    Point inicio;

    public Doblez(nint h)
    {
        ventana = h;
        Text = "HyperWindows.Doblez";
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        AutoScaleMode = AutoScaleMode.None;
        BackColor = Color.FromArgb(32, 32, 32);
    }
    protected override bool ShowWithoutActivation => true;
    protected override CreateParams CreateParams
    {
        get { var c = base.CreateParams; c.ExStyle |= 0x08000000 | 0x80; return c; } // no activa, sin botón en la barra de tareas
    }
    protected override void OnHandleDestroyed(EventArgs e)
    {
        if (miniatura != 0) DwmUnregisterThumbnail(miniatura);
        miniatura = 0;
        base.OnHandleDestroyed(e);
    }

    public void Seguir(Rectangle marco, Rectangle origen, Rectangle destino, nint tras)
    {
        if (miniatura == 0) DwmRegisterThumbnail(Handle, ventana, out miniatura);
        if ((this.marco, this.origen, this.destino) != (marco, origen, destino))
        {
            (this.marco, this.origen, this.destino) = (marco, origen, destino);
            Bounds = destino;
            var v = Win32.Ventana(ventana); // la miniatura cuenta también los bordes invisibles
            var p = new MINIATURA
            {
                Campos = 0x1 | 0x2 | 0x4 | 0x8 | 0x10, Opacidad = 255, Visible = 1,
                Origen = new RECT { L = origen.Left - v.Left, T = origen.Top - v.Top, R = origen.Right - v.Left, B = origen.Bottom - v.Top },
                Destino = new RECT { R = destino.Width, B = destino.Height },
            };
            DwmUpdateThumbnailProperties(miniatura, ref p);
        }
        if (!Visible) Show();
        Win32.PonerDebajo(Handle, tras);
    }

    /// De lo que se ve a donde está de verdad. Fuera de la franja doblada, la ventana está en su sitio.
    Point Real(Point p) => p.Y < origen.Top || p.Y >= origen.Bottom ? p
        : new Point(origen.Left + (int)((p.X - destino.Left + 0.5) * origen.Width / destino.Width), p.Y);

    static nint Par(Point p) => (nint)((p.Y << 16) | (p.X & 0xFFFF));
    static Point Local(nint h, Point p) { ScreenToClient(h, ref p); return p; }

    /// El control más interior bajo el punto. Los navegadores reciben el ratón en la ventana que envuelve a la del dibujo.
    nint Hijo(Point p)
    {
        nint h = ventana;
        while (true)
        {
            nint c = ChildWindowFromPointEx(h, Local(h, p), 0x7); // ni invisibles, ni desactivados, ni transparentes
            if (c == 0 || c == h || Win32.Clase(c) is "Chrome_RenderWidgetHostHWND" or "Intermediate D3D Window") return h;
            h = c;
        }
    }

    int Zona(Point p) => SendMessageTimeoutW(ventana, 0x84, 0, Par(p), 0x2, 80, out var r) != 0 ? (int)r : CLIENTE;

    protected override void WndProc(ref Message m)
    {
        switch (m.Msg)
        {
            case 0x21: m.Result = 3; return; // el clic no nos activa a nosotros
            case 0x20A or 0x20E: // rueda: ya viene en coordenadas de pantalla
                var r = Real(new Point((short)((long)m.LParam & 0xFFFF), (short)((long)m.LParam >> 16 & 0xFFFF)));
                // Chrome descarta la rueda si en ese punto de la pantalla hay otra ventana: se le da en la misma columna, al otro lado del doblez.
                r.Y = origen.Top > marco.Top ? origen.Top - 12 : origen.Bottom + 12;
                PostMessageW(Hijo(r), (uint)m.Msg, m.WParam, Par(r));
                return;
            case >= 0x200 and <= 0x20D: Raton((uint)m.Msg, m.WParam, PointToScreen(new Point((short)((long)m.LParam & 0xFFFF), (short)((long)m.LParam >> 16 & 0xFFFF)))); return;
        }
        base.WndProc(ref m);
    }

    void Raton(uint msg, nint w, Point p)
    {
        var r = Real(p);
        bool baja = msg is 0x201 or 0x203 or 0x204 or 0x206 or 0x207 or 0x209 or 0x20B or 0x20D, sube = msg is 0x202 or 0x205 or 0x208 or 0x20C;
        if (baja)
        {
            Win32.SetForegroundWindow(ventana);
            Capture = true;
            inicio = p;
            zona = msg is 0x201 or 0x203 ? Zona(r) : CLIENTE;
            if (zona is TITULO or MINIMIZAR or MAXIMIZAR or CERRAR)
            {
                if (zona == TITULO && msg == 0x203) { Soltar(); Orden(0xF030); }
                return;
            }
            zona = CLIENTE;
            pulsada = Hijo(r);
            PostMessageW(pulsada, 0x200, 0, Par(Local(pulsada, r)));
            // Hay controles que no entienden el doble clic: para ellos es otro clic.
            if (msg is 0x203 or 0x206 or 0x209 or 0x20D && (GetClassLongPtr(pulsada, -26) & 8) == 0) msg -= 2;
        }
        if (zona is TITULO or MINIMIZAR or MAXIMIZAR or CERRAR)
        {
            if (msg == 0x200 && zona == TITULO && (Math.Abs(p.X - inicio.X) > 4 || Math.Abs(p.Y - inicio.Y) > 4)) { Soltar(); Orden(0xF012); } // a partir de aquí la arrastra Windows
            else if (msg == 0x202)
            {
                int z = zona;
                Soltar();
                if (Zona(r) == z && z != TITULO) Orden(z == CERRAR ? 0xF060 : z == MINIMIZAR ? 0xF020 : 0xF030);
            }
            return;
        }
        nint h = pulsada != 0 ? pulsada : Hijo(r);
        PostMessageW(h, msg, w, Par(Local(h, r)));
        if (sube && ((long)w & 0x73) == 0) Soltar(); // ya no queda ningún botón pulsado
    }
    void Soltar() { pulsada = 0; zona = 0; Capture = false; }
    void Orden(int o) => PostMessageW(ventana, 0x112, o, 0);
}
