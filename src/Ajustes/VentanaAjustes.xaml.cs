using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Navigation;
using System.Windows.Threading;
using Boton = System.Windows.Controls.Button;
using Casilla = System.Windows.Controls.CheckBox;
using Tecla = System.Windows.Input.KeyEventArgs;
namespace HyperWindows;

partial class VentanaAjustes : Window
{
    const string AyudaAtajo = "Pulsa un atajo para cambiarlo.";
    readonly Programa app;
    readonly DispatcherTimer reloj = new() { Interval = TimeSpan.FromSeconds(1) };
    bool pintando;
    Boton? grabando;

    public VentanaAjustes(Programa p)
    {
        app = p;
        InitializeComponent();
        version.Text = "Versión " + typeof(Programa).Assembly.GetName().Version!.ToString(3);
        ayudaAtajo.Text = AyudaAtajo;
        Enlazar(activo, (a, v) => a with { Activo = v });
        Enlazar(automatico, (a, v) => a with { Automatico = v });
        Enlazar(huecos, (a, v) => a with { Huecos = v });
        Enlazar(panel, (a, v) => a with { Panel = v });
        Enlazar(texto, (a, v) => a with { Texto = v });
        Enlazar(otras, (a, v) => a with { Otras = v });
        foreach (var (b, m) in new[] { (enL, Modo.EnL), (molinete, Modo.Molinete), (columnas, Modo.Columnas) })
            b.Checked += (_, _) => Cambiar(a => a with { Modo = m });
        foreach (var (b, e, t) in new[]
        {
            (verArrastrar, Escena.Arrastrar, "Para mover una ventana que ya está en el grupo. Si el hueco está ocupado, las dos se cambian el sitio."),
            (verMayus, Escena.Mayus, "Para meter en el grupo una ventana que no estaba. Sin Mayús no se ilumina ningún hueco."),
            (verPanel, Escena.Panel, "Para colocar cualquier ventana sin arrastrarla."),
        })
            b.Checked += (_, _) => { gesto.Text = t; demo.Poner(e); };
        verMayus.IsChecked = true; // es el que menos se adivina
        separacion.ValueChanged += (_, _) => Cambiar(a => a with { Separacion = (int)separacion.Value });
        contorno.SelectionChanged += (_, _) => Cambiar(a => a with { Contorno = (Contorno)contorno.SelectedIndex });
        inicio.Click += (_, _) =>
        {
            try { Inicio.Activo = inicio.IsChecked == true; }
            catch (Exception e) when (e is UnauthorizedAccessException or System.IO.IOException or System.Security.SecurityException)
            { System.Windows.MessageBox.Show(this, "Windows no ha dejado cambiar el arranque automático.\n\n" + e.Message, "HyperWindows"); }
            Pintar();
        };
        app.Cambiado += Pintar;
        reloj.Tick += (_, _) => PintarEstado();
        Activated += (_, _) => Pintar(); // el arranque con Windows se puede haber cambiado fuera
        Deactivated += (_, _) => DejarDeGrabar();
        Closed += (_, _) => { reloj.Stop(); app.Cambiado -= Pintar; DejarDeGrabar(); };
        menu.SelectedIndex = 0;
        Pintar();
        reloj.Start();
    }

    void Enlazar(Casilla c, Func<Ajustes, bool, Ajustes> f) => c.Click += (_, _) => Cambiar(a => f(a, c.IsChecked == true));
    void Cambiar(Func<Ajustes, Ajustes> f) { if (!pintando) app.Cambiar(f(app.Ajustes)); }

