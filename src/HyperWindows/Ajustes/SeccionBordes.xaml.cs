using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using HyperWindows.Nucleo.Bordes;
using HyperWindows.Nucleo.Configuracion;
using Boton = System.Windows.Controls.Button;
using Pincel = System.Windows.Media.Brush;

namespace HyperWindows;

/// <summary>Sección «Bordes» de los ajustes: dibujo, colores, forma y movimiento, con una vista previa hecha con el mismo pintor que las ventanas.</summary>
internal sealed partial class SeccionBordes : System.Windows.Controls.UserControl
{
    const string BlancoDeSerie = "#FFFFFF";

    static readonly (Trazo Trazo, string Nombre)[] DeCasa =
    [
        (Trazo.Liso, "Continuo"), (Trazo.Doble, "Doble"), (Trazo.Rayas, "Rayas"), (Trazo.Puntos, "Puntos"),
        (Trazo.Degradado, "Degradado"), (Trazo.Diagonales, "Diagonales"), (Trazo.Cuadros, "Cuadros"), (Trazo.Zigzag, "Zigzag"),
    ];

    readonly List<(System.Windows.Controls.RadioButton Boton, LienzoBordes Lienzo, TextBlock Texto)> opciones = [];
    readonly Boton crear = new() { Content = Nuevo(), Margin = new Thickness(4), HorizontalAlignment = System.Windows.HorizontalAlignment.Stretch, VerticalAlignment = VerticalAlignment.Stretch };
    IAplicacion? app;
    bool pintando;
    int elegido;

    public SeccionBordes()
    {
        InitializeComponent();
        AutomationProperties.SetName(crear, "Crear patrón");
        lista.ScrollChanged += (_, _) => linea.Visibility = lista.VerticalOffset > 0 ? Visibility.Visible : Visibility.Hidden;
    }

    static StackPanel Nuevo()
    {
        var mas = new TextBlock { Text = "\uE710", FontSize = 18, HorizontalAlignment = System.Windows.HorizontalAlignment.Center };
        mas.SetResourceReference(TextBlock.FontFamilyProperty, "SymbolThemeFontFamily");
        return new StackPanel { Children = { mas, new TextBlock { Text = "Crear patrón", Margin = new Thickness(0, 8, 0, 0) } } };
    }

    /// <summary>Una fila que ahora no hace nada se ve apagada entera, no solo su control.</summary>
    static void Encender(UIElement fila, bool si) => (fila.IsEnabled, fila.Opacity) = (si, si ? 1 : 0.5);

    /// <summary>Se llama una vez, al crear la ventana.</summary>
    public void Preparar(IAplicacion a)
    {
        app = a;
        crear.Click += (_, _) => Crear();
        borrar.Click += (_, _) => Cambiar(x => x.SinPatron(elegido));
        editor.Cambiado += AlPintarCelda;
        nombre.TextChanged += (_, _) => Cambiar(x => x.ConNombre(elegido, nombre.Text));
        foreach (var (b, t) in new[] { (tinta0, 0), (tinta1, 1), (tinta2, 2) })
        {
            b.Checked += (_, _) => editor.Tinta = t;
        }

        EnlazarColores();
        EnlazarForma();
        deSerie.Click += (_, _) => Cambiar(x => x.ConAspectoDeSerie());
    }

    void EnlazarColores()
    {
        contorno.SelectionChanged += (_, _) => AlElegirContorno();
        Pedir(colorContorno, ColorDeAhora, (x, c) => x with { Contorno = Contorno.Propio, ColorContorno = c });
        Pedir(colorSegundo, x => x.ColorSegundo ?? BlancoDeSerie, (x, c) => x with { ColorSegundo = c });
        Pedir(colorSeparacion, SelectorColor.Separacion, (x, c) => x with { ColorSeparacion = c });
        Pedir(colorBarra, SelectorColor.Barra, (x, c) => x with { ColorBarra = c });
        serieSegundo.Click += (_, _) => Cambiar(x => x with { ColorSegundo = null });
        serieSeparacion.Click += (_, _) => Cambiar(x => x with { ColorSeparacion = null });
        serieBarra.Click += (_, _) => Cambiar(x => x with { ColorBarra = null });
    }

    void EnlazarForma()
    {
        grosor.ValueChanged += (_, _) => Cambiar(x => x with { Grosor = (int)grosor.Value });
        radio.ValueChanged += (_, _) => Cambiar(x => x with { Radio = (int)radio.Value });
        separacion.ValueChanged += (_, _) => Cambiar(x => x with { Separacion = (int)separacion.Value });
        velocidad.ValueChanged += (_, _) => Cambiar(x => x with { Velocidad = (int)velocidad.Value });
        esquinas.Click += (_, _) => Cambiar(x => x with { ContornoEsquinas = esquinas.IsChecked == true });
        central.Click += (_, _) => Cambiar(x => x with { ContornoCentral = central.IsChecked == true });
        animacion.SelectionChanged += (_, _) => Cambiar(x => x with { Animacion = (Animacion)animacion.SelectedIndex });
    }

