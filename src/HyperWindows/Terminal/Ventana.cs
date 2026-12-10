using System.IO;
using System.Runtime.InteropServices;
using HyperWindows.Nucleo.Terminal;
using HyperWindows.Plataforma;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using Temporizador = System.Windows.Forms.Timer;

namespace HyperWindows.Terminal;

/// <summary>La terminal propia: una consola de Windows dibujada en una página, que hace fluir el texto alrededor de la central.</summary>
internal sealed class Ventana : Form
{
    readonly WebView2 web = new() { Dock = DockStyle.Fill, DefaultBackgroundColor = Color.FromArgb(12, 12, 12) };
    readonly Temporizador reloj = new() { Interval = 80 };
    readonly string orden, dir;
    readonly string? tituloFijo;
    Consola? consola;
    string corteEnviado = "";

    public Ventana(string orden, string dir, string? titulo)
    {
        (this.orden, this.dir, tituloFijo) = (orden, dir, titulo);
        Text = titulo ?? "Terminal en L";
        BackColor = Color.FromArgb(12, 12, 12);
        ClientSize = new Size(960, 520);
        Controls.Add(web);
        reloj.Tick += (_, _) => MirarCorte();
        Activated += (_, _) => web.Focus();
        Load += async (_, _) => await Empezar().ConfigureAwait(true);
        FormClosed += (_, _) => Terminar();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Win32.TituloOscuro(Handle);
    }

    async Task Empezar()
    {
        try
        {
            await Pagina.Preparar(web, "index.html").ConfigureAwait(true);
            var w = web.CoreWebView2;
            w.Settings.AreDefaultContextMenusEnabled = false;
            w.Settings.AreBrowserAcceleratorKeysEnabled = false; // F5, Ctrl+R, Ctrl+F… son para la consola
            w.Settings.IsZoomControlEnabled = false;
            w.Settings.IsStatusBarEnabled = false;
            w.NewWindowRequested += (_, e) => e.Handled = true;
            w.WebMessageReceived += (_, e) => Recibir(PeticionPagina.Leer(e.WebMessageAsJson));
        }
        catch (Exception e) when (e is COMException or InvalidOperationException or IOException or WebView2RuntimeNotFoundException)
        {
            MessageBox.Show(this, "No se ha podido abrir la terminal.\n\n" + e.Message, "Terminal en L");
            Close();
        }
    }

    void Terminar()
    {
        reloj.Stop();
        var c = consola;
        consola = null;
        if (c != null)
        {
            Task.Run(c.Dispose).Wait(1500); // cerrar la consola puede tardar si el programa de dentro no responde
        }
    }

    void Enviar(string json)
    {
        if (!IsDisposed)
        {
            web.CoreWebView2?.PostWebMessageAsJson(json);
        }
    }

    void EnUI(Action a)
    {
        try
        {
            if (IsHandleCreated)
            {
                BeginInvoke(a);
            }
        }
        catch (InvalidOperationException)
        {
            // Se está cerrando.
        }
    }

    void Recibir(PeticionPagina p)
    {
        switch (p.Tipo)
        {
            case TipoPeticion.Tamano: Tamano(p.Columnas, p.Filas); break;
            case TipoPeticion.Teclas: consola?.Escribir(p.Texto); break;
            case TipoPeticion.Copiar: Copiar(p.Texto); break;
            case TipoPeticion.Pegar: Pegar(); break;
            case TipoPeticion.Titulo when tituloFijo == null && p.Texto.Length > 0: Text = p.Texto; break;
        }
    }

    /// <summary>La primera vez arranca la consola con el tamaño de la página; después solo la redimensiona.</summary>
    void Tamano(int c, int f)
    {
        if (consola != null)
        {
            consola.Tamano(c, f);
            return;
        }

        try
        {
            consola = new Consola(orden, dir, c, f);
        }
        catch (Exception e) when (e is System.ComponentModel.Win32Exception or COMException or IOException)
        {
            Enviar(MensajesPagina.Texto($"\x1b[31mNo se ha podido abrir «{orden}»: {e.Message}\x1b[0m\r\n"));
            return;
        }

        consola.Texto += (_, s) => EnUI(() => Enviar(MensajesPagina.Texto(s)));
        consola.Fin += (_, _) => EnUI(Close);
        consola.Empezar();
        reloj.Start();
    }

    static void Copiar(string texto)
    {
        try
        {
            Clipboard.SetText(texto);
        }
        catch (Exception e) when (e is ExternalException or ArgumentException)
        {
            // Portapapeles ocupado por otro programa o texto vacío.
        }
    }

    void Pegar()
    {
        try
        {
            Enviar(MensajesPagina.Pegar(Clipboard.GetText()));
        }
        catch (ExternalException)
        {
            // Portapapeles ocupado por otro programa.
        }
    }

    /// <summary>HyperWindows deja en cada ventana cuál es la central que la corta; aquí se sigue su posición.</summary>
    void MirarCorte()
    {
        if (WindowState == FormWindowState.Minimized)
        {
            return;
        }

        var s = MensajesPagina.Corte(Pagina.CorteDe(Handle, web, Win32.IsZoomed(Handle)));
        if (s != corteEnviado)
        {
            corteEnviado = s;
            Enviar(s);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            reloj.Dispose();
            web.Dispose();
            consola?.Dispose();
        }

        base.Dispose(disposing);
    }
}

/// <summary>Lo común a la terminal y al espejo: la página local y el corte que hay que dejar libre.</summary>
internal static class Pagina
{
    const string Servidor = "terminal.local";

    /// <summary>Carga una página de la carpeta «web» del programa; nada de fuera.</summary>
    public static async Task Preparar(WebView2 web, string pagina)
    {
        var datos = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HyperWindows", "Terminal");
        await web.EnsureCoreWebView2Async(await CoreWebView2Environment.CreateAsync(null, datos).ConfigureAwait(true)).ConfigureAwait(true);
        var w = web.CoreWebView2;
        w.SetVirtualHostNameToFolderMapping(Servidor, Path.Combine(AppContext.BaseDirectory, "web"), CoreWebView2HostResourceAccessKind.Deny);
        w.NavigationStarting += (_, e) => e.Cancel = !e.Uri.StartsWith($"https://{Servidor}/", StringComparison.Ordinal);
        w.Navigate($"https://{Servidor}/{pagina}");
    }

    /// <summary>
    /// Trozo de la página que tapa la central que corta a <paramref name="ventana"/>, con la separación; null si no hay corte
    /// (o si la central no se ve o HyperWindows no está en marcha).
    /// </summary>
    public static Corte? CorteDe(nint ventana, Control pagina, bool maximizada)
    {
        nint h = VentanasWin32.Corte(ventana);
        if (h == 0 || maximizada || !Win32.IsWindowVisible(h) || Win32.IsIconic(h) || Win32.IsZoomed(h) || Win32.Oculta(h) || Win32.FindWindowW(null, "HyperWindows.Atajos") == 0)
        {
            return null;
        }

        int sep = VentanasWin32.Separacion(ventana);
        var c = pagina.RectangleToClient(Rectangle.Inflate(Win32.Marco(h), sep, sep));
        return c.IntersectsWith(pagina.ClientRectangle) ? Corte.De(c) : null;
    }
}