    void Pintar()
    {
        pintando = true;
        var a = app.Ajustes;
        activo.IsChecked = a.Activo;
        inicio.IsChecked = Inicio.Activo;
        automatico.IsChecked = a.Automatico;
        huecos.IsChecked = a.Huecos;
        panel.IsChecked = a.Panel;
        texto.IsChecked = a.Texto;
        otras.IsChecked = a.Otras;
        enL.IsChecked = a.Modo == Modo.EnL;
        molinete.IsChecked = a.Modo == Modo.Molinete;
        columnas.IsChecked = a.Modo == Modo.Columnas;
        separacion.Value = a.Separacion;
        demo.Escenario.Modo = a.Modo;
        separacionTexto.Text = a.Separacion + " px";
        contorno.SelectedIndex = (int)a.Contorno;
        maquetaInicio.Modo = a.Modo;
        maquetaInicio.Opacity = a.Activo ? 1 : 0.4;
        maquetaInicio.Hueco = m1.Hueco = a.Separacion;
        var linea = Fondo.Linea;
        var pincel = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromArgb(linea.A, linea.R, linea.G, linea.B));
        maquetaInicio.Linea = m1.Linea = pincel;
        excluidas.ItemsSource = a.Excluidas ?? [];
        sinExcluidas.Visibility = a.Excluidas is { Length: > 0 } ? Visibility.Collapsed : Visibility.Visible;
        if (grabando != atajo1) atajo1.Content = Programa.Nombre(a.AtajoCentrar);
        if (grabando != atajo2) atajo2.Content = Programa.Nombre(a.AtajoDistribucion);
        ocupado1.Visibility = app.AtajoOcupado1 ? Visibility.Visible : Visibility.Collapsed;
        ocupado2.Visibility = app.AtajoOcupado2 ? Visibility.Visible : Visibility.Collapsed;
        pintando = false;
        PintarEstado();
    }

    void PintarEstado()
    {
        int n = app.Colocadas;
        var (t, s) = !app.Ajustes.Activo ? ("En pausa", "Tus ventanas se quedan como están.")
            : n > 0 ? ($"{n} ventanas adaptadas", "Arrastra cualquiera a otro hueco para cambiarla de sitio.")
            : app.Ajustes.Automatico ? ("Listo", "Pon una ventana en cada esquina y otra en el centro: se adaptarán solas.")
            : ("Listo", $"Centra una ventana con {Programa.Nombre(app.Ajustes.AtajoCentrar)} o desde su botón de maximizar.");
        if (estado.Text != t) estado.Text = t;
        if (estadoNota.Text != s) estadoNota.Text = s;
    }

    void AlElegirSeccion(object o, SelectionChangedEventArgs e)
    {
        for (int i = 0; i < secciones.Children.Count; i++)
            secciones.Children[i].Visibility = i == menu.SelectedIndex ? Visibility.Visible : Visibility.Collapsed;
        DejarDeGrabar();
    }

    // ---- aplicaciones que no se tocan
    void AlDesplegar(object? o, EventArgs e)
    {
        var ya = app.Ajustes.Excluidas ?? [];
        abiertas.ItemsSource = Win32.Ventanas().Select(Win32.ProcesoDe).Where(n => n != "").Distinct(StringComparer.OrdinalIgnoreCase)
            .Where(n => !ya.Contains(n, StringComparer.OrdinalIgnoreCase)).Order(StringComparer.OrdinalIgnoreCase).ToList();
    }
    void AlElegirAbierta(object o, SelectionChangedEventArgs e)
    {
        excluir.IsEnabled = abiertas.SelectedItem != null;
        pista.Visibility = excluir.IsEnabled ? Visibility.Collapsed : Visibility.Visible;
    }
    void AlExcluir(object o, RoutedEventArgs e)
    {
        if (abiertas.SelectedItem is not string n) return;
        abiertas.SelectedItem = null;
        Cambiar(a => a with { Excluidas = [.. (a.Excluidas ?? []), n] });
    }
    void AlQuitar(object o, RoutedEventArgs e) => Cambiar(a => a with { Excluidas = [.. (a.Excluidas ?? []).Where(x => x != (string)((Boton)o).Tag)] });

    // ---- atajos
    void AlGrabar(object o, RoutedEventArgs e)
    {
        if (grabando == o) { DejarDeGrabar(); return; }
        DejarDeGrabar();
        grabando = (Boton)o;
        app.PausarAtajos(true);
        grabando.Content = "Pulsa las teclas…";
        ayudaAtajo.Text = "Usa Ctrl o Alt con otra tecla. Esc cancela y Supr lo deja sin atajo.";
    }

    void DejarDeGrabar()
    {
        if (grabando == null) return;
        grabando = null;
        app.PausarAtajos(false);
        ayudaAtajo.Text = AyudaAtajo;
        Pintar();
    }

    protected override void OnPreviewKeyDown(Tecla e)
    {
        base.OnPreviewKeyDown(e);
        if (grabando == null) return;
        e.Handled = true;
        var k = e.Key == Key.System ? e.SystemKey : e.Key;
        var m = Keyboard.Modifiers;
        if (k is Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt or Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin) return;
        if (k == Key.Escape) { DejarDeGrabar(); return; }
        var nuevo = Keys.None;
        if (k != Key.Delete || m != ModifierKeys.None)
        {
            if ((m & (ModifierKeys.Control | ModifierKeys.Alt)) == 0) { ayudaAtajo.Text = "Falta Ctrl o Alt: una tecla suelta dejaría de funcionar en los demás programas."; return; }
            nuevo = (Keys)KeyInterop.VirtualKeyFromKey(k);
            if (m.HasFlag(ModifierKeys.Control)) nuevo |= Keys.Control;
            if (m.HasFlag(ModifierKeys.Alt)) nuevo |= Keys.Alt;
            if (m.HasFlag(ModifierKeys.Shift)) nuevo |= Keys.Shift;
            if (nuevo == (grabando == atajo1 ? app.Ajustes.AtajoDistribucion : app.Ajustes.AtajoCentrar)) { ayudaAtajo.Text = "Ese atajo ya lo usa la otra acción."; return; }
        }
        bool primero = grabando == atajo1;
        DejarDeGrabar();
        Cambiar(a => primero ? a with { AtajoCentrar = nuevo } : a with { AtajoDistribucion = nuevo });
    }

    void AlVerTutorial(object o, RoutedEventArgs e) => app.Ensenar();
    void AlAbrirTerminal(object o, RoutedEventArgs e) => app.AbrirTerminal();
    void AlAbrirWeb(object o, RequestNavigateEventArgs e)
    {
        Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true })?.Dispose();
        e.Handled = true;
    }
}
