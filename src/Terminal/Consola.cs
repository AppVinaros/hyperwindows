using System.IO;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;
namespace HyperWindows.Terminal;

/// Consola de Windows (ConPTY) con un proceso dentro.
sealed class Consola : IDisposable
{
    [StructLayout(LayoutKind.Sequential)] struct COORD { public short X, Y; }
    [StructLayout(LayoutKind.Sequential)] struct PROCESS_INFORMATION { public nint hProcess, hThread; public int pid, tid; }
    [StructLayout(LayoutKind.Sequential)]
    struct STARTUPINFOEX
    {
        public int cb; public nint r1, escritorio, titulo; public int x, y, w, h, cx, cy, relleno, flags;
        public short mostrar, cb2; public nint r2, hIn, hOut, hErr, atributos;
    }
    [DllImport("kernel32.dll", SetLastError = true)] static extern bool CreatePipe(out SafeFileHandle r, out SafeFileHandle w, nint sa, int n);
    [DllImport("kernel32.dll")] static extern int CreatePseudoConsole(COORD t, SafeFileHandle i, SafeFileHandle o, uint f, out nint pc);
    [DllImport("kernel32.dll")] static extern int ResizePseudoConsole(nint pc, COORD t);
    [DllImport("kernel32.dll")] static extern void ClosePseudoConsole(nint pc);
    [DllImport("kernel32.dll", SetLastError = true)] static extern bool InitializeProcThreadAttributeList(nint l, int n, int f, ref nint t);
    [DllImport("kernel32.dll", SetLastError = true)] static extern bool UpdateProcThreadAttribute(nint l, uint f, nint a, nint v, nint t, nint p, nint r);
    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    static extern bool CreateProcessW(string? app, StringBuilder cmd, nint pa, nint ta, bool hereda, uint f, nint env, string? dir, ref STARTUPINFOEX si, out PROCESS_INFORMATION pi);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(nint h);
    [DllImport("kernel32.dll")] static extern uint WaitForSingleObject(nint h, uint ms);

    nint pc;
    readonly FileStream entrada, salida;
    readonly PROCESS_INFORMATION proc;
    readonly object cerrojo = new();

    public event Action<string>? Texto;
    public event Action? Fin;

    public Consola(string orden, string dir, int cols, int filas)
    {
        if (!CreatePipe(out var rIn, out var wIn, 0, 0) || !CreatePipe(out var rOut, out var wOut, 0, 0)) throw new Win32Exception();
        Marshal.ThrowExceptionForHR(CreatePseudoConsole(new COORD { X = (short)cols, Y = (short)filas }, rIn, wOut, 0, out pc));
        rIn.Dispose(); wOut.Dispose();
        nint t = 0;
        InitializeProcThreadAttributeList(0, 1, 0, ref t);
        var lista = Marshal.AllocHGlobal(t);
        if (!InitializeProcThreadAttributeList(lista, 1, 0, ref t) || !UpdateProcThreadAttribute(lista, 0, 0x20016, pc, nint.Size, 0, 0)) throw new Win32Exception();
        // Con USESTDHANDLES a cero el hijo no hereda por error la salida de quien lanzó la terminal.
        var si = new STARTUPINFOEX { cb = Marshal.SizeOf<STARTUPINFOEX>(), flags = 0x100, atributos = lista };
        if (!CreateProcessW(null, new StringBuilder(orden), 0, 0, false, 0x80000, 0, dir, ref si, out proc))
        {
            var e = new Win32Exception();
            Dispose();
            throw e;
        }
        CloseHandle(proc.hThread);
        entrada = new FileStream(wIn, FileAccess.Write, 1);
        salida = new FileStream(rOut, FileAccess.Read, 1);
    }

    public void Empezar()
    {
        new Thread(() =>
        {
            var b = new byte[65536]; var c = new char[65537];
            var dec = new UTF8Encoding(false).GetDecoder(); // guarda a medias los caracteres partidos entre lecturas
            try { for (int n; (n = salida.Read(b, 0, b.Length)) > 0;) { int k = dec.GetChars(b, 0, n, c, 0); if (k > 0) Texto?.Invoke(new string(c, 0, k)); } }
            catch (Exception e) when (e is IOException or ObjectDisposedException) { }
        }) { IsBackground = true }.Start();
        new Thread(() => { WaitForSingleObject(proc.hProcess, uint.MaxValue); Thread.Sleep(150); Fin?.Invoke(); }) { IsBackground = true }.Start();
    }

    public void Escribir(string s)
    {
        try { entrada.Write(Encoding.UTF8.GetBytes(s)); entrada.Flush(); } catch (IOException) { }
    }
    public void Tamano(int cols, int filas) { lock (cerrojo) if (pc != 0) ResizePseudoConsole(pc, new COORD { X = (short)cols, Y = (short)filas }); }
    public void Dispose() { lock (cerrojo) { if (pc != 0) ClosePseudoConsole(pc); pc = 0; } }
}
