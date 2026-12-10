using System.Windows;
using HyperWindows.Nucleo.Actualizaciones;
using HyperWindows.Nucleo.Configuracion;

namespace HyperWindows;

/// <summary>Tarjeta de «Acerca de»: comprobar si hay versión nueva, instalarla y elegir si se busca sola.</summary>
internal sealed partial class TarjetaActualizacion : System.Windows.Controls.UserControl
{
    IAplicacion? app;
    VersionPublicada? nueva;
    bool pintando;

    public TarjetaActualizacion() => InitializeComponent();

    /// <summary>Se llama una vez, al crear la ventana.</summary>
    public void Preparar(IAplicacion a)
    {
        app = a;
        buscar.Click += (_, _) =>
        {
            if (!pintando)
            {
                app.Cambiar(app.Ajustes with { BuscarActualizaciones = buscar.IsChecked == true });
            }
        };
        PintarActualizacion(a.Actualizaciones.Nueva is { } v ? new Comprobacion(Situacion.Nueva, v) : null);
    }

    /// <summary>Pone la casilla al día con los ajustes.</summary>
    public void Pintar(Ajustes a)
    {
        pintando = true;
        buscar.IsChecked = a.BuscarActualizaciones;
        pintando = false;
    }

    async void AlComprobar(object o, RoutedEventArgs e)
    {
        comprobar.IsEnabled = false;
        if (nueva is { } v)
        {
            comprobar.Content = "Descargando…";
            actualizacionNota.Text = $"Descargando la versión {LectorVersiones.Texto(v.Numero)}. Puede tardar un poco.";
            var r = await app!.Actualizaciones.Instalar(v).ConfigureAwait(true);
            actualizacionNota.Text = r.Mensaje;
            comprobar.Content = r.Instalando ? "Instalando…" : $"Actualizar a la {LectorVersiones.Texto(v.Numero)}";
            comprobar.IsEnabled = !r.Instalando;
            return;
        }

        comprobar.Content = "Comprobando…";
        PintarActualizacion(await app!.Actualizaciones.Comprobar().ConfigureAwait(true));
        comprobar.IsEnabled = true;
    }

    void PintarActualizacion(Comprobacion? c)
    {
        nueva = c is { Situacion: Situacion.Nueva } ? c.Version : null;
        var texto = nueva == null ? "" : LectorVersiones.Texto(nueva.Numero);
        (actualizacionNota.Text, comprobar.Content) = c?.Situacion switch
        {
            Situacion.Nueva => ($"Hay una versión nueva: la {texto}. Al actualizar, HyperWindows se cierra un momento y vuelve a abrirse con tus ajustes.", $"Actualizar a la {texto}"),
            Situacion.AlDia => ("Tienes la última versión.", "Comprobar actualizaciones"),
            Situacion.NoSeSabe => ("No se ha podido comprobar. Mira tu conexión a internet y prueba otra vez.", "Comprobar actualizaciones"),
            _ => ("Mira en GitHub si hay una versión nueva.", "Comprobar actualizaciones"),
        };
        novedades.Visibility = nueva == null ? Visibility.Collapsed : Visibility.Visible;
        enlaceNovedades.NavigateUri = nueva?.Pagina;
    }

    void AlAbrirWeb(object o, System.Windows.Navigation.RequestNavigateEventArgs e)
    {
        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true })?.Dispose();
        e.Handled = true;
    }
}
