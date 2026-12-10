using System.Windows;
using System.Windows.Input;
using HyperWindows.Nucleo.Juego;

namespace HyperWindows;

/// <summary>Cabecera de «Acerca de»: el icono, el nombre y la versión.</summary>
internal sealed partial class CabeceraAcercaDe : System.Windows.Controls.UserControl
{
    readonly ToquesSeguidos toques = new();

    public CabeceraAcercaDe()
    {
        InitializeComponent();
        version.Text = "Versión " + typeof(Programa).Assembly.GetName().Version!.ToString(3);
    }

    /// <summary>La aplicación, para guardar la mejor marca del juego.</summary>
    public IAplicacion? App { get; set; }

    // Sorpresa: cinco toques seguidos en el icono abren un juego. Sin cursor de mano ni pista, para que quede escondido.
    void AlTocarIcono(object o, MouseButtonEventArgs e)
    {
        if (toques.Tocar(Environment.TickCount64) && App != null)
        {
            new JuegoOculto(App) { Owner = Window.GetWindow(this) }.Show();
        }
    }
}