    void Pedir(Boton b, Func<Ajustes, string> actual, Func<Ajustes, string, Ajustes> poner) => b.Click += (_, _) =>
    {
        if (SelectorColor.Pedir(actual(app!.Ajustes)) is { } c)
        {
            Cambiar(x => poner(x, c));
        }
    };

    void Cambiar(Func<Ajustes, Ajustes> f)
    {
        if (!pintando)
        {
            app!.Cambiar(f(app.Ajustes));
        }
    }

    /// <summary>«Otro color…» pide el color la primera vez; luego se cambia con la muestra de al lado.</summary>
    void AlElegirContorno()
    {
        if (pintando)
        {
            return;
        }

        var c = (Contorno)contorno.SelectedIndex;
        if (c == Contorno.Propio && SelectorColor.Pedir(app!.Ajustes.ColorContorno) is { } hex)
        {
            Cambiar(a => a with { ColorContorno = hex, Contorno = c });
        }
        else if (c != Contorno.Propio)
        {
            Cambiar(a => a with { Contorno = c });
        }

        Pintar(app!.Ajustes); // si ha cancelado el color, el desplegable vuelve a lo que había
    }

    // ---- patrones propios

    /// <summary>Uno nuevo, listo para pintar encima. Si el último sigue sin tocar, se vuelve a ese.</summary>
    void Crear()
    {
        int sinTocar = app!.Ajustes.Patrones.ToList().IndexOf(Patron.DeSerie);
        elegido = sinTocar >= 0 ? sinTocar : app.Ajustes.Patrones.Count;
        Cambiar(a => sinTocar >= 0 ? a.ConPatron(sinTocar, Patron.DeSerie) : a.ConPatronNuevo(Patron.DeSerie));
        edicion.UpdateLayout();
        edicion.BringIntoView();
    }

    void AlPintarCelda(string celdas) => Cambiar(a =>
    {
        // Pintar con el segundo color sin haberlo elegido no se vería.
        var b = editor.Tinta == 2 && a.ColorSegundo == null ? a with { ColorSegundo = BlancoDeSerie } : a;
        return b.ConPatron(elegido, celdas);
    });

    void Usar(int cual)
    {
        if (cual < DeCasa.Length)
        {
            Cambiar(a => a.ConTrazo(DeCasa[cual].Trazo));
            return;
        }

        elegido = cual - DeCasa.Length;
        Cambiar(a => a.ConPatron(elegido, Patron.Celdas(a.Patrones[elegido])));
    }

    /// <summary>Cómo se llama un patrón propio mientras no tenga nombre.</summary>
    static string DeSerie(int propio) => string.Create(CultureInfo.CurrentCulture, $"Propio {propio + 1}");

