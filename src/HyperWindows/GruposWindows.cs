using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using HyperWindows.Nucleo.Arranque;
using HyperWindows.Nucleo.Geometria;
using HyperWindows.Nucleo.Grupos;
using HyperWindows.Nucleo.Plataforma;
using HyperWindows.Plataforma;

namespace HyperWindows;

/// <summary>
/// Experimental: mete cada grupo completo también en un grupo de Windows, el que se ve al pasar el ratón por la barra de tareas.
/// Cuando un grupo se forma o cambia y se queda quieto, lanza un proceso aparte (<c>--acoplar</c>) que se lo pide a Windows.
/// </summary>
internal sealed class GruposWindows(IConsultaGrupos consulta, IPantallas pantallas, EstadoGrupos estado) : IDisposable
{
    const int Quieto = 2; // segundos sin cambios antes de acoplar, para no hacerlo a mitad de un arrastre

    readonly System.Windows.Forms.Timer reloj = new() { Interval = 1000 };
    readonly Dictionary<nint, string> hechos = [];               // central → huella ya acoplada
    readonly Dictionary<nint, (string Huella, int Veces)> vistos = [];
    Process? enCurso;
    bool preparado;

    /// <summary>Enciende o apaga la vigilancia (el ajuste experimental).</summary>
    public void Activar(bool si)
    {
        if (!preparado)
        {
            preparado = true;
            reloj.Tick += (_, _) => Revisar();
            estado.Acoplando = () => enCurso is { HasExited: false };
        }

        hechos.Clear();
        vistos.Clear();
        if (si)
        {
            reloj.Start();
        }
        else
        {
            reloj.Stop();
        }
    }

    void Revisar()
    {
        if (enCurso is { HasExited: false })
        {
            return;
        }

        enCurso?.Dispose();
        enCurso = null;
        var grupos = consulta.Grupos();
        foreach (var c in hechos.Keys.Except(grupos.Select(g => g.Centro)).ToList())
        {
            hechos.Remove(c);
            vistos.Remove(c);
        }

        foreach (var g in grupos)
        {
            if (Toca(g) is { } args)
            {
                Lanzar(args);
                return; // de uno en uno
            }
        }
    }

    /// <summary>Los argumentos para acoplar el grupo si ha cambiado y lleva un rato quieto; si no, null.</summary>
    IReadOnlyList<string>? Toca(GrupoVisible g)
    {
        var area = pantallas.De(Win32.Marco(g.Centro)).Area;
        var vecinas = g.Ventanas.Where(h => h != 0 && !Propia(h)).ToList();
        if (vecinas.Count < Sesion.EsquinasLlenas || vecinas.Append(g.Centro).Any(h => !Win32.IsWindow(h) || Win32.IsIconic(h)))
        {
            return null; // solo los grupos completos y a la vista
        }

        var acoples = AcopleWindows.De(vecinas.Append(g.Centro).Select(h => ((long)h, Win32.Marco(h))), area);
        var huella = AcopleWindows.Huella(area, acoples);
        if (hechos.GetValueOrDefault(g.Centro) == huella)
        {
            return null;
        }

        var (antes, veces) = vistos.GetValueOrDefault(g.Centro);
        vistos[g.Centro] = (huella, antes == huella ? veces + 1 : 1);
        if (vistos[g.Centro].Veces < Quieto)
        {
            return null;
        }

        hechos[g.Centro] = huella;
        return AcopleWindows.Argumentos(area, acoples);
    }

    static bool Propia(nint h)
    {
        _ = Win32.GetWindowThreadProcessId(h, out uint pid);
        return pid == Environment.ProcessId;
    }

    void Lanzar(IReadOnlyList<string> args)
    {
        try
        {
            enCurso = Process.Start(Environment.ProcessPath!, ["--acoplar", .. args]);
        }
        catch (Win32Exception)
        {
            reloj.Stop(); // sin poder lanzarlo no se insiste
        }
    }

    public void Dispose()
    {
        reloj.Dispose();
        enCurso?.Dispose();
    }
}

