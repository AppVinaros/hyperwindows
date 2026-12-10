using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using HyperWindows;
using HyperWindows.Nucleo.Geometria;

/// Saca a imágenes las animaciones del tutorial, para el README. Uso: Animaciones carpeta (ver gif.py).
static class Animaciones
{
    const int Ancho = 880, Alto = 495, Paso = 50;
    static readonly List<(BitmapSource Foto, long Ms)> fotos = [];

    static void Bombear(Func<bool> hasta, Action? cada)
    {
        var marco = new DispatcherFrame();
        var t = new DispatcherTimer(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(Paso) };
        t.Tick += (_, _) => { if (hasta()) { t.Stop(); marco.Continue = false; } else cada?.Invoke(); };
        t.Start();
        Dispatcher.PushFrame(marco);
    }

    static void Grabar(string carpeta, string nombre, Escenario e, Func<bool> hasta)
    {
        fotos.Clear();
        var reloj = Stopwatch.StartNew();
        Bombear(hasta, () =>
        {
            var b = new RenderTargetBitmap(Ancho, Alto, 96, 96, PixelFormats.Pbgra32);
            b.Render(e);
            b.Freeze();
            fotos.Add((b, reloj.ElapsedMilliseconds));
        });
        long fin = reloj.ElapsedMilliseconds;
        var dir = Directory.CreateDirectory(Path.Combine(carpeta, nombre)).FullName;
        for (int i = 0; i < fotos.Count; i++)
        {
            var png = new PngBitmapEncoder();
            png.Frames.Add(BitmapFrame.Create(fotos[i].Foto));
            using var s = File.Create(Path.Combine(dir, $"{i:000}-{(i + 1 < fotos.Count ? fotos[i + 1].Ms : fin) - fotos[i].Ms}.png"));
            png.Save(s);
        }
        Console.WriteLine($"{nombre}: {fotos.Count} fotos, {fin} ms");
    }

    [STAThread]
    static void Main(string[] a)
    {
        var e = new Escenario { Width = Ancho, Height = Alto };
        new Window { Content = e, SizeToContent = SizeToContent.WidthAndHeight, WindowStyle = WindowStyle.None, ShowActivated = false }.Show();
        int vueltas = 0;
        e.PasoCambiado += i => { if (i == 0) vueltas++; };
        Func<bool> Tras(int ms) { var r = Stopwatch.StartNew(); return () => r.ElapsedMilliseconds >= ms; }

        e.Poner(Escena.Llegada);
        Bombear(Tras(3900), null); // empieza con la central puesta
        Grabar(a[0], "adaptar", e, Tras(4700));
        foreach (var (escena, nombre) in new[] { (Escena.Arrastrar, "arrastrar"), (Escena.Mayus, "mayus"), (Escena.Panel, "maximizar") })
        {
            vueltas = 0;
            e.Poner(escena);
            Bombear(() => vueltas >= 2, null); // la segunda vuelta enlaza con la siguiente
            Grabar(a[0], nombre, e, () => vueltas >= 3);
        }
        e.Poner(Escena.Formas);
        Bombear(Tras(1000), null);
        var reloj = Stopwatch.StartNew();
        Modo[] modos = [Modo.EnL, Modo.Molinete, Modo.Columnas];
        Grabar(a[0], "distribuciones", e, () => { e.Modo = modos[reloj.ElapsedMilliseconds / 1800 % 3]; return reloj.ElapsedMilliseconds >= 5400; });
        Environment.Exit(0);
    }
}
