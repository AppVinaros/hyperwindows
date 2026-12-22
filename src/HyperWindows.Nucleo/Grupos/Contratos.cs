using System.Drawing;
using HyperWindows.Nucleo.Geometria;
using HyperWindows.Nucleo.Plataforma;

namespace HyperWindows.Nucleo.Grupos;

/// <summary>Hueco elegido al soltar una ventana: un monitor, una distribución y una esquina (null: el centro).</summary>
/// <param name="Pantalla">Monitor.</param>
/// <param name="Modo">Distribución. Null: la que toque según las ventanas que haya, porque el usuario no ha elegido ninguna.</param>
/// <param name="Esquina">Esquina, o null para el centro.</param>
/// <param name="Sustituye">Con el grupo completo, quita a la que hay en la esquina en lugar de compartirla con ella.</param>
/// <param name="Hueco">El sitio libre que ha elegido, si ha elegido uno: entonces lo demás no cuenta.</param>
public sealed record Destino(Pantalla Pantalla, Modo? Modo, Esquina? Esquina, bool Sustituye = false, Rectangle? Hueco = null);

/// <summary>Los huecos que hay (o habría) en una pantalla, para guiar el arrastre.</summary>
/// <param name="Modo">Distribución.</param>
/// <param name="Centro">Rectángulo de la central.</param>
/// <param name="Divisiones">Líneas entre vecinas que el usuario ha movido.</param>
/// <param name="Entra">Si es de fuera y al grupo le caben más: con la distribución que tendrá el grupo al entrar ella.</param>
/// <param name="Compartidas">Con el grupo completo, las ventanas que hay en cada esquina: la que entra la comparte con ellas.</param>
/// <param name="Libres">Los sitios libres donde cabe, de mayor a menor (ver <see cref="Huecos"/>).</param>
public readonly record struct Estructura(
    Modo Modo, Rectangle Centro, Divisiones Divisiones = default, bool Entra = false, IReadOnlyDictionary<Esquina, int>? Compartidas = null,
    IReadOnlyList<Rectangle>? Libres = null)
{
    /// <summary>¿Está el grupo completo? Entonces la que entra puede compartir esquina o, si el usuario lo pide, sustituir a la que haya.</summary>
    public bool Completo => Compartidas != null;

    /// <summary>El mayor hueco libre en ese punto, o null si ahí hay una ventana.</summary>
    public Rectangle? LibreEn(Point p) => Libres?.Where(l => l.Contains(p)).Select(l => (Rectangle?)l).FirstOrDefault();

    /// <summary>Lo que le tocaría de la <paramref name="region"/> de esa esquina a la que entra.</summary>
    public Rectangle Parte(Esquina e, Rectangle region, int separacion) =>
        Compartidas?.GetValueOrDefault(e) is { } n and > 0 ? Rectangulos.Trozo(region, Math.Min(n, PorEsquina - 1), Math.Min(n + 1, PorEsquina), separacion) : region;

    const int PorEsquina = Sesion.Maximo / Sesion.EsquinasLlenas;
}

/// <summary>Qué hueco ocupa una ventana: su distribución y su esquina (null: es la central).</summary>
/// <param name="Modo">Distribución del grupo.</param>
/// <param name="Esquina">Esquina, o null si es la central.</param>
public readonly record struct Sitio(Modo Modo, Esquina? Esquina, int Vecinas = Sesion.EsquinasLlenas, IReadOnlySet<Esquina>? Ocupadas = null);

/// <summary>Un grupo tal como lo ven el tirador y el panel.</summary>
/// <param name="Centro">La central.</param>
/// <param name="Modo">Distribución.</param>
/// <param name="Ventanas">Las de alrededor y la plancha de fondo.</param>
/// <param name="Barras">Las barras que se pueden arrastrar: bordes de la central y líneas entre vecinas.</param>
/// <param name="Ocupadas">Esquinas con ventana, que deciden la forma.</param>
public sealed record GrupoVisible(nint Centro, Modo Modo, IReadOnlySet<nint> Ventanas, IReadOnlyList<Barra> Barras, IReadOnlySet<Esquina>? Ocupadas = null);

/// <summary>Ilumina, mientras se arrastra una ventana, el hueco en el que va a caer.</summary>
public interface IGuia
{
    /// <summary>Si está apagada no ilumina nada.</summary>
    bool Activa { get; set; }

    /// <summary>El usuario empieza a mover la ventana.</summary>
    void Empezar(nint h);

    /// <summary>El usuario la suelta: devuelve el hueco elegido, o null si no hay que colocarla.</summary>
    Destino? Terminar(nint h);
}

