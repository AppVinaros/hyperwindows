using System.Drawing;
using HyperWindows.Nucleo.Geometria;
using HyperWindows.Nucleo.Plataforma;

namespace HyperWindows.Nucleo.Grupos;

/// <summary>Una ventana de las de alrededor de la central.</summary>
public sealed class Miembro
{
    /// <summary>Manejador de la ventana.</summary>
    public required nint Ventana { get; set; }

    /// <summary>Esquina que ocupa.</summary>
    public Esquina Esquina { get; set; }

    /// <summary>A dónde vuelve al soltar el grupo.</summary>
    public Rectangle Original { get; set; }

    /// <summary>Dónde quedó tras colocarla. Si cambia, la ha movido el usuario.</summary>
    public Rectangle Esperado { get; set; }

    /// <summary>¿Estaba ya acoplada por Windows en su sitio? Entonces, que siga acoplada al estirarla no dice nada (ver <see cref="Revisor"/>).</summary>
    public bool YaAcoplada { get; set; }
}

/// <summary>Un grupo: la ventana central de un monitor y las que la rodean.</summary>
public sealed class Sesion
{
    /// <summary>Número de esquinas: con menos ventanas el grupo está incompleto.</summary>
    public const int EsquinasLlenas = 4;

    /// <summary>Nombre del monitor del grupo. Hay como mucho un grupo por monitor.</summary>
    public required string Monitor { get; init; }

    /// <summary>La ventana central.</summary>
    public nint Centro { get; set; }

    /// <summary>Distribución del grupo.</summary>
    public Modo Modo { get; set; }

    /// <summary>Rectángulo que el usuario dio a la central.</summary>
    public Rectangle Libre { get; set; }

    /// <summary>Dónde quedó la central tras colocarla. Vacío: el grupo se acaba de crear.</summary>
    public Rectangle EsperadoCentro { get; set; }

    /// <summary>¿Estaba ya la central acoplada por Windows en su sitio?</summary>
    public bool CentroYaAcoplado { get; set; }

    /// <summary>Las ventanas de alrededor.</summary>
    public IList<Miembro> Miembros { get; } = new List<Miembro>();

    /// <summary>Plancha de fondo: separaciones y contornos.</summary>
    public IFondo? Fondo { get; set; }

    /// <summary>Líneas entre vecinas que el usuario ha llevado a otro sitio con el tirador.</summary>
    public Divisiones Divisiones { get; set; }

    /// <summary>En L: a qué lado de la central está cada esquina (ver <see cref="Encaje"/>).</summary>
    public IReadOnlyList<int>? Lados { get; set; }

    /// <summary>Con menos de cuatro ventanas no hay esquinas que llenar: lo que el usuario coloque con Windows (o a mano) se respeta.</summary>
    public bool Incompleta => Miembros.Count < EsquinasLlenas;

    /// <summary>Esquinas con alguna ventana: de cuántas sean depende la forma en L (ver <see cref="Formas"/>).</summary>
    public IReadOnlySet<Esquina> Ocupadas => Miembros.Select(m => m.Esquina).ToHashSet();

    /// <summary>El miembro de esa ventana, o null.</summary>
    public Miembro? Miembro(nint h) => Miembros.FirstOrDefault(m => m.Ventana == h);

    /// <summary>¿Es la central o una de las de alrededor?</summary>
    public bool Contiene(nint h) => Centro == h || Miembro(h) != null;

    /// <summary>Lleva el miembro a otra esquina. Si está ocupada, se cambian el sitio y también a dónde vuelven al soltar.</summary>
    public void Mudar(Miembro m, Esquina destino, Rectangle area)
    {
        if (Miembros.FirstOrDefault(o => o.Esquina == destino && o != m) is { } otro)
        {
            otro.Esquina = m.Esquina;
            (otro.Original, m.Original) = (m.Original, otro.Original);
        }
        else
        {
            m.Original = Rectangulos.Cuadrante(destino, area);
        }

        m.Esquina = destino;
    }

    /// <summary>Quita la plancha de fondo, si la hay.</summary>
    public void QuitarFondo()
    {
        Fondo?.Dispose();
        Fondo = null;
    }
}
