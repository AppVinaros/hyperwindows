using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Win32;
namespace HyperWindows;

enum Contorno { Ninguno, Gris, Windows, Naranja }

record Ajustes(
    bool Activo = true, Modo Modo = Modo.EnL, bool Automatico = true, bool Huecos = true, bool Panel = true,
    bool Texto = true, bool Otras = false, bool Doblar = true, int Separacion = 8, Contorno Contorno = Contorno.Gris,
    Keys AtajoCentrar = Keys.Control | Keys.Alt | Keys.C, Keys AtajoDistribucion = Keys.Control | Keys.Alt | Keys.D,
    string[]? Excluidas = null, bool TutorialVisto = false)
{
    public const int SeparacionMax = 24;
    static readonly string Ruta = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HyperWindows", "ajustes.json");
    static readonly JsonSerializerOptions Json = new() { WriteIndented = true, Converters = { new JsonStringEnumConverter() } };

    public static Ajustes Leer()
    {
        try
        {
            var a = JsonSerializer.Deserialize<Ajustes>(File.ReadAllText(Ruta), Json) ?? new();
            return a with { Separacion = Math.Clamp(a.Separacion, 0, SeparacionMax) };
        }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException) { return new(); }
    }

    public bool Guardar()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Ruta)!);
            File.WriteAllText(Ruta + ".nuevo", JsonSerializer.Serialize(this, Json));
            File.Move(Ruta + ".nuevo", Ruta, true); // un corte a mitad no deja el archivo a medias
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return false; }
    }
}

/// Arranque con Windows. El registro es la única verdad: también lo tocan el instalador y el Administrador de tareas.
static class Inicio
{
    const string Run = @"Software\Microsoft\Windows\CurrentVersion\Run", Nombre = "HyperWindows";
    const string Permiso = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";

    public static bool Activo
    {
        get
        {
            using var k = Registry.CurrentUser.OpenSubKey(Run);
            if (k?.GetValue(Nombre) == null) return false;
            using var p = Registry.CurrentUser.OpenSubKey(Permiso);
            return p?.GetValue(Nombre) is not byte[] { Length: > 0 } b || (b[0] & 1) == 0; // impar: desactivado en el Administrador de tareas
        }
        set
        {
            using var k = Registry.CurrentUser.CreateSubKey(Run);
            if (!value) { k.DeleteValue(Nombre, false); return; }
            k.SetValue(Nombre, $"\"{Environment.ProcessPath}\" --inicio");
            using var p = Registry.CurrentUser.OpenSubKey(Permiso, true);
            p?.DeleteValue(Nombre, false);
        }
    }
}