/// <summary>Preguntas sobre los grupos, para la interfaz.</summary>
public interface IConsultaGrupos
{
    /// <summary>El usuario ha elegido otra distribución para un número de ventanas: hay que guardarla en los ajustes.</summary>
    event EventHandler<Preferencia>? Preferido;

    /// <summary>Ventanas que hay colocadas, contando las centrales.</summary>
    int Colocadas { get; }

    /// <summary>Los huecos de la pantalla y el papel de la ventana en ellos.</summary>
    Estructura Estructura(Pantalla p, nint h);

    /// <summary>Hueco que ocupa la ventana, o null si no está en ningún grupo.</summary>
    Sitio? SitioDe(nint h);

    /// <summary>Los grupos que hay ahora.</summary>
    IReadOnlyList<GrupoVisible> Grupos();
}

/// <summary>Lo que el usuario puede pedir con el ratón o el teclado.</summary>
public interface IAccionesGrupos
{
    /// <summary>Centra la ventana activa; si ya era la central, suelta el grupo.</summary>
    void Alternar();

    /// <summary>
    /// Pone una ventana en un hueco. Si está ocupado, se cambian el sitio; si viene de fuera, la que estaba se aparta y, con el grupo
    /// completo, comparten la esquina. Sin <paramref name="modo"/>, el grupo toma la distribución que toque según sus ventanas.
    /// </summary>
    /// <param name="h">La ventana.</param>
    /// <param name="p">Monitor.</param>
    /// <param name="modo">Distribución elegida, o null.</param>
    /// <param name="e">Esquina, o null para el centro.</param>
    /// <param name="sustituye">Con el grupo completo, quitar a la que haya en lugar de compartir la esquina.</param>
    void ColocarEn(nint h, Pantalla p, Modo? modo, Esquina? e, bool sustituye = false);

    /// <summary>Mete la ventana en un hueco que ha quedado libre: lo ocupa justo y las demás no se mueven.</summary>
    void Rellenar(nint h, Pantalla p, Rectangle hueco);

    /// <summary>Desde el panel del botón de maximizar: centra la ventana con esa distribución, o la suelta si ya la tenía.</summary>
    void Elegir(nint h, Modo modo);

    /// <summary>Empieza a estirar la central con el tirador.</summary>
    void EmpezarEstirar(nint h);

    /// <summary>Mueve un borde de la central. Devuelve el rectángulo nuevo, o vacío si ya no es una central.</summary>
    Rectangle Estirar(nint h, Rectangle inicio, Borde b, int d);

    /// <summary>Suelta el tirador: las demás se recolocan.</summary>
    void TerminarEstirar(nint h);

    /// <summary>Lleva una línea entre vecinas a la coordenada <paramref name="posicion"/> y recoloca el grupo. <paramref name="h"/> es la central.</summary>
    void Dividir(nint h, Divisor d, int posicion);

    /// <summary>Devuelve una línea entre vecinas a donde la pone el programa. <paramref name="h"/> es la central.</summary>
    void Restablecer(nint h, Divisor d);
}

/// <summary>Ajustes del motor que se pueden cambiar en marcha.</summary>
public interface IControlMotor
{
    /// <summary>En pausa, todo vuelve a su sitio y no se toca ninguna ventana.</summary>
    bool Activo { get; set; }

    /// <summary>Forma los grupos solo, al ver una ventana en el centro con las cuatro esquinas ocupadas.</summary>
    bool Automatico { get; set; }

    /// <summary>Hace fluir el texto de Windows Terminal alrededor de la central.</summary>
    bool AdaptarTexto { get; set; }

    /// <summary>Las ventanas que no saben ponerse en L se encogen al hueco libre en vez de cortarse.</summary>
    bool AjustarOtras { get; set; }

    /// <summary>Ilumina el hueco al arrastrar.</summary>
    bool Huecos { get; set; }

    /// <summary>Distribución de los grupos nuevos.</summary>
    Modo Modo { get; }

    /// <summary>Cambia la distribución de todos los grupos.</summary>
    void CambiarModo(Modo m);

    /// <summary>Cambia la distribución de los grupos con ese número de ventanas alrededor (menos de cuatro). Null: la de los que tienen una más, adaptada.</summary>
    void Preferir(int vecinas, Modo? m);

    /// <summary>Suelta todo y vuelve a empezar con los ajustes de ahora.</summary>
    void Reiniciar();

    /// <summary>Recoloca lo que ya está en su sitio (separación, contorno…).</summary>
    void Refrescar();
}
