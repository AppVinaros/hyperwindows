using System.ComponentModel;
using System.Diagnostics;
using HyperWindows.Nucleo.Configuracion;
using HyperWindows.Nucleo.Plataforma;
using Microsoft.Win32;
using Temporizador = System.Windows.Forms.Timer;

namespace HyperWindows.Plataforma;

/// <summary>Los monitores, con su zona de trabajo (sin la barra de tareas).</summary>
internal sealed class PantallasWinForms : IPantallas
{
    public Pantalla De(Rectangle r) => Convertir(Screen.FromRectangle(r));

    public Pantalla? Buscar(string nombre) => Screen.AllScreens.FirstOrDefault(s => s.DeviceName == nombre) is { } s ? Convertir(s) : null;

    /// <summary>Monitor en el que está el punto.</summary>
    public static Pantalla En(Point p) => Convertir(Screen.FromPoint(p));

    static Pantalla Convertir(Screen s) => new(s.DeviceName, s.WorkingArea);
}

/// <summary>Milisegundos desde que arrancó Windows.</summary>
internal sealed class RelojSistema : IReloj
{
    public long Milisegundos => Environment.TickCount64;
}

/// <summary>Temporizador del hilo de la interfaz: el motor nunca corre en dos hilos a la vez.</summary>
internal sealed class TemporizadorWinForms : ITemporizador, IDisposable
{
    const int Intervalo = 120;
    readonly Temporizador reloj = new() { Interval = Intervalo };

    public TemporizadorWinForms() => reloj.Tick += (s, e) => Vencido?.Invoke(this, e);

    public event EventHandler? Vencido;

    public void Reprogramar()
    {
        reloj.Stop();
        reloj.Start();
    }

    public void Parar() => reloj.Stop();

    public void Dispose() => reloj.Dispose();
}

/// <summary>Escucha a Windows: qué ventana pasa a primer plano, cuál se mueve, se minimiza, se cierra…</summary>
internal sealed class EventosWin32 : IEventosVentanas, IDisposable
{
    const uint PrimerPlano = 0x3, IniMover = 0xA, FinMover = 0xB, Minimiza = 0x16, Restaura = 0x17, Destruye = 0x8001, Esconde = 0x8003, Ubicacion = 0x800B;

    static readonly Dictionary<uint, TipoEvento> Tipos = new()
    {
        [PrimerPlano] = TipoEvento.PrimerPlano,
        [IniMover] = TipoEvento.EmpiezaMover,
        [FinMover] = TipoEvento.TerminaMover,
        [Minimiza] = TipoEvento.Minimiza,
        [Restaura] = TipoEvento.Restaura,
        [Destruye] = TipoEvento.Destruye,
        [Esconde] = TipoEvento.Esconde,
        [Ubicacion] = TipoEvento.Ubicacion,
    };

    readonly Win32.EventoProc proc; // referencia viva: si la recoge el recolector, Windows llamaría a memoria liberada
    readonly List<nint> hooks = [];
    readonly RegistroErrores errores;

    public EventosWin32(RegistroErrores errores)
    {
        this.errores = errores;
        proc = AlEvento;
        foreach (var (a, b) in new[] { (PrimerPlano, PrimerPlano), (IniMover, FinMover), (Minimiza, Restaura), (Destruye, Destruye), (Esconde, Esconde), (Ubicacion, Ubicacion) })
        {
            hooks.Add(Win32.SetWinEventHook(a, b, 0, proc, 0, 0, 0));
        }
    }

    public event EventHandler<EventoVentana>? Cambio;

    void AlEvento(nint hook, uint ev, nint h, int obj, int hijo, uint hilo, uint t)
    {
        // Solo la ventana en sí, no sus controles.
        if (h == 0 || obj != 0 || hijo != 0 || !Tipos.TryGetValue(ev, out var tipo))
        {
            return;
        }

        try
        {
            Cambio?.Invoke(this, new EventoVentana(tipo, h));
        }
        catch (Exception e) when (RegistroErrores.Recuperable(e))
        {
            errores.Anotar(e); // un fallo con una ventana no debe tumbar el programa
        }
    }

    public void Dispose()
    {
        foreach (var h in hooks)
        {
            Win32.UnhookWinEvent(h);
        }

        hooks.Clear();
    }
}

/// <summary>Un proceso «espejo» por cada Windows Terminal cortada: copia su texto y lo hace fluir en L.</summary>
internal sealed class EspejosProcesos(RegistroErrores errores) : IEspejos
{
    readonly Dictionary<nint, Process> espejos = [];

    public bool Poner(nint h)
    {
        if (espejos.ContainsKey(h))
        {
            return true;
        }

        try
        {
            if (Process.Start(Environment.ProcessPath!, $"--espejo {h}") is { } p)
            {
                espejos[h] = p;
            }

            return true;
        }
        catch (Win32Exception e)
        {
            errores.Anotar(e);
            return false;
        }
    }

    public void Quitar(nint h)
    {
        if (!espejos.Remove(h, out var p))
        {
            return;
        }

        try
        {
            if (!p.HasExited)
            {
                p.Kill();
            }
        }
        catch (Exception e) when (e is InvalidOperationException or Win32Exception)
        {
            // Ya se había cerrado.
        }

        p.Dispose();
    }

    public void QuitarTodos()
    {
        foreach (var h in espejos.Keys.ToList())
        {
            Quitar(h);
        }
    }
}

/// <summary>El registro de Windows del usuario actual.</summary>
internal sealed class RegistroWindows : IRegistroUsuario
{
    public object? Leer(string clave, string nombre)
    {
        using var k = Registry.CurrentUser.OpenSubKey(clave);
        return k?.GetValue(nombre);
    }

    public void Escribir(string clave, string nombre, string valor)
    {
        using var k = Registry.CurrentUser.CreateSubKey(clave);
        k.SetValue(nombre, valor);
    }

    public void Borrar(string clave, string nombre)
    {
        using var k = Registry.CurrentUser.OpenSubKey(clave, true);
        k?.DeleteValue(nombre, false);
    }
}

/// <summary>Teclas con los nombres de <see cref="Keys"/>, como «C, Control, Alt»: así las guardaban las versiones anteriores.</summary>
internal sealed class TeclasWinForms : ITraductorTeclas
{
    public int? Leer(string texto) => Enum.TryParse<Keys>(texto, out var k) && Enum.IsDefined(k & Keys.KeyCode) ? (int)k : null;

    public string Escribir(int valor) => ((Keys)valor).ToString();

    /// <summary>Nombre de una tecla sin modificadores.</summary>
    public static string Nombre(int tecla) => ((Keys)tecla).ToString();
}
