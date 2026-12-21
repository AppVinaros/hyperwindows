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
            (Escena.Llegada, "Te damos la bienvenida", "Pon una ventana en cada esquina y otra en el centro. Las de detrás se adaptan solas a su forma, para que no pierdas ninguna de vista."),
            (Escena.Arrastrar, "Arrastra y suelta", "Al mover una ventana se ilumina el hueco donde va a caer. Si está ocupado, las dos se cambian el sitio. Pruébalo aquí arriba: coge cualquiera y llévala a otro hueco."),
            (Escena.Mayus, "Añade otra ventana", "Con menos de cuatro alrededor, arrastra la nueva a un hueco y el grupo crece. Si ya está completo, como aquí arriba, mantén pulsada Mayús mientras la arrastras para que sustituya a otra. Pruébalo con «Notas»."),
            (Escena.Formas, "Elige tu forma", "Hay tres maneras de repartir la pantalla. Cámbialas y quédate con la que más te guste."),
            (Escena.Panel, "O sin arrastrar", "Deja el ratón sobre el botón de maximizar de una ventana y pulsa en el dibujo el hueco que quieras."),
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
            if (pasos[n].Escena == Escena.Arrastrar) texto.Text = "¡Eso es! Con tus ventanas funciona igual. Si mantienes Ctrl, la central se queda justo donde la sueltes.";
            if (pasos[n].Escena == Escena.Mayus) texto.Text = "¡Eso es! Ya está en el grupo: a partir de ahora puedes moverla de hueco sin Mayús.";
        };
        demo.Escenario.FaltaMayus += () => texto.Text = "Faltaba Mayús: con el grupo completo, sin ella la ventana se queda donde la sueltas. Arrástrala otra vez con la tecla pulsada y no la sueltes hasta el final.";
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
