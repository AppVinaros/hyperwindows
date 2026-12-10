namespace HyperWindows.Nucleo.Geometria;

/// <summary>Cómo se reparten las ventanas alrededor de la central.</summary>
/// <remarks>Los nombres se guardan en los ajustes: no se pueden cambiar.</remarks>
public enum Modo
{
    /// <summary>Cada ventana ocupa un brazo que gira alrededor de la central.</summary>
    Molinete,

    /// <summary>La central ocupa todo el alto y las demás van en dos columnas.</summary>
    Columnas,

    /// <summary>Cada ventana ocupa su esquina entera y la central les quita el trozo que tapa.</summary>
    EnL,

    /// <summary>En L, pero las esquinas vacías se reparten al revés: con dos, arriba y abajo; con tres, una columna entera.</summary>
    EnLGirada,

    /// <summary>La central ocupa todo el ancho y las demás van en dos filas, arriba y abajo.</summary>
    Filas,

    /// <summary>Con tres: una a la izquierda, una arriba y una a la derecha; la central llega hasta abajo.</summary>
    Abanico,

    /// <summary>Con una: la central de arriba abajo pegada a un lado y la otra en el resto.</summary>
    AlLado,
}

/// <summary>Esquina de la pantalla que ocupa una ventana del grupo.</summary>
public enum Esquina
{
    /// <summary>Arriba a la izquierda.</summary>
    ArribaIzq,

    /// <summary>Arriba a la derecha.</summary>
    ArribaDer,

    /// <summary>Abajo a la derecha.</summary>
    AbajoDer,

    /// <summary>Abajo a la izquierda.</summary>
    AbajoIzq,
}

/// <summary>Borde de la ventana central que se estira con el tirador.</summary>
public enum Borde
{
    /// <summary>Borde izquierdo.</summary>
    Izq,

    /// <summary>Borde derecho.</summary>
    Der,

    /// <summary>Borde de arriba.</summary>
    Arriba,

    /// <summary>Borde de abajo.</summary>
    Abajo,
}
