namespace HyperWindows.Nucleo.Configuracion;

/// <summary>Registro de Windows, reducido a lo que hace falta para el arranque automático.</summary>
public interface IRegistroUsuario
{
    /// <summary>Valor de una clave de HKEY_CURRENT_USER, o null.</summary>
    object? Leer(string clave, string nombre);

    /// <summary>Escribe un valor de texto, creando la clave si hace falta.</summary>
    void Escribir(string clave, string nombre, string valor);

    /// <summary>Borra un valor, si existe.</summary>
    void Borrar(string clave, string nombre);
}

/// <summary>Arranque con Windows.</summary>
public interface IArranqueConWindows
{
    /// <summary>¿Se abre solo al entrar en Windows?</summary>
    bool Activo { get; set; }
}

/// <summary>Arranque con Windows en el registro. El registro es la única verdad: también lo tocan el instalador y el Administrador de tareas.</summary>
/// <param name="registro">Registro del usuario.</param>
/// <param name="ejecutable">Ruta del programa.</param>
public sealed class ArranqueConWindows(IRegistroUsuario registro, string ejecutable) : IArranqueConWindows
{
    /// <summary>Clave con los programas que se abren al entrar.</summary>
    public const string ClaveRun = @"Software\Microsoft\Windows\CurrentVersion\Run";

    /// <summary>Clave donde el Administrador de tareas apunta los que el usuario ha desactivado.</summary>
    public const string ClavePermiso = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";

    /// <summary>Nombre del valor.</summary>
    public const string Nombre = "HyperWindows";

    /// <inheritdoc/>
    public bool Activo
    {
        get => registro.Leer(ClaveRun, Nombre) != null && Aprobado(registro.Leer(ClavePermiso, Nombre));
        set
        {
            if (!value)
            {
                registro.Borrar(ClaveRun, Nombre);
                return;
            }

            registro.Escribir(ClaveRun, Nombre, Orden(ejecutable));
            registro.Borrar(ClavePermiso, Nombre);
        }
    }

    /// <summary>Orden que se guarda: el programa entre comillas, para que arranque en la bandeja.</summary>
    public static string Orden(string ejecutable) => $"\"{ejecutable}\" --inicio";

    /// <summary>¿Lo deja arrancar el Administrador de tareas? Un primer byte impar significa desactivado.</summary>
    public static bool Aprobado(object? permiso) => permiso is not byte[] { Length: > 0 } b || (b[0] & 1) == 0;
}
