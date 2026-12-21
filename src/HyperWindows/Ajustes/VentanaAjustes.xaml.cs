using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Navigation;
using System.Windows.Threading;
using HyperWindows.Nucleo.Configuracion;
using HyperWindows.Nucleo.Geometria;
using Boton = System.Windows.Controls.Button;
using Casilla = System.Windows.Controls.CheckBox;
using Tecla = System.Windows.Input.KeyEventArgs;
namespace HyperWindows;

internal sealed partial class VentanaAjustes : Window
{
    const string AyudaAtajo = "Pulsa un atajo para cambiarlo.";
    readonly IAplicacion app;
    readonly DispatcherTimer reloj = new() { Interval = TimeSpan.FromSeconds(1) };
    bool pintando;
    Boton? grabando;

    public VentanaAjustes(IAplicacion p)
    {
        app = p;
        InitializeComponent();
        cabecera.App = app;
        ayudaAtajo.Text = AyudaAtajo;
        EnlazarCasillas();
        actualizacion.Preparar(app);
        foreach (var (b, m) in new[] { (enL, Modo.EnL), (molinete, Modo.Molinete), (columnas, Modo.Columnas), (filas, Modo.Filas) })
            b.Checked += (_, _) => Cambiar(a => a.ConModoGeneral(m));
        foreach (var (b, e, t) in new[]
        {
            (verArrastrar, Escena.Arrastrar, "Para mover una ventana que ya está en el grupo. Si el hueco está ocupado, las dos se cambian el sitio."),
            (verAnadir, Escena.Anadir, "Para meter en el grupo una ventana que no estaba, si hay menos de cuatro alrededor. Con el grupo completo, mantén pulsada Mayús y sustituirá a otra."),
            (verPanel, Escena.Panel, "Para colocar cualquier ventana sin arrastrarla."),
        })
            b.Checked += (_, _) => { gesto.Text = t; demo.Poner(e); };
        verAnadir.IsChecked = true; // es el que menos se adivina
        separacion.ValueChanged += (_, _) => Cambiar(a => a with { Separacion = (int)separacion.Value });
        contorno.SelectionChanged += (_, _) => AlElegirContorno();
        trazo.SelectionChanged += (_, _) => Cambiar(a => a with { Trazo = (Trazo)trazo.SelectedIndex });
        inicio.Click += (_, _) =>
        {
            try { app.Arranque.Activo = inicio.IsChecked == true; }
            catch (Exception e) when (e is UnauthorizedAccessException or System.IO.IOException or System.Security.SecurityException)
            { System.Windows.MessageBox.Show(this, "Windows no ha dejado cambiar el arranque automático.\n\n" + e.Message, "HyperWindows"); }
            Pintar();
        };
        app.Cambiado += AlCambiar;
        reloj.Tick += (_, _) => PintarEstado();
        Activated += (_, _) => Pintar(); // el arranque con Windows se puede haber cambiado fuera
        Deactivated += (_, _) => DejarDeGrabar();
        Closed += (_, _) => { reloj.Stop(); app.Cambiado -= AlCambiar; DejarDeGrabar(); demo.Escenario.Dispose(); };
        menu.SelectedIndex = 0;
        Pintar();
        reloj.Start();
    }

    void AlCambiar(object? o, EventArgs e) => Pintar();

    // ---- colores
    /// <summary>«Otro color…» pide el color la primera vez; luego se cambia con la muestra de al lado.</summary>
    void AlElegirContorno()
    {
        if (pintando)
        {
            return;
        }

        var c = (Contorno)contorno.SelectedIndex;
        if (c == Contorno.Propio && app.Ajustes.Contorno != Contorno.Propio && SelectorColor.Pedir(app.Ajustes.ColorContorno) is { } hex)
        {
            Cambiar(a => a with { Contorno = c, ColorContorno = hex });
            return;
        }

        Cambiar(a => a with { Contorno = c });
        Pintar(); // si ha cancelado el color, el desplegable vuelve a lo que había
    }

