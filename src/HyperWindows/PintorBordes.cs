using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using HyperWindows.Nucleo.Bordes;

namespace HyperWindows;

/// <summary>Los bordes de un grupo, listos para copiarlos a la pantalla. Lo usan la plancha de fondo y la vista previa de los ajustes.</summary>
internal sealed class PintorBordes
{
    readonly List<(Tinta Tinta, Tramo Tramo, int[] Pixeles)> partes = [];
    readonly List<Tinta> tintas = [];
    readonly List<(int De, int A, Rectangle Zona)> solapes = [];

    /// <summary>Cambia los bordes que se dibujan.</summary>
    public void Poner(IEnumerable<Cinta?> cintas, EstiloBorde estilo)
    {
        partes.Clear();
        tintas.Clear();
        solapes.Clear();
        foreach (var c in cintas.OfType<Cinta>())
        {
            var t = new Tinta(estilo, c);
            tintas.Add(t);
            partes.AddRange(c.Tramos.Select(x => (t, x, new int[x.Zona.Width * x.Zona.Height])));
        }

        for (int i = 0; i < partes.Count; i++)
        {
            for (int j = i + 1; j < partes.Count; j++)
            {
                if (partes[i].Tramo.Zona.IntersectsWith(partes[j].Tramo.Zona))
                {
                    solapes.Add((j, i, Rectangle.Intersect(partes[i].Tramo.Zona, partes[j].Tramo.Zona)));
                }
            }
        }

        Avanzar(0);
    }

    /// <summary>Calcula cómo se ven en ese momento de la animación.</summary>
    public void Avanzar(double segundos)
    {
        foreach (var t in tintas)
        {
            t.Poner(segundos);
        }

        foreach (var (tinta, tramo, pixeles) in partes)
        {
            tinta.Pintar(tramo, pixeles);
        }

        foreach (var (de, a, zona) in solapes)
        {
            Calcar(partes[de], partes[a], zona);
        }
    }

    /// <summary>Donde dos trozos se pisan, los dos llevan el dibujo del de encima: al animar no parpadea.</summary>
    static void Calcar((Tinta Tinta, Tramo Tramo, int[] Pixeles) de, (Tinta Tinta, Tramo Tramo, int[] Pixeles) a, Rectangle zona)
    {
        Rectangle d = de.Tramo.Zona, z = a.Tramo.Zona;
        for (int y = zona.Top; y < zona.Bottom; y++)
        {
            for (int x = zona.Left; x < zona.Right; x++)
            {
                int c = de.Pixeles[((y - d.Y) * d.Width) + x - d.X];
                if (!Transparente(c))
                {
                    a.Pixeles[((y - z.Y) * z.Width) + x - z.X] = c;
                }
            }
        }
    }

    /// <summary>Los copia al dibujo de una ventana. Lo que quede fuera de su forma no se ve.</summary>
    public void Pintar(Graphics g)
    {
        nint dc = g.GetHdc();
        try
        {
            foreach (var (_, t, pixeles) in partes)
            {
                var c = new Cabecera { Bytes = 40, Ancho = t.Zona.Width, Alto = -t.Zona.Height, Planos = 1, Bits = 32 };
                _ = SetDIBitsToDevice(dc, t.Zona.X, t.Zona.Y, (uint)t.Zona.Width, (uint)t.Zona.Height, 0, 0, 0, (uint)t.Zona.Height, pixeles, ref c, 0);
            }
        }
        finally
        {
            g.ReleaseHdc(dc);
        }
    }

    /// <summary>Los copia a una imagen de 32 bits, sin tocar el interior de las ventanas.</summary>
    public void Pintar(Span<int> imagen, Size tamano)
    {
        foreach (var (_, t, pixeles) in partes)
        {
            for (int i = 0; i < pixeles.Length; i++)
            {
                int x = t.Zona.X + (i % t.Zona.Width), y = t.Zona.Y + (i / t.Zona.Width);
                if (!Transparente(pixeles[i]) && (uint)x < (uint)tamano.Width && (uint)y < (uint)tamano.Height)
                {
                    imagen[(y * tamano.Width) + x] = pixeles[i];
                }
            }
        }
    }

    static bool Transparente(int color) => (uint)color >> 24 == 0;

    /// <summary>Quita de <paramref name="forma"/> el interior de la ventana: lo que el borde deja ver.</summary>
    public static void QuitarInterior(Region forma, Cinta c)
    {
        using var camino = new GraphicsPath();
        camino.AddPolygon([.. c.Interior]);
        using var interior = new Region(camino);
        foreach (var e in c.Esquinas)
        {
            interior.Exclude(e);
        }

        using var tiras = new GraphicsPath { FillMode = FillMode.Winding };
        if (c.Tiras.Count > 0)
        {
            tiras.AddRectangles([.. c.Tiras]);
            interior.Union(tiras);
        }

        forma.Exclude(interior);
    }

    [StructLayout(LayoutKind.Sequential)]
    struct Cabecera
    {
        public int Bytes, Ancho, Alto;
        public short Planos, Bits;
        public int Compresion, Tamano, X, Y, Usados, Importantes;
    }

    [DllImport("gdi32.dll")]
    static extern int SetDIBitsToDevice(nint dc, int x, int y, uint w, uint h, int ox, int oy, uint linea, uint lineas, int[] bits, ref Cabecera c, uint uso);
}
