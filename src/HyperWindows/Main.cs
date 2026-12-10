using System.Diagnostics;
using System.IO;
using HyperWindows.Nucleo.Arranque;
using HyperWindows.Nucleo.Configuracion;
using HyperWindows.Plataforma;
using HyperWindows.Terminal;

namespace HyperWindows;

/// <summary>
/// Punto de entrada. Sin argumentos abre la ventana; --inicio se queda en la bandeja; --salir cierra la copia en marcha;
/// --terminal [-d carpeta] [--titulo texto] [orden…] abre una terminal en L; --espejo y --solo-titulo son de uso interno.
/// </summary>
internal static class Entrada
{
    static readonly RegistroErrores Errores = new(RegistroErrores.RutaPorDefecto);

    [STAThread]
    static int Main(string[] args)
    {
        Vigilar();
        return LineaDeOrdenes.Leer(args) switch
        {
            OrdenEspejo e => Espejar(e.Ventana),
            OrdenTerminal t => AbrirTerminal(t),
            OrdenSalir => Salir(),
            OrdenAcoplar o => AcopladorWindows.Ejecutar(o),
            OrdenAbrir a => Abrir(a),
            _ => 0,
        };
    }

    /// <summary>Un error inesperado se apunta y el programa sigue: es mejor que dejar las ventanas cortadas.</summary>
    static void Vigilar()
    {
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => Errores.Anotar(e.Exception, "interfaz");
        AppDomain.CurrentDomain.UnhandledException += (_, e) => Errores.Anotar((Exception)e.ExceptionObject, "proceso");
        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            Errores.Anotar(e.Exception, "tarea");
            e.SetObserved();
        };
    }

    static int Abrir(OrdenAbrir orden)
    {
        bool prueba = orden.Prueba != null;
        using var unica = new Mutex(true, prueba ? "HyperWindows.Prueba" : "HyperWindows", out bool primera);
        if (!primera)
        {
            if (!orden.Callado)
            {
                Avisar(Atajos.Abrir);
            }

            return 0;
        }

        ApplicationConfiguration.Initialize();
        using var servicios = Composicion.Montar(orden.Prueba, Errores);
        var programa = Composicion.Programa(servicios);
        if (!orden.Callado)
        {
            programa.Mostrar();
        }

        Application.Run(programa);
        return 0;
    }

    /// <summary>Manda un recado a la copia que ya está en marcha. Devuelve su pid, o 0 si no hay.</summary>
    static int Avisar(int recado)
    {
        nint h = Win32.FindWindowW(null, Atajos.Titulo);
        if (h == 0)
        {
            return 0;
        }

        _ = Win32.GetWindowThreadProcessId(h, out uint pid);
        Win32.AllowSetForegroundWindow((int)pid);
        Win32.PostMessageW(h, recado, 0, 0);
        return (int)pid;
    }

    static int Salir()
    {
        int pid = Avisar(Atajos.Salir);
        if (pid == 0)
        {
            return 0;
        }

        try
        {
            using var p = Process.GetProcessById(pid);
            return p.WaitForExit(8000) ? 0 : 1;
        }
        catch (ArgumentException)
        {
            return 0; // ya se había cerrado
        }
    }

    static int Espejar(long ventana)
    {
        using var uno = new Mutex(true, "HyperWindows.Espejo." + ventana, out bool primero);
        if (!primero)
        {
            return 0;
        }

        ApplicationConfiguration.Initialize();
        using var espejo = new Espejo((nint)ventana);
        Application.Run(espejo);
        return 0;
    }

    static int AbrirTerminal(OrdenTerminal orden)
    {
        var dir = orden.Carpeta is { } d && Directory.Exists(d) ? d : Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        PrepararEntorno();
        ApplicationConfiguration.Initialize();
        using var v = new Ventana(orden.Programa ?? LineaDeOrdenes.ProgramaPorDefecto, dir, orden.Titulo);
        Application.Run(v);
        return 0;
    }

    /// <summary>Variables de entorno para lo que se ejecute dentro de la terminal.</summary>
    static void PrepararEntorno()
    {
        // Si se abre desde un asistente de terminal, el de dentro no debe creerse hijo suyo.
        if (Environment.GetEnvironmentVariable("CLAUDECODE") != null)
        {
            foreach (var k in Environment.GetEnvironmentVariables().Keys.Cast<string>().Where(k => k.StartsWith("CLAUDE", StringComparison.Ordinal)).ToList())
            {
                Environment.SetEnvironmentVariable(k, null);
            }
        }

        Environment.SetEnvironmentVariable("WT_SESSION", null);

        // A pantalla completa algunos programas pintan un rectángulo fijo; en su modo normal el texto puede fluir en L.
        Environment.SetEnvironmentVariable("CLAUDE_CODE_DISABLE_ALTERNATE_SCREEN", "1");
        Environment.SetEnvironmentVariable("COLORTERM", "truecolor");
    }
}
