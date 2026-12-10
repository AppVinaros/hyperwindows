using System.Globalization;
using System.IO;

namespace HyperWindows.Plataforma;

/// <summary>
/// Apunta los errores inesperados en «%LOCALAPPDATA%\HyperWindows\registro.log», para poder averiguar qué pasó.
/// El archivo no pasa de unos cientos de KB: al llenarse, se guarda el anterior y se empieza otro.
/// </summary>
internal sealed class RegistroErrores(string ruta)
{
    const long TamanoMax = 256 * 1024;
    readonly object cerrojo = new();

    /// <summary>Ruta de siempre.</summary>
    public static string RutaPorDefecto { get; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HyperWindows", "registro.log");

    /// <summary>Errores de los que el programa puede seguir: todos menos los que dejan el proceso tocado.</summary>
    public static bool Recuperable(Exception e) => e is not (OutOfMemoryException or StackOverflowException or AccessViolationException);

    /// <summary>Apunta el error. Si ni siquiera se puede escribir, se pierde: nunca debe provocar otro.</summary>
    public void Anotar(Exception e, string donde = "")
    {
        ArgumentNullException.ThrowIfNull(e);
        var linea = string.Create(CultureInfo.InvariantCulture, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {donde} {e}{Environment.NewLine}{Environment.NewLine}");
        lock (cerrojo)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ruta)!);
                if (File.Exists(ruta) && new FileInfo(ruta).Length > TamanoMax)
                {
                    File.Move(ruta, ruta + ".anterior", true);
                }

                File.AppendAllText(ruta, linea);
            }
            catch (Exception x) when (x is IOException or UnauthorizedAccessException)
            {
                // Disco lleno o sin permiso: no hay dónde apuntarlo.
            }
        }
    }
}
