using System.Diagnostics;
using System.Runtime.InteropServices;

namespace HyperWindows.Plataforma;

/// <summary>Lo que hace falta saber del proceso dueño de una ventana. Se recuerda por pid: se pregunta muchas veces por segundo.</summary>
internal sealed class Procesos
{
    const int MaxRecordados = 500;
    const uint ConsultaLimitada = 0x1000, LeerToken = 0x8;
    const int TokenElevacion = 20;

    [DllImport("kernel32.dll", SetLastError = true)]
    static extern nint OpenProcess(uint acceso, bool hereda, uint pid);

    [DllImport("advapi32.dll", SetLastError = true)]
    static extern bool OpenProcessToken(nint proceso, uint acceso, out nint token);

    [DllImport("advapi32.dll", SetLastError = true)]
    static extern bool GetTokenInformation(nint token, int clase, out int valor, int largo, out int devuelto);

    [DllImport("kernel32.dll")]
    static extern bool CloseHandle(nint h);

    readonly Dictionary<uint, (string Nombre, bool Protegido)> recordados = [];
    readonly bool yoElevado = Elevado((uint)Environment.ProcessId) == true;

    /// <summary>Nombre del ejecutable, sin «.exe». Vacío si ya no existe.</summary>
    public string Nombre(uint pid) => Datos(pid).Nombre;

    /// <summary>
    /// ¿Corre con más permisos que este programa? Windows no deja mover ni recortar esas ventanas,
    /// así que se dejan como están en vez de quedarse a medias.
    /// </summary>
    public bool Protegido(uint pid) => Datos(pid).Protegido;

    (string Nombre, bool Protegido) Datos(uint pid)
    {
        if (recordados.TryGetValue(pid, out var d))
        {
            return d;
        }

        if (recordados.Count > MaxRecordados)
        {
            recordados.Clear();
        }

        return recordados[pid] = (LeerNombre(pid), !yoElevado && Elevado(pid) != false);
    }

    static string LeerNombre(uint pid)
    {
        try
        {
            using var p = Process.GetProcessById((int)pid);
            return p.ProcessName;
        }
        catch (Exception e) when (e is ArgumentException or InvalidOperationException)
        {
            return "";
        }
    }

    /// <summary>true si está elevado, false si no, null si ni siquiera deja preguntar (de sistema o protegido).</summary>
    static bool? Elevado(uint pid)
    {
        nint proceso = OpenProcess(ConsultaLimitada, false, pid);
        if (proceso == 0)
        {
            return null;
        }

        try
        {
            if (!OpenProcessToken(proceso, LeerToken, out var token))
            {
                return null;
            }

            try
            {
                return GetTokenInformation(token, TokenElevacion, out int elevado, sizeof(int), out _) ? elevado != 0 : null;
            }
            finally
            {
                CloseHandle(token);
            }
        }
        finally
        {
            CloseHandle(proceso);
        }
    }
}
