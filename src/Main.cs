using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using HyperWindows.Terminal;
namespace HyperWindows;

static class Entrada
{
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern nint FindWindowW(string? c, string t);
    [DllImport("user32.dll")] static extern bool PostMessageW(nint h, int m, nint w, nint l);
    [DllImport("user32.dll")] static extern bool AllowSetForegroundWindow(int pid);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(nint h, out int pid);

    /// Sin argumentos: abre la ventana. --inicio: se queda en la bandeja. --salir: cierra la copia en marcha.
    /// --terminal [-d carpeta] [--titulo texto] [orden…]   --espejo ventana (uso interno)   --solo-titulo prefijo modo (pruebas)
    [STAThread]
    static int Main(string[] args)
    {
        switch (args.FirstOrDefault())
        {
            case "--espejo" when args.Length == 2 && long.TryParse(args[1], out var v): return Espejar(v);
            case "--terminal": return AbrirTerminal(args[1..]);
            case "--salir": return Salir();
        }
        bool prueba = args.Length == 3 && args[0] == "--solo-titulo", callado = prueba || args.Contains("--inicio");
        if (prueba) Win32.FiltroTitulo = args[1];
        using var unica = new Mutex(true, prueba ? "HyperWindows.Prueba" : "HyperWindows", out bool primera);
        if (!primera)
        {
            if (!callado) Avisar(Atajos.Abrir);
            return 0;
        }
        ApplicationConfiguration.Initialize();
        var a = prueba ? new Ajustes(Modo: args[2] is "EnLR" or "EnLD" ? Modo.EnL : Enum.Parse<Modo>(args[2]), Otras: args[2] == "EnLR", Doblar: args[2] == "EnLD") : Ajustes.Leer();
        var p = new Programa(a, prueba);
        if (!callado) p.Mostrar();
        Application.Run(p);
        return 0;
    }

    static int Avisar(int recado)
    {
        nint h = FindWindowW(null, Atajos.Titulo);
        if (h == 0) return 0;
        GetWindowThreadProcessId(h, out int pid);
        AllowSetForegroundWindow(pid);
        PostMessageW(h, recado, 0, 0);
        return pid;
    }

    static int Salir()
    {
        int pid = Avisar(Atajos.Salir);
        if (pid == 0) return 0;
        try { using var p = Process.GetProcessById(pid); return p.WaitForExit(8000) ? 0 : 1; } catch (ArgumentException) { return 0; }
    }

    static int Espejar(long ventana)
    {
        using var uno = new Mutex(true, "HyperWindows.Espejo." + ventana, out bool primero);
        if (!primero) return 0;
        ApplicationConfiguration.Initialize();
        Application.Run(new Espejo((nint)ventana));
        return 0;
    }

    static int AbrirTerminal(string[] args)
    {
        string dir = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        string? titulo = null;
        int i = 0;
        for (; i + 1 < args.Length; i += 2)
            if (args[i] == "-d") { if (Directory.Exists(args[i + 1])) dir = args[i + 1]; }
            else if (args[i] == "--titulo") titulo = args[i + 1];
            else break;
        var orden = i < args.Length ? string.Join(' ', args[i..].Select(a => a.Contains(' ') ? $"\"{a}\"" : a)) : "powershell.exe -NoLogo";
        // Si se abre desde una sesión de Claude Code, que la de dentro no se crea hija suya.
        if (Environment.GetEnvironmentVariable("CLAUDECODE") != null)
            foreach (var k in Environment.GetEnvironmentVariables().Keys.Cast<string>().Where(k => k.StartsWith("CLAUDE")).ToList())
                Environment.SetEnvironmentVariable(k, null);
        Environment.SetEnvironmentVariable("WT_SESSION", null);
        // A pantalla completa Claude Code pinta un rectángulo fijo; en su modo normal el texto puede fluir en L.
        Environment.SetEnvironmentVariable("CLAUDE_CODE_DISABLE_ALTERNATE_SCREEN", "1");
        Environment.SetEnvironmentVariable("COLORTERM", "truecolor");
        ApplicationConfiguration.Initialize();
        Application.Run(new Ventana(orden, dir, titulo));
        return 0;
    }
}