/// <summary>
/// El proceso aparte que le pide a Windows que acople las ventanas. Usa una función interna de Windows 11 sin documentar
/// (<c>WindowsUdk.UI.Shell.SnapLayoutManager</c>): si Windows la cambia y algo va mal, solo se cae este proceso.
/// </summary>
internal static class AcopladorWindows
{
    const string Clase = "WindowsUdk.UI.Shell.SnapLayoutManager";
    const int Intentos = 3, EsperaMs = 400, Holgura = 3;
    static readonly Guid Estaticos = new("3D7594B4-9974-547F-BD9A-9B404E98D699");
    static readonly Guid Estaticos2 = new("8AFD7659-7B86-5A2F-95FE-BD4DABEA8EB1");
    static readonly string Diario = Path.Join(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HyperWindows", "grupos-windows.log");

    [StructLayout(LayoutKind.Sequential)]
    struct RectF
    {
        public float X, Y, Ancho, Alto;

        public RectF(Rectangle r) => (X, Y, Ancho, Alto) = (r.X, r.Y, r.Width, r.Height);
    }

    [StructLayout(LayoutKind.Sequential)]
    struct Mensaje
    {
        public nint Ventana, Wparam, Lparam;
        public uint Numero, Hora;
        public int X, Y, Privado;
    }

    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    delegate int CrearPorArea(nint yo, ref RectF area, out nint gestor);

    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    delegate int Acoplar(nint yo, ulong ventana, ref RectF sitio, uint cuantos, ref RectF sitios);

    [DllImport("combase.dll")]
    static extern int RoGetActivationFactory(nint clase, ref Guid iid, out nint fabrica);

    [DllImport("combase.dll", CharSet = CharSet.Unicode)]
    static extern int WindowsCreateString(string texto, int largo, out nint cadena);

    [DllImport("combase.dll")]
    static extern int WindowsDeleteString(nint cadena);

    [DllImport("user32.dll")]
    static extern bool PeekMessageW(out Mensaje m, nint h, uint min, uint max, uint quitar);

    /// <summary>Acopla cada ventana y la deja después en su sitio exacto. Devuelve cuántas no se han podido acoplar.</summary>
    public static int Ejecutar(OrdenAcoplar o)
    {
        ArgumentNullException.ThrowIfNull(o);
        _ = WindowsCreateString(Clase, Clase.Length, out var clase);
        try
        {
            var iid = Estaticos;
            int hr = RoGetActivationFactory(clase, ref iid, out var fabrica);
            if (hr < 0)
            {
                Anotar($"Windows no tiene {Clase} (0x{hr:X8})");
                return o.Acoples.Count;
            }

            try
            {
                return ConFabrica(fabrica, o);
            }
            finally
            {
                Marshal.Release(fabrica);
            }
        }
        finally
        {
            _ = WindowsDeleteString(clase);
        }
    }

    static int ConFabrica(nint fabrica, OrdenAcoplar o)
    {
        var iid = Estaticos2;
        if (Marshal.QueryInterface(fabrica, in iid, out var estaticos2) < 0)
        {
            Anotar("esta versión de Windows no tiene CreateForWorkAreaRect");
            return o.Acoples.Count;
        }

        try
        {
            var area = new RectF(o.Area);
            int hr = Metodo<CrearPorArea>(estaticos2, 6)(estaticos2, ref area, out var gestor);
            if (hr < 0)
            {
                Anotar($"CreateForWorkAreaRect falla (0x{hr:X8})");
                return o.Acoples.Count;
            }

            try
            {
                return o.Acoples.Count(a => !Uno(gestor, a));
            }
            finally
            {
                Marshal.Release(gestor);
            }
        }
        finally
        {
            Marshal.Release(estaticos2);
        }
    }

    /// <summary>Acopla una ventana (reintenta: Windows a veces acepta y no lo hace) y la devuelve a su sitio exacto.</summary>
    static bool Uno(nint gestor, Acople a)
    {
        nint h = (nint)a.Ventana;
        var acoplar = Metodo<Acoplar>(gestor, 7);
        bool hecho = false;
        for (int i = 0; i < Intentos && !hecho; i++)
        {
            var zona = new RectF(a.Zona);
            int hr = acoplar(gestor, (ulong)a.Ventana, ref zona, 1, ref zona);
            hecho = hr >= 0 && Esperar(h, a.Zona);
            Anotar($"{h:X} {Win32.Titulo(h)} → {a.Zona}: intento {i + 1}, 0x{hr:X8}, {(hecho ? "acoplada" : "no")}");
        }

        Win32.Mover(h, a.Exacto);
        return hecho;
    }

    /// <summary>Windows termina de acoplar enviando un mensaje a este hilo: hay que dejar que llegue mientras se espera.</summary>
    static bool Esperar(nint h, Rectangle zona)
    {
        var fin = Environment.TickCount64 + EsperaMs;
        while (Environment.TickCount64 < fin)
        {
            _ = PeekMessageW(out _, 0, 0, 0, 0);
            if (Win32.Acoplada(h) && Parecido(Win32.Marco(h), zona))
            {
                return true;
            }

            Thread.Sleep(5);
        }

        return false;
    }

    static bool Parecido(Rectangle a, Rectangle b) =>
        Math.Abs(a.Left - b.Left) <= Holgura && Math.Abs(a.Top - b.Top) <= Holgura && Math.Abs(a.Right - b.Right) <= Holgura && Math.Abs(a.Bottom - b.Bottom) <= Holgura;

    static T Metodo<T>(nint objeto, int ranura) => Marshal.GetDelegateForFunctionPointer<T>(Marshal.ReadIntPtr(Marshal.ReadIntPtr(objeto), ranura * nint.Size));

    static void Anotar(string texto)
    {
        try
        {
            File.AppendAllText(Diario, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} {texto}{Environment.NewLine}");
        }
        catch (IOException)
        {
            // el diario es solo para entender qué ha pasado
        }
    }
}
