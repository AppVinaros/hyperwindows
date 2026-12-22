using System.Windows;
using HyperWindows.Nucleo.Geometria;
namespace HyperWindows;

/// Tutorial que sale la primera vez que se abre el programa. Se puede volver a ver desde «Inicio».
internal sealed partial class Bienvenida : Window
{
    readonly IAplicacion app;
    readonly (Escena Escena, string Titulo, string Texto)[] pasos;
    int n;

    public Bienvenida(IAplicacion p)
    {
        app = p;
        var centrar = p.Ajustes.AtajoCentrar.Vacio ? "" : $" Con {p.Nombre(p.Ajustes.AtajoCentrar)} centras o sueltas la ventana en la que estés.";
        pasos =
        [
            (Escena.Llegada, "Te damos la bienvenida", "Pon una ventana en cada esquina y lleva otra al centro con la tecla Mayús pulsada. Las de detrás se adaptan solas a su forma, para que no pierdas ninguna de vista."),
            (Escena.Arrastrar, "Arrastra con Mayús", "Mantén Mayús mientras mueves una ventana y se ilumina el hueco donde va a caer. Si está ocupado, las dos se cambian el sitio. Pruébalo aquí arriba con cualquiera."),
            (Escena.Anadir, "Añade otra ventana", "Arrastra la nueva a un hueco, también con Mayús, y el grupo crece hasta ocho alrededor: las demás se reparten el sitio solas. Pruébalo aquí arriba con «Notas»."),
            (Escena.Formas, "Elige tu forma", "Hay tres maneras de repartir la pantalla. Cámbialas y quédate con la que más te guste."),
            (Escena.Panel, "O elige en un dibujo", "Deja el ratón sobre el botón de maximizar y pulsa en el dibujo el hueco que quieras. Al arrastrar una ventana a la parte de arriba de la pantalla salen los mismos dibujos: suéltala en uno."),
            (Escena.Final, "Todo listo", $"HyperWindows se queda junto al reloj. Pulsa su icono para cambiar cualquier cosa.{centrar}"),
        ];
        InitializeComponent();
        demo.Escenario.Modo = p.Ajustes.Modo;
        foreach (var (b, m) in new[] { (enL, Modo.EnL), (molinete, Modo.Molinete), (columnas, Modo.Columnas) })
        {
            b.IsChecked = p.Ajustes.Modo == m;
            b.Checked += (_, _) => { demo.Escenario.Modo = m; app.Cambiar(app.Ajustes.ConModoGeneral(m)); };
        }
        inicio.IsChecked = app.Arranque.Activo;
        inicio.Click += (_, _) =>
        {
            try { app.Arranque.Activo = inicio.IsChecked == true; }
            catch (Exception e) when (e is UnauthorizedAccessException or System.IO.IOException or System.Security.SecurityException) { inicio.IsChecked = app.Arranque.Activo; }
        };
        demo.Escenario.Probado += () =>
        {
            if (pasos[n].Escena == Escena.Arrastrar) texto.Text = "¡Eso es! Con tus ventanas funciona igual. Sin Mayús, arrastrar es lo de siempre en Windows.";
            if (pasos[n].Escena == Escena.Anadir) texto.Text = "¡Eso es! Ya está en el grupo. Con Mayús y Ctrl, sustituye a la que haya en ese hueco.";
        };
        Closed += (_, _) => { demo.Escenario.Dispose(); app.TutorialVisto(); };
        Poner(0);
    }

    void Poner(int i)
    {
        n = i;
        var p = pasos[n];
        titulo.Text = p.Titulo;
        texto.Text = p.Texto;
        paso.Text = $"{n + 1} de {pasos.Length}";
        bool ultimo = n == pasos.Length - 1;
        formas.Visibility = p.Escena == Escena.Formas ? Visibility.Visible : Visibility.Collapsed;
        inicio.Visibility = ultimo ? Visibility.Visible : Visibility.Collapsed;
        atras.Visibility = n > 0 ? Visibility.Visible : Visibility.Hidden;
        saltar.Visibility = ultimo ? Visibility.Hidden : Visibility.Visible;
        siguiente.Content = ultimo ? "Empezar" : "Siguiente";
        demo.Poner(p.Escena);
    }

    void AlSeguir(object o, RoutedEventArgs e) { if (n == pasos.Length - 1) Close(); else Poner(n + 1); }
    void AlVolver(object o, RoutedEventArgs e) => Poner(n - 1);
    void AlSaltar(object o, RoutedEventArgs e) => Close();
}
