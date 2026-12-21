namespace HyperWindows.Nucleo.Geometria;

/// <summary>
/// La forma del grupo según cuántas esquinas estén ocupadas: cada esquina vacía se la queda una vecina.
/// En L, con tres, la que está junto al hueco ocupa toda su fila; con dos, cada una su mitad (mejor en columnas, porque la
/// pantalla es ancha); con una, toda la pantalla. En L girada, al revés: columna entera, y arriba y abajo.
/// En columnas solo se reparten dentro de la misma columna, y en filas dentro de la misma fila. Con las cuatro, cada una la suya.
/// </summary>
public static class Formas
{
    /// <summary>Esquina ocupada que se queda con la esquina <paramref name="e"/>: ella misma si está ocupada, si no hay ninguna o si nadie puede.</summary>
    public static Esquina Duena(Esquina e, IReadOnlySet<Esquina> ocupadas, Modo modo = Modo.EnL)
    {
        if (ocupadas.Count == 0 || ocupadas.Contains(e))
        {
            return e;
        }

        return Candidatas(e, ocupadas.Count, modo).Cast<Esquina?>().FirstOrDefault(x => ocupadas.Contains(x!.Value)) ?? e;
    }

    /// <summary>Esquinas que ocupa la ventana de la esquina <paramref name="e"/>: la suya y las vacías que se queda.</summary>
    public static IEnumerable<Esquina> DeLa(Esquina e, IReadOnlySet<Esquina> ocupadas, Modo modo = Modo.EnL) =>
        Esquinas.Todas.Where(x => x == e || Duena(x, ocupadas, modo) == e);

    /// <summary>¿Hay ventanas distintas en las esquinas <paramref name="a"/> y <paramref name="b"/>? Si no, no hay línea entre ellas.</summary>
    public static bool Separa(Esquina a, Esquina b, IReadOnlySet<Esquina> ocupadas, Modo modo = Modo.EnL) =>
        Duena(a, ocupadas, modo) != Duena(b, ocupadas, modo);

    /// <summary>Quién puede quedarse una esquina vacía, por orden de preferencia.</summary>
    static Esquina[] Candidatas(Esquina e, int ocupadas, Modo modo)
    {
        // En L, primero la de al lado; con dos, la de encima o debajo, para que salgan columnas. La girada, al revés.
        bool columnas = (ocupadas == 2) == (modo != Modo.EnLGirada);
        return modo switch
        {
            Modo.EnL or Modo.EnLGirada => columnas ? [Vertical(e), Horizontal(e), Diagonal(e)] : [Horizontal(e), Vertical(e), Diagonal(e)],
            Modo.Columnas => [Vertical(e)],
            Modo.Filas => [Horizontal(e)],
            _ => [],
        };
    }

    /// <summary>La esquina de al lado, en la misma fila.</summary>
    public static Esquina Horizontal(Esquina e) => e switch
    {
        Esquina.ArribaIzq => Esquina.ArribaDer,
        Esquina.ArribaDer => Esquina.ArribaIzq,
        Esquina.AbajoDer => Esquina.AbajoIzq,
        _ => Esquina.AbajoDer,
    };

    /// <summary>La esquina de encima o de debajo, en la misma columna.</summary>
    public static Esquina Vertical(Esquina e) => e switch
    {
        Esquina.ArribaIzq => Esquina.AbajoIzq,
        Esquina.ArribaDer => Esquina.AbajoDer,
        Esquina.AbajoDer => Esquina.ArribaDer,
        _ => Esquina.ArribaIzq,
    };

    static Esquina Diagonal(Esquina e) => Horizontal(Vertical(e));
}
