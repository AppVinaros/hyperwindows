using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using HyperWindows.Nucleo.Juego;
using Imagen = System.Windows.Controls.Image;
using Lienzo = System.Windows.Controls.Canvas;
using Tecla = System.Windows.Input.KeyEventArgs;

namespace HyperWindows;

/// <summary>
/// La sorpresa de «Acerca de»: el icono en grande, latiendo. Al tocarlo gira y empieza «Cierra ventanas»:
/// hay que cerrar las ventanitas que suben antes de que lleguen arriba. Esc lo cierra.
/// </summary>
internal sealed class JuegoOculto : Window
{
    const double Ancho = 420, Alto = 560, TamIcono = 150;
    static readonly System.Windows.Media.Color[] Colores =
        [System.Windows.Media.Color.FromRgb(0, 120, 212), System.Windows.Media.Color.FromRgb(0, 153, 136), System.Windows.Media.Color.FromRgb(232, 128, 0), System.Windows.Media.Color.FromRgb(200, 60, 140)];

    readonly IAplicacion app;
    readonly Lienzo campo = new() { Width = Ancho, Height = Alto, ClipToBounds = true };
    readonly System.Windows.Shapes.Rectangle sombra = new() { Width = Ancho, Height = Alto, Fill = System.Windows.Media.Brushes.Black, Opacity = 0, IsHitTestVisible = false };
    readonly Imagen icono = new() { Width = TamIcono, Height = TamIcono, Source = new BitmapImage(new Uri("pack://application:,,,/HyperWindows;component/icono.png")), Cursor = System.Windows.Input.Cursors.Hand };
    readonly TextBlock marcador = new() { FontSize = 18, FontWeight = FontWeights.SemiBold, Margin = new Thickness(16, 12, 16, 0) };
    readonly TextBlock rotulo = new() { FontSize = 15, TextAlignment = TextAlignment.Center, Width = Ancho, TextWrapping = TextWrapping.Wrap };
    readonly Dictionary<int, Border> dibujadas = [];
    readonly Stopwatch reloj = new();
    CierraVentanas? juego;

    public JuegoOculto(IAplicacion app)
    {
        this.app = app;
        Title = "HyperWindows";
        SizeToContent = SizeToContent.WidthAndHeight;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ShowInTaskbar = false;
        campo.Background = new SolidColorBrush(Oscuro() ? System.Windows.Media.Color.FromRgb(32, 32, 32) : System.Windows.Media.Color.FromRgb(243, 243, 243));
        Content = campo;
        campo.Children.Add(sombra); // por encima de las ventanitas, por debajo del icono y los textos
        PrepararIcono();
        Lienzo.SetTop(rotulo, (Alto / 2) + (TamIcono / 2) + 24);
        campo.Children.Add(rotulo);
        campo.Children.Add(marcador);
        campo.MouseLeftButtonDown += AlPulsar;
        KeyDown += (_, e) => Escape(e);
        Closed += (_, _) => Parar();
        Oscurecer(false);
        Pintar();
    }

    void PrepararIcono()
    {
        icono.RenderTransformOrigin = new System.Windows.Point(0.5, 0.5);
        icono.RenderTransform = new TransformGroup { Children = [new ScaleTransform(), new RotateTransform()] };
        Lienzo.SetLeft(icono, (Ancho - TamIcono) / 2);
        Lienzo.SetTop(icono, (Alto - TamIcono) / 2);
        icono.MouseLeftButtonDown += (_, e) => { e.Handled = true; Empezar(); };
        campo.Children.Add(icono);
        var latido = new DoubleAnimation(1, 1.08, TimeSpan.FromMilliseconds(700)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever, EasingFunction = new SineEase() };
        var escala = (ScaleTransform)((TransformGroup)icono.RenderTransform).Children[0];
        escala.BeginAnimation(ScaleTransform.ScaleXProperty, latido);
        escala.BeginAnimation(ScaleTransform.ScaleYProperty, latido);
    }

