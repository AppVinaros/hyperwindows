using System.Windows;
using System.Windows.Media;
using HyperWindows.Nucleo.Geometria;
using static HyperWindows.Nucleo.Geometria.Rectangulos;
using R = System.Drawing.Rectangle;
namespace HyperWindows;

/// Dibujo a escala de una pantalla con la distribución, hecho con la misma geometría que coloca las ventanas de verdad.
internal sealed class Maqueta : FrameworkElement
{
    static DependencyProperty Prop<T>(string n, T v) =>
        DependencyProperty.Register(n, typeof(T), typeof(Maqueta), new FrameworkPropertyMetadata(v, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty ModoProperty = Prop("Modo", Modo.EnL), HuecoProperty = Prop("Hueco", 8),
        PiezaProperty = Prop<System.Windows.Media.Brush?>("Pieza", null), LineaProperty = Prop<System.Windows.Media.Brush?>("Linea", null);
    public Modo Modo { get => (Modo)GetValue(ModoProperty); set => SetValue(ModoProperty, value); }
    public int Hueco { get => (int)GetValue(HuecoProperty); set => SetValue(HuecoProperty, value); }
    public System.Windows.Media.Brush? Pieza { get => (System.Windows.Media.Brush?)GetValue(PiezaProperty); set => SetValue(PiezaProperty, value); }
    public System.Windows.Media.Brush? Linea { get => (System.Windows.Media.Brush?)GetValue(LineaProperty); set => SetValue(LineaProperty, value); }

    static readonly System.Windows.Media.Brush Central = Congelar(new SolidColorBrush(System.Windows.Media.Color.FromRgb(255, 138, 31)));
    static System.Windows.Media.Brush Congelar(System.Windows.Media.Brush b) { b.Freeze(); return b; }

    protected override void OnRender(DrawingContext d)
    {
        if (ActualWidth < 10 || ActualHeight < 10) return;
        double k = ActualWidth / 1920;
        var area = new R(0, 0, 1920, (int)(ActualHeight / k));
        var c = Centro(area, CentroHabitual(area), Modo);
        double sep = Math.Max(Hueco, 0), radio = Math.Min(4, ActualWidth / 60);
        // A este tamaño, la separación real casi no se vería: se exagera.
        double extra = Math.Max(1, sep * k * 1.6);
        Rect Escala(R r, double m) => new(r.X * k + m, r.Y * k + m, Math.Max(0, r.Width * k - 2 * m), Math.Max(0, r.Height * k - 2 * m));
        var centro = Escala(c, 0);
        var mordisco = centro;
        mordisco.Inflate(extra, extra);
        var distribucion = new Distribucion { Separacion = Hueco };
        var lapiz = Linea == null ? null : new System.Windows.Media.Pen(Linea, 1.5);
        foreach (var e in Esquinas.Todas)
        {
            var r = Escala(distribucion.Region(e, area, c, Modo), extra / 2);
            Geometry g = new RectangleGeometry(r, radio, radio);
            if (Modo == Modo.EnL) g = new CombinedGeometry(GeometryCombineMode.Exclude, g, new RectangleGeometry(mordisco, radio, radio));
            d.DrawGeometry(Pieza, Modo == Modo.EnL ? lapiz : null, g);
        }
        d.DrawRoundedRectangle(Central, null, Modo == Modo.EnL ? centro : Escala(c, extra / 2), radio, radio);
    }
}
