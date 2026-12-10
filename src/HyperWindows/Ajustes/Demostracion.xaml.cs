using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
namespace HyperWindows;

/// Escritorio en miniatura con sus pasos debajo: se ve seguido o paso a paso. Sale en el tutorial y en los ajustes.
internal sealed partial class Demostracion : System.Windows.Controls.UserControl
{
    public Demostracion()
    {
        InitializeComponent();
        AltoEscenario = 340;
        SizeChanged += (_, _) => { bool estrecho = ActualWidth < 640; pasos.Columns = estrecho ? 2 : 0; pasos.Rows = estrecho ? 0 : 1; };
        escenario.PasoCambiado += i => { for (int k = 0; k < pasos.Children.Count; k++) AutomationProperties.SetItemStatus(pasos.Children[k], k == i ? "En curso" : ""); };
    }

    public Escenario Escenario => escenario;
    public double AltoEscenario { get => escenario.Height; set { escenario.Height = value; escenario.Width = value * 16 / 9; } }

    public void Poner(Escena e)
    {
        pasos.Children.Clear();
        var textos = Escenario.Pasos(e);
        for (int i = 0; i < textos.Length; i++)
        {
            int n = i;
            var b = new System.Windows.Controls.Button { Style = (Style)FindResource("Paso"), Tag = (i + 1).ToString(System.Globalization.CultureInfo.InvariantCulture), Content = textos[i] };
            AutomationProperties.SetName(b, $"Paso {i + 1}: {textos[i]}");
            b.Click += (_, _) => escenario.VerPaso(n);
            pasos.Children.Add(b);
        }
        fila.Visibility = textos.Length > 0 ? Visibility.Visible : Visibility.Hidden; // el sitio se guarda: nada salta al cambiar
        escenario.Poner(e);
    }

    void AlVerEntero(object o, RoutedEventArgs e) => escenario.VerEntero();
}
