using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
namespace HyperWindows.Terminal;

class Ventana : Form
{
    [StructLayout(LayoutKind.Sequential)] struct RECT { public int L, T, R, B; }
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern nint GetPropW(nint h, string n);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern nint FindWindowW(string? c, string t);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(nint h);
    [DllImport("user32.dll")] static extern bool IsIconic(nint h);
    [DllImport("user32.dll")] static extern bool IsZoomed(nint h);
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(nint h, int a, out RECT r, int n);
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(nint h, int a, out int r, int n);
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(nint h, int a, ref int v, int n);

    public static int Separacion(nint h) => Math.Max(0, (int)GetPropW(h, "HyperWindows.Separacion") - 1);

    readonly WebView2 web = new() { Dock = DockStyle.Fill, DefaultBackgroundColor = Color.FromArgb(12, 12, 12) };
    readonly System.Windows.Forms.Timer reloj = new() { Interval = 80 };
    readonly string orden, dir;
    readonly string? tituloFijo;
    Consola? consola;
    string corteEnviado = "null";

    public Ventana(string orden, string dir, string? titulo)
    {
        (this.orden, this.dir, tituloFijo) = (orden, dir, titulo);
        Text = titulo ?? "Terminal en L";
        BackColor = Color.FromArgb(12, 12, 12);
        ClientSize = new Size(960, 520);
        Controls.Add(web);
        reloj.Tick += (_, _) => MirarCorte();
        Activated += (_, _) => web.Focus();
        Load += async (_, _) =>
        {
            try { await Preparar(); }
            catch (Exception e) { MessageBox.Show(this, "No se ha podido abrir la terminal.\n\n" + e.Message, "Terminal en L"); Close(); }
        };
        FormClosed += (_, _) => { reloj.Stop(); var c = consola; consola = null; if (c != null) Task.Run(c.Dispose).Wait(1500); };
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        int si = 1; DwmSetWindowAttribute(Handle, 20, ref si, 4); // barra de título oscura
    }

    async Task Preparar()
    {
        var datos = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HyperWindows", "Terminal");
        await web.EnsureCoreWebView2Async(await CoreWebView2Environment.CreateAsync(null, datos));
        var w = web.CoreWebView2;
        w.Settings.AreDefaultContextMenusEnabled = false;
        w.Settings.AreBrowserAcceleratorKeysEnabled = false; // F5, Ctrl+R, Ctrl+F… son para la consola
        w.Settings.IsZoomControlEnabled = false;
        w.Settings.IsStatusBarEnabled = false;
        w.SetVirtualHostNameToFolderMapping("terminal.local", Path.Combine(AppContext.BaseDirectory, "web"), CoreWebView2HostResourceAccessKind.Deny);
        w.NavigationStarting += (_, e) => { if (!e.Uri.StartsWith("https://terminal.local/")) e.Cancel = true; };
        w.NewWindowRequested += (_, e) => e.Handled = true;
        w.WebMessageReceived += (_, e) => Recibir(e.WebMessageAsJson);
        w.Navigate("https://terminal.local/index.html");
    }

    void Enviar(object o) { if (!IsDisposed) web.CoreWebView2?.PostWebMessageAsJson(JsonSerializer.Serialize(o)); }
    void EnUI(Action a) { try { if (IsHandleCreated) BeginInvoke(a); } catch (InvalidOperationException) { } }

    void Recibir(string json)
    {
        using var d = JsonDocument.Parse(json);
        var m = d.RootElement;
        switch (m.GetProperty("t").GetString())
        {
            case "tamano":
                int c = Math.Clamp(m.GetProperty("c").GetInt32(), 10, 1000), f = Math.Clamp(m.GetProperty("f").GetInt32(), 3, 500);
                if (consola != null) { consola.Tamano(c, f); break; }
                try { consola = new Consola(orden, dir, c, f); }
                catch (Exception e) { Enviar(new { t = "texto", s = $"\x1b[31mNo se ha podido abrir «{orden}»: {e.Message}\x1b[0m\r\n" }); break; }
                consola.Texto += s => EnUI(() => Enviar(new { t = "texto", s }));
                consola.Fin += () => EnUI(Close);
                consola.Empezar();
                reloj.Start();
                break;
            case "teclas": consola?.Escribir(m.GetProperty("s").GetString()!); break;
            case "copiar": try { Clipboard.SetText(m.GetProperty("s").GetString()!); } catch (Exception e) when (e is ExternalException or ArgumentException) { } break;
            case "pegar": try { Enviar(new { t = "pegar", s = Clipboard.GetText() }); } catch (ExternalException) { } break;
            case "titulo": if (tituloFijo == null && m.GetProperty("s").GetString() is { Length: > 0 } t) Text = t; break;
        }
    }

    /// HyperWindows deja en cada ventana cuál es la central que la corta; aquí se sigue su posición.
    void MirarCorte()
    {
        if (WindowState == FormWindowState.Minimized) return;
        object? corte = null;
        nint h = GetPropW(Handle, "HyperWindows.Corte");
        if (h != 0 && IsWindowVisible(h) && !IsIconic(h) && !IsZoomed(h) && !IsZoomed(Handle)
            && !(DwmGetWindowAttribute(h, 14, out int oculta, 4) == 0 && oculta != 0)
            && DwmGetWindowAttribute(h, 9, out RECT r, 16) == 0 && FindWindowW(null, "HyperWindows.Atajos") != 0)
        {
            var c = web.RectangleToClient(Rectangle.Inflate(Rectangle.FromLTRB(r.L, r.T, r.R, r.B), Separacion(Handle), Separacion(Handle)));
            if (c.IntersectsWith(web.ClientRectangle)) corte = new { x1 = c.Left, y1 = c.Top, x2 = c.Right, y2 = c.Bottom };
        }
        var s = JsonSerializer.Serialize(corte);
        if (s == corteEnviado) return;
        corteEnviado = s;
        Enviar(new { t = "corte", r = corte });
    }
}
