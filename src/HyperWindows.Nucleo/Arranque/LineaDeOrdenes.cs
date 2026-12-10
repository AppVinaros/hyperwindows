using System.Drawing;
using HyperWindows.Nucleo.Geometria;

namespace HyperWindows.Nucleo.Arranque;

/// <summary>Qué se le ha pedido al programa al abrirlo.</summary>
public abstract record Orden;

/// <summary>Abrir el programa: con su ventana, o solo en la bandeja (<paramref name="Callado"/>).</summary>
/// <param name="Callado">Arrancar sin enseñar la ventana.</param>
/// <param name="Prueba">Modo de pruebas: solo toca las ventanas con ese prefijo, o null.</param>
public sealed record OrdenAbrir(bool Callado, ModoPrueba? Prueba) : Orden;

/// <summary>Cerrar la copia que está en marcha.</summary>
public sealed record OrdenSalir : Orden;

/// <summary>Uso interno: capa de texto en L sobre una Windows Terminal.</summary>
/// <param name="Ventana">Manejador de la Windows Terminal.</param>
public sealed record OrdenEspejo(long Ventana) : Orden;

/// <summary>Uso interno: pedir a Windows que acople estas ventanas, para que formen un grupo suyo.</summary>
/// <param name="Area">Área de trabajo del monitor.</param>
/// <param name="Acoples">Cada ventana, con la zona que se pide y su sitio exacto.</param>
public sealed record OrdenAcoplar(Rectangle Area, IReadOnlyList<Acople> Acoples) : Orden;

/// <summary>Abrir la terminal propia.</summary>
/// <param name="Carpeta">Carpeta de trabajo pedida, o null.</param>
/// <param name="Titulo">Título fijo, o null para el que ponga el programa.</param>
/// <param name="Programa">Programa a ejecutar, o null para PowerShell.</param>
public sealed record OrdenTerminal(string? Carpeta, string? Titulo, string? Programa) : Orden;

/// <summary>Modo de pruebas: el programa solo toca las ventanas cuyo título empieza por <paramref name="Prefijo"/>.</summary>
/// <param name="Prefijo">Comienzo del título de las ventanas de prueba.</param>
/// <param name="Modo">Distribución.</param>
/// <param name="Otras">«Dejar las demás en rectángulo».</param>
public sealed record ModoPrueba(string Prefijo, Modo Modo, bool Otras);

/// <summary>Interpreta los argumentos.</summary>
/// <remarks>
/// Sin argumentos: abre la ventana. --inicio: se queda en la bandeja. --salir: cierra la copia en marcha.
/// --terminal [-d carpeta] [--titulo texto] [orden…]. --espejo ventana y --acoplar área ventana,zona,exacto… (uso interno). --solo-titulo prefijo modo (pruebas).
/// </remarks>
public static class LineaDeOrdenes
{
    /// <summary>Programa por defecto de la terminal.</summary>
    public const string ProgramaPorDefecto = "powershell.exe -NoLogo";

    /// <summary>Lee los argumentos. Lo que no se entiende abre el programa normal.</summary>
    public static Orden Leer(IReadOnlyList<string> a) => a.Count == 0 ? new OrdenAbrir(false, null) : a[0] switch
    {
        "--espejo" when a.Count == 2 && long.TryParse(a[1], out var v) => new OrdenEspejo(v),
        "--terminal" => Terminal([.. a.Skip(1)]),
        "--salir" => new OrdenSalir(),
        "--acoplar" when AcopleWindows.Leer([.. a.Skip(1)]) is { } x => new OrdenAcoplar(x.Area, x.Acoples),
        "--solo-titulo" when a.Count == 3 && Prueba(a[1], a[2]) is { } p => new OrdenAbrir(true, p),
        _ => new OrdenAbrir(a.Contains("--inicio"), null),
    };

    /// <summary>«EnLR» es el modo L con «Dejar las demás en rectángulo».</summary>
    static ModoPrueba? Prueba(string prefijo, string modo)
    {
        bool otras = modo == "EnLR";
        return Enum.TryParse<Modo>(otras ? nameof(Modo.EnL) : modo, out var m) ? new ModoPrueba(prefijo, m, otras) : null;
    }

    static OrdenTerminal Terminal(List<string> a)
    {
        string? carpeta = null, titulo = null;
        int i = 0;
        for (; i + 1 < a.Count && a[i] is "-d" or "--titulo"; i += 2)
        {
            if (a[i] == "-d")
            {
                carpeta = a[i + 1];
            }
            else
            {
                titulo = a[i + 1];
            }
        }

        return new OrdenTerminal(carpeta, titulo, i < a.Count ? Unir(a.Skip(i)) : null);
    }

    /// <summary>Junta los argumentos en una línea de órdenes, con comillas los que llevan espacios.</summary>
    public static string Unir(IEnumerable<string> argumentos) =>
        string.Join(' ', argumentos.Select(x => x.Contains(' ', StringComparison.Ordinal) ? $"\"{x}\"" : x));
}
