namespace HyperWindows.Nucleo.Geometria;

/// <summary>Qué distribuciones hay para cada número de ventanas alrededor de la central, cómo se llaman y cómo se comportan.</summary>
public static class Distribuciones
{
    static readonly Modo[] Con1 = [Modo.EnL, Modo.AlLado];
    static readonly Modo[] Con2 = [Modo.EnL, Modo.EnLGirada, Modo.Columnas, Modo.Filas];
    static readonly Modo[] Con3 = [Modo.EnL, Modo.EnLGirada, Modo.Columnas, Modo.Filas, Modo.Abanico];
    static readonly Modo[] Con4 = [Modo.EnL, Modo.Molinete, Modo.Columnas, Modo.Filas];

    /// <summary>Las distribuciones con cuatro ventanas o más, que son las de los ajustes y el menú de la bandeja.</summary>
    public static IReadOnlyList<Modo> Completas => Con4;

    /// <summary>Las distribuciones que tienen sentido con <paramref name="vecinas"/> ventanas alrededor, en el orden en que se enseñan.</summary>
    public static IReadOnlyList<Modo> Para(int vecinas) => vecinas switch
    {
        <= 1 => Con1,
        2 => Con2,
        3 => Con3,
        _ => Con4,
    };

    /// <summary>¿Vale esa distribución con ese número de ventanas?</summary>
    public static bool Valida(Modo m, int vecinas) => Para(vecinas).Contains(m);

    /// <summary>
    /// La distribución elegida, llevada a un grupo con <paramref name="vecinas"/> ventanas (de una a tres): la misma si vale;
    /// si no, la más parecida. Si la central no tapaba a nadie, sigue sin tapar a nadie.
    /// </summary>
    public static Modo Adaptar(Modo m, int vecinas)
    {
        if (Valida(m, vecinas) || Recorta(m))
        {
            return Valida(m, vecinas) ? m : Modo.EnL;
        }

        return vecinas <= 1 ? Modo.AlLado : Modo.Columnas;
    }

    /// <summary>Nombre corto, que depende de cuántas ventanas haya: «En L» con dos es «Lado a lado».</summary>
    public static string Nombre(Modo m, int vecinas = 4) => (m, Math.Clamp(vecinas, 1, 4)) switch
    {
        (Modo.EnL, 1) => "Detrás",
        (Modo.EnL, 2) => "Lado a lado",
        (Modo.EnL, 3) => "Fila entera",
        (Modo.EnLGirada, 2) => "Arriba y abajo",
        (Modo.EnLGirada, 3) => "Columna entera",
        (Modo.EnL or Modo.EnLGirada, _) => "En L",
        (Modo.AlLado, _) => "Al lado",
        (Modo.Abanico, _) => "Abanico",
        (Modo.Filas, _) => "Filas",
        (Modo.Molinete, _) => "Molinete",
        _ => "Columnas",
    };

    /// <summary>¿La central recorta a las demás, que quedan en forma de L?</summary>
    public static bool Recorta(Modo m) => m is Modo.EnL or Modo.EnLGirada;

    /// <summary>¿La central va encima de las demás? Solo en L; en el resto nadie tapa a nadie.</summary>
    public static bool Encima(Modo m) => Recorta(m);

    /// <summary>¿La central cambia de tamaño para dejar sitio (todo el alto, todo el ancho…)? Entonces, al soltar, vuelve al que tenía.</summary>
    public static bool EstiraCentral(Modo m) => m is Modo.Columnas or Modo.Filas or Modo.Abanico or Modo.AlLado;

    /// <summary>
    /// Esquinas fijas de las distribuciones que no usan las cuatro: el abanico pone a la izquierda la de
    /// <see cref="Esquina.ArribaIzq"/>, arriba la de <see cref="Esquina.ArribaDer"/> y a la derecha la de <see cref="Esquina.AbajoDer"/>.
    /// Null: cada una se queda en su esquina.
    /// </summary>
    public static IReadOnlyList<Esquina>? Puestos(Modo m) => m == Modo.Abanico ? [Esquina.ArribaIzq, Esquina.ArribaDer, Esquina.AbajoDer] : null;
}