    void AlElegirColor(object o, RoutedEventArgs e)
    {
        var a = app.Ajustes;
        if (ReferenceEquals(o, colorContorno) && SelectorColor.Pedir(a.ColorContorno) is { } c)
        {
            Cambiar(x => x with { Contorno = Contorno.Propio, ColorContorno = c });
        }
        else if (ReferenceEquals(o, colorSeparacion) && SelectorColor.Pedir(SelectorColor.Separacion(a)) is { } s)
        {
            Cambiar(x => x with { ColorSeparacion = s });
        }
        else if (ReferenceEquals(o, colorBarra) && SelectorColor.Pedir(SelectorColor.Barra(a)) is { } b)
        {
            Cambiar(x => x with { ColorBarra = b });
        }
    }

    void AlColorDeSerie(object o, RoutedEventArgs e) =>
        Cambiar(a => ReferenceEquals(o, serieSeparacion) ? a with { ColorSeparacion = null } : a with { ColorBarra = null });

    void PintarColores(Ajustes a)
    {
        SelectorColor.Muestra(colorContorno, a.ColorContorno); // siempre el color propio, que es el que cambia
        SelectorColor.Muestra(colorSeparacion, SelectorColor.Separacion(a));
        SelectorColor.Muestra(colorBarra, SelectorColor.Barra(a));
        serieSeparacion.IsEnabled = a.ColorSeparacion != null;
        serieBarra.IsEnabled = a.ColorBarra != null;
        trazo.IsEnabled = a.Contorno != Contorno.Ninguno;
    }

    void EnlazarCasillas()
    {
        Enlazar(activo, (a, v) => a with { Activo = v });
        Enlazar(automatico, (a, v) => a with { Automatico = v });
        Enlazar(huecos, (a, v) => a with { Huecos = v });
        Enlazar(panel, (a, v) => a with { Panel = v });
        Enlazar(texto, (a, v) => a with { Texto = v });
        Enlazar(otras, (a, v) => a with { Otras = v });
        Enlazar(gruposWindows, (a, v) => a with { GruposWindows = v });
        Enlazar(botonGrupo, (a, v) => a with { BotonGrupo = v });
    }

    void Enlazar(Casilla c, Func<Ajustes, bool, Ajustes> f) => c.Click += (_, _) => Cambiar(a => f(a, c.IsChecked == true));
    void Cambiar(Func<Ajustes, Ajustes> f) { if (!pintando) app.Cambiar(f(app.Ajustes)); }

