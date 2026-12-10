namespace HyperWindows.Nucleo.Geometria;

/// <summary>
/// En L, la forma del grupo según cuántas esquinas estén ocupadas: cada esquina vacía se la queda una vecina.
/// Con tres, la que está junto al hueco ocupa toda su fila; con dos, cada una su mitad (mejor en columnas, porque la
/// pantalla es ancha); con una, toda la pantalla. Con las cuatro, cada una la suya.
/// </summary>
public static class Formas
{
    /// <summary>Esquina ocupada que se queda con la esquina <paramref name="e"/>: ella misma si está ocupada o si no hay ninguna.</summary>
    public static Esquina Duena(Esquina e, IReadOnlySet<Esquina> ocupadas)
    {
        if (ocupadas.Count == 0 || ocupadas.Contains(e))
        {
            return e;
        }

        Esquina[] orden = ocupadas.Count == 2 ? [Vertical(e), Horizontal(e)] : [Horizontal(e), Vertical(e)];
        return orden.Append(Diagonal(e)).First(ocupadas.Contains);
    }

    /// <summary>Esquinas que ocupa la ventana de la esquina <paramref name="e"/>: la suya y las vacías que se queda.</summary>
    public static IEnumerable<Esquina> DeLa(Esquina e, IReadOnlySet<Esquina> ocupadas) =>
        Esquinas.Todas.Where(x => x == e || Duena(x, ocupadas) == e);

    /// <summary>¿Hay ventanas distintas en las esquinas <paramref name="a"/> y <paramref name="b"/>? Si no, no hay línea entre ellas.</summary>
    public static bool Separa(Esquina a, Esquina b, IReadOnlySet<Esquina> ocupadas) => Duena(a, ocupadas) != Duena(b, ocupadas);

    /// <summary>La esquina de al lado, en la misma fila.</summary>
    static Esquina Horizontal(Esquina e) => e switch
    {
        Esquina.ArribaIzq => Esquina.ArribaDer,
        Esquina.ArribaDer => Esquina.ArribaIzq,
        Esquina.AbajoDer => Esquina.AbajoIzq,
        _ => Esquina.AbajoDer,
    };

    /// <summary>La esquina de encima o de debajo, en la misma columna.</summary>
    static Esquina Vertical(Esquina e) => e switch
    {
        Esquina.ArribaIzq => Esquina.AbajoIzq,
        Esquina.ArribaDer => Esquina.AbajoDer,
        Esquina.AbajoDer => Esquina.ArribaDer,
        _ => Esquina.ArribaIzq,
    };

    static Esquina Diagonal(Esquina e) => Horizontal(Vertical(e));
}