    void PintarNombres(Ajustes a)
    {
        for (int i = 0; i < opciones.Count; i++)
        {
            int propio = i - DeCasa.Length;
            string n = propio < 0 ? DeCasa[i].Nombre : Patron.Nombre(a.Patrones[propio]);
            n = n.Length > 0 ? n : DeSerie(propio);
            opciones[i].Texto.Text = n;
            opciones[i].Boton.ToolTip = propio < 0 ? null : n; // si es largo, en la galería no cabe
            AutomationProperties.SetName(opciones[i].Boton, n);
        }

        string suyo = Patron.Nombre(a.Patrones.ElementAtOrDefault(elegido) ?? "");
        if (Patron.LimpiarNombre(nombre.Text) != suyo)
        {
            nombre.Text = suyo; // si solo cambian los espacios, está a medio escribir
        }

        sinNombre.Text = DeSerie(elegido);
        sinNombre.Visibility = nombre.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <summary>Los dibujos de casa, los del usuario y el botón de crear otro. Solo se rehace si cambia el número.</summary>
    void PonerGaleria(int propios)
    {
        if (opciones.Count == DeCasa.Length + propios)
        {
            return;
        }

        galeria.Children.Clear();
        opciones.Clear();
        for (int i = 0; i < DeCasa.Length + propios; i++)
        {
            int cual = i;
            var lienzo = new LienzoBordes { Height = 48 };
            var texto = new TextBlock { Margin = new Thickness(0, 8, 0, 0), TextTrimming = TextTrimming.CharacterEllipsis };
            var b = new System.Windows.Controls.RadioButton { GroupName = "dibujo", Margin = new Thickness(4), Content = new StackPanel { Children = { lienzo, texto } } };
            b.SetResourceReference(StyleProperty, "Opcion");
            b.Checked += (_, _) =>
            {
                if (!pintando)
                {
                    Usar(cual);
                }
            };
            galeria.Children.Add(b);
            opciones.Add((b, lienzo, texto));
        }

        if (propios < Patron.Maximo)
        {
            galeria.Children.Add(crear);
        }
    }

    // ---- al día con los ajustes

    /// <summary>Pone todos los controles al día.</summary>
    public void Pintar(Ajustes a)
    {
        pintando = true;
        var e = app!.Borde;
        vista.Poner(e, a.Separacion);
        PintarDibujos(a, e);
        PintarColores(a);
        PintarForma(a);
        PintarMovimiento(a, e);
        pintando = false;
    }

    void PintarDibujos(Ajustes a, EstiloBorde e)
    {
        PonerGaleria(a.Patrones.Count);
        var celdas = a.Patrones.Select(Patron.Celdas).ToList();
        if (celdas.ElementAtOrDefault(elegido) != a.Patron)
        {
            elegido = Math.Max(0, celdas.IndexOf(a.Patron));
        }

        PintarNombres(a);
        bool propio = a.Trazo == Trazo.Propio && celdas.Contains(a.Patron);
        int marcado = propio ? DeCasa.Length + elegido : Array.FindIndex(DeCasa, d => d.Trazo == a.Trazo);
        var muestra = e with { Animacion = Animacion.Ninguna, Grosor = 8, Radio = 8 };
        EstiloBorde[] muestras = [.. DeCasa.Select(d => muestra with { Trazo = d.Trazo }), .. celdas.Select(p => muestra with { Trazo = Trazo.Propio, Patron = p })];
        for (int i = 0; i < opciones.Count; i++)
        {
            opciones[i].Lienzo.Poner(muestras[i], 0);
            opciones[i].Boton.IsChecked = i == marcado;
        }

        Encender(galeria, e.Linea != null);
        edicion.Visibility = propio && galeria.IsEnabled ? Visibility.Visible : Visibility.Collapsed;
        editor.Poner(a.Patron, [Solido(e.Fondo), Solido(e.Linea ?? e.Fondo), Solido(e.Segundo ?? ColorHex.Valor(BlancoDeSerie))]);
    }

    static SolidColorBrush Solido(int c) => new SolidColorBrush(System.Windows.Media.Color.FromRgb((byte)(c >> 16), (byte)(c >> 8), (byte)c));

    void PintarColores(Ajustes a)
    {
        contorno.SelectedIndex = (int)a.Contorno;
        SelectorColor.Muestra(colorContorno, ColorDeAhora(a));
        SelectorColor.Muestra(colorSegundo, a.ColorSegundo ?? SelectorColor.Separacion(a));
        SelectorColor.Muestra(colorSeparacion, SelectorColor.Separacion(a));
        SelectorColor.Muestra(colorBarra, SelectorColor.Barra(a));
        serieSegundo.IsEnabled = a.ColorSegundo != null;
        serieSeparacion.IsEnabled = a.ColorSeparacion != null;
        serieBarra.IsEnabled = a.ColorBarra != null;
        Encender(filaSegundo, a.Contorno != Contorno.Ninguno && a.Trazo != Trazo.Liso);
    }

    void PintarForma(Ajustes a)
    {
        bool hay = a.Contorno != Contorno.Ninguno;
        (grosor.Value, radio.Value, separacion.Value) = (a.Grosor, a.Radio, a.Separacion);
        (grosorTexto.Text, radioTexto.Text, separacionTexto.Text) = (Pixeles(a.Grosor), Pixeles(a.Radio), Pixeles(a.Separacion));
        int tapa = a.Grosor - (a.Separacion / 2);
        grosorNota.Text = string.Create(CultureInfo.CurrentCulture, $"Con esta separación, tapa {tapa} px del filo de las ventanas.");
        grosorNota.Visibility = hay && tapa > 0 ? Visibility.Visible : Visibility.Collapsed;
        esquinas.IsChecked = a.ContornoEsquinas;
        esquinas.IsEnabled = hay;
        central.IsChecked = a.ContornoCentral;
        central.Tag = a.Separacion < 2 ? "Necesita al menos 2 px de separación." : null;
        central.IsEnabled = hay; // el interruptor ya se apaga entero solo
        Encender(filaGrosor, hay);
    }

    /// <summary>El color con el que se ve el borde; sin borde, el último que se eligió.</summary>
    static string ColorDeAhora(Ajustes a) => a.Contorno == Contorno.Ninguno ? a.ColorContorno : SelectorColor.Hex(Apariencia.ColorDe(a.Contorno, a.ColorContorno));

    static string Pixeles(int n) => string.Create(CultureInfo.CurrentCulture, $"{n} px");

    void PintarMovimiento(Ajustes a, EstiloBorde e)
    {
        animacion.SelectedIndex = (int)a.Animacion;
        Encender(filaAnimacion, e.Linea != null);
        velocidad.Value = a.Velocidad;
        Encender(filaVelocidad, e.SeMueve);
        velocidadTexto.Text = a.Velocidad.ToString(CultureInfo.CurrentCulture);
        animacionNota.Text = NotaDeMovimiento(a, e);
        animacionNota.Visibility = animacionNota.Text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    static string NotaDeMovimiento(Ajustes a, EstiloBorde e)
    {
        if (a.Animacion == Animacion.Ninguna || e.Linea == null)
        {
            return "";
        }

        return !SystemParameters.ClientAreaAnimation ? "Windows tiene apagados los efectos de animación: el borde se queda quieto."
            : !e.SeMueve ? "En un borde continuo no se nota. Elige otro dibujo."
            : "";
    }
}