    /// <summary>¿Usa Windows el modo oscuro en las aplicaciones?</summary>
    static bool Oscuro() =>
        Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1) is 0;

    void Escape(Tecla e)
    {
        if (e.Key == Key.Escape)
        {
            Close();
        }
    }

    /// <summary>El icono gira, se aparta y empieza una partida.</summary>
    void Empezar()
    {
        var giro = (RotateTransform)((TransformGroup)icono.RenderTransform).Children[1];
        giro.BeginAnimation(RotateTransform.AngleProperty, new DoubleAnimation(0, 360, TimeSpan.FromMilliseconds(450)) { EasingFunction = new CubicEase() });
        icono.BeginAnimation(OpacityProperty, new DoubleAnimation(0, TimeSpan.FromMilliseconds(450)));
        icono.IsHitTestVisible = false;
        rotulo.Text = "";
        Oscurecer(false);
        foreach (var b in dibujadas.Values)
        {
            campo.Children.Remove(b);
        }

        dibujadas.Clear();
        juego = new CierraVentanas(new System.Drawing.SizeF((float)Ancho, (float)Alto), Random.Shared.NextDouble);
        reloj.Restart();
        CompositionTarget.Rendering -= AlDibujar;
        CompositionTarget.Rendering += AlDibujar;
    }

    void AlDibujar(object? o, EventArgs e)
    {
        if (juego == null)
        {
            return;
        }

        double s = Math.Min(reloj.Elapsed.TotalSeconds, 0.05); // si la ventana se para un momento, no saltan de golpe
        reloj.Restart();
        juego.Avanzar(s);
        Colocar(juego);
        Pintar();
        if (juego.Terminado)
        {
            Acabar(juego.Puntos);
        }
    }

    void AlPulsar(object o, MouseButtonEventArgs e)
    {
        var p = e.GetPosition(campo);
        if (juego?.Pulsar(new System.Drawing.PointF((float)p.X, (float)p.Y)) == true)
        {
            Colocar(juego);
            Pintar();
        }
    }

    /// <summary>Lleva cada ventanita a su sitio, crea las nuevas y quita las que ya no están.</summary>
    void Colocar(CierraVentanas j)
    {
        var vivas = j.Burbujas.Select(b => b.Id).ToHashSet();
        foreach (var id in dibujadas.Keys.Where(id => !vivas.Contains(id)).ToList())
        {
            campo.Children.Remove(dibujadas[id]);
            dibujadas.Remove(id);
        }

        foreach (var b in j.Burbujas)
        {
            if (!dibujadas.TryGetValue(b.Id, out var v))
            {
                dibujadas[b.Id] = v = Ventanita(Colores[b.Color]);
                campo.Children.Insert(0, v); // por debajo del marcador
            }

            Lienzo.SetLeft(v, b.Sitio.X);
            Lienzo.SetTop(v, b.Sitio.Y);
        }
    }

    /// <summary>Una ventana en miniatura: barra de título de color con su ×.</summary>
    static Border Ventanita(System.Windows.Media.Color c)
    {
        var barra = new DockPanel { Background = new SolidColorBrush(c), Height = 16, LastChildFill = false };
        var cruz = new TextBlock { Text = "×", Foreground = System.Windows.Media.Brushes.White, FontSize = 13, Margin = new Thickness(0, -2, 5, 0) };
        DockPanel.SetDock(cruz, Dock.Right);
        barra.Children.Add(cruz);
        var cuerpo = new StackPanel();
        cuerpo.Children.Add(barra);
        return new Border
        {
            Width = CierraVentanas.Tamano.Width,
            Height = CierraVentanas.Tamano.Height,
            CornerRadius = new CornerRadius(6),
            BorderThickness = new Thickness(1),
            BorderBrush = new SolidColorBrush(c),
            Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(40, c.R, c.G, c.B)),
            Child = cuerpo,
            Cursor = System.Windows.Input.Cursors.Hand,
        };
    }

    void Pintar()
    {
        var vidas = juego == null ? "" : "   " + new string('●', CierraVentanas.Vidas - juego.Escapadas) + new string('○', juego.Escapadas);
        marcador.Text = juego == null ? $"Mejor: {app.Ajustes.MejorMarca}" : $"{juego.Puntos}{vidas}";
    }

    /// <summary>Fin de la partida: vuelve el icono, se guarda la mejor marca y se puede jugar otra vez.</summary>
    void Acabar(int puntos)
    {
        Parar();
        bool record = puntos > app.Ajustes.MejorMarca;
        if (record)
        {
            app.Cambiar(app.Ajustes with { MejorMarca = puntos });
        }

        rotulo.Text = (record ? $"¡Nueva mejor marca: {puntos}!" : $"{puntos} cerradas · Mejor: {app.Ajustes.MejorMarca}") + "\nToca el icono para jugar otra vez";
        icono.IsHitTestVisible = true;
        icono.BeginAnimation(OpacityProperty, new DoubleAnimation(1, TimeSpan.FromMilliseconds(300)));
        Oscurecer(true);
    }

    /// <summary>Al perder, la ventana se oscurece y los textos pasan a blanco; al volver a jugar, se aclara.</summary>
    void Oscurecer(bool si)
    {
        sombra.BeginAnimation(OpacityProperty, new DoubleAnimation(si ? 0.72 : 0, TimeSpan.FromMilliseconds(si ? 500 : 250)));
        foreach (var t in new[] { marcador, rotulo })
        {
            if (si)
            {
                t.Foreground = System.Windows.Media.Brushes.White;
            }
            else
            {
                t.SetResourceReference(TextBlock.ForegroundProperty, t == marcador ? "TextFillColorPrimaryBrush" : "TextFillColorSecondaryBrush");
            }
        }
    }

    void Parar()
    {
        CompositionTarget.Rendering -= AlDibujar;
        reloj.Stop();
    }
}