    void Pintar()
    {
        pintando = true;
        var a = app.Ajustes;
        activo.IsChecked = a.Activo;
        inicio.IsChecked = app.Arranque.Activo;
        automatico.IsChecked = a.Automatico;
        huecos.IsChecked = a.Huecos;
        panel.IsChecked = a.Panel;
        texto.IsChecked = a.Texto;
        otras.IsChecked = a.Otras;
        gruposWindows.IsChecked = a.GruposWindows;
        botonGrupo.IsChecked = a.BotonGrupo;
        actualizacion.Pintar(a);
        enL.IsChecked = a.Modo == Modo.EnL;
        molinete.IsChecked = a.Modo == Modo.Molinete;
        columnas.IsChecked = a.Modo == Modo.Columnas;
        filas.IsChecked = a.Modo == Modo.Filas;
        separacion.Value = a.Separacion;
        demo.Escenario.Modo = a.Modo;
        separacionTexto.Text = a.Separacion + " px";
        contorno.SelectedIndex = (int)a.Contorno;
        trazo.SelectedIndex = (int)a.Trazo;
        PintarColores(a);
        maquetaInicio.Modo = a.Modo;
        maquetaInicio.Opacity = a.Activo ? 1 : 0.4;
        maquetaInicio.Hueco = m1.Hueco = a.Separacion;
        var linea = app.Linea;
        var pincel = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromArgb(linea.A, linea.R, linea.G, linea.B));
        maquetaInicio.Linea = m1.Linea = pincel;
        excluidas.ItemsSource = a.Excluidas;
        sinExcluidas.Visibility = a.Excluidas.Count > 0 ? Visibility.Collapsed : Visibility.Visible;
        if (grabando != atajo1) atajo1.Content = app.Nombre(a.AtajoCentrar);
        if (grabando != atajo2) atajo2.Content = app.Nombre(a.AtajoDistribucion);
        ocupado1.Visibility = app.AtajoOcupado(Atajos.Centrar) ? Visibility.Visible : Visibility.Collapsed;
        ocupado2.Visibility = app.AtajoOcupado(Atajos.Distribucion) ? Visibility.Visible : Visibility.Collapsed;
        pintando = false;
        PintarEstado();
    }

    void PintarEstado()
    {
        int n = app.Colocadas;
        var (t, s) = !app.Ajustes.Activo ? ("En pausa", "Tus ventanas se quedan como están.")
            : n > 0 ? ($"{n} ventanas adaptadas", "Arrastra cualquiera a otro hueco para cambiarla de sitio.")
            : app.Ajustes.Automatico ? ("Listo", "Pon una ventana en cada esquina y otra en el centro: se adaptarán solas.")
            : ("Listo", $"Centra una ventana con {app.Nombre(app.Ajustes.AtajoCentrar)} o desde su botón de maximizar.");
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
        var ya = app.Ajustes.Excluidas;
        abiertas.ItemsSource = app.AplicacionesAbiertas().Where(n => !ya.Contains(n, StringComparer.OrdinalIgnoreCase)).ToList();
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
        Cambiar(a => a with { Excluidas = [.. a.Excluidas, n] });
    }
    void AlQuitar(object o, RoutedEventArgs e) => Cambiar(a => a with { Excluidas = [.. a.Excluidas.Where(x => x != (string)((Boton)o).Tag)] });

    // ---- atajos
    void AlGrabar(object o, RoutedEventArgs e)
    {
        if (ReferenceEquals(grabando, o)) { DejarDeGrabar(); return; }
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
        Grabar(e.Key == Key.System ? e.SystemKey : e.Key, Keyboard.Modifiers);
    }

    void Grabar(Key k, ModifierKeys m)
    {
        if (EsModificador(k)) return; // espera a la tecla de verdad
        if (k == Key.Escape) { DejarDeGrabar(); return; }
        var nuevo = k == Key.Delete && m == ModifierKeys.None ? Atajo.Ninguno : Leer(k, m);
        if (!nuevo.Valido) { ayudaAtajo.Text = "Falta Ctrl o Alt: una tecla suelta dejaría de funcionar en los demás programas."; return; }
        bool primero = grabando == atajo1;
        if (!nuevo.Vacio && nuevo == (primero ? app.Ajustes.AtajoDistribucion : app.Ajustes.AtajoCentrar)) { ayudaAtajo.Text = "Ese atajo ya lo usa la otra acción."; return; }
        DejarDeGrabar();
        Cambiar(a => primero ? a with { AtajoCentrar = nuevo } : a with { AtajoDistribucion = nuevo });
    }

    static bool EsModificador(Key k) => k is Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt or Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin;

    static Atajo Leer(Key k, ModifierKeys m) => new(KeyInterop.VirtualKeyFromKey(k)
        | (m.HasFlag(ModifierKeys.Control) ? Atajo.Control : 0) | (m.HasFlag(ModifierKeys.Alt) ? Atajo.Alt : 0) | (m.HasFlag(ModifierKeys.Shift) ? Atajo.Mayus : 0));

    void AlVerTutorial(object o, RoutedEventArgs e) => app.Ensenar();
    void AlAbrirTerminal(object o, RoutedEventArgs e) => app.AbrirTerminal();
    /// <summary>Lleva a la sección «Acerca de», donde está el botón de actualizar.</summary>
    public void IrAAcercaDe() => menu.SelectedIndex = menu.Items.Count - 1;

    void AlAbrirWeb(object o, RequestNavigateEventArgs e)
    {
        Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true })?.Dispose();
        e.Handled = true;
    }
}
