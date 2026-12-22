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

    /// <summary>La forma que tiene desde que el usuario la estiró, a ella o a otra que la toca, o null si va donde diga la distribución. Es del sitio: si dos se cambian, se cambian también las formas.</summary>
    public Rectangle? Propio { get; set; }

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

    /// <summary>Las que caben alrededor de la central: dos por esquina.</summary>
    public const int Maximo = 8;

    /// <summary>Nombre del monitor del grupo. Hay como mucho un grupo por monitor.</summary>
    public required string Monitor { get; init; }

    /// <summary>La ventana central.</summary>
    public nint Centro { get; set; }

    /// <summary>Lo mismo para la central. La distribución se sigue calculando con <see cref="Libre"/>.</summary>
    public Rectangle? CentroPropio { get; set; }

    /// <summary>Distribución del grupo.</summary>
    public Modo Modo
    {
        get;
        set
        {
            if (field != value)
            {
                field = value;
                OlvidarFormas();
            }
        }
    }

    /// <summary>Zona de trabajo y número de vecinas para los que valen las formas que ha dado el usuario.</summary>
    public (Rectangle Area, int Vecinas) FormasDe { get; private set; }

    /// <summary>¿Ha dado el usuario su forma a alguna ventana?</summary>
    public bool TieneFormas => CentroPropio != null || Miembros.Any(m => m.Propio != null);

    /// <summary>¿Ha metido el usuario una ventana en un hueco? Entonces cada una se queda como está y la distribución no cambia.</summary>
    public bool Rellena { get; private set; }

    /// <summary>La ventana ocupa justo ese hueco, y las demás se quedan con el tamaño que tienen.</summary>
    public void Rellenar(nint h, Rectangle hueco, Rectangle area)
    {
        CentroPropio = EsperadoCentro;
        foreach (var m in Miembros)
        {
            m.Propio = m.Esperado;
        }

        if (Miembro(h) is not { } suya)
        {
            var e = Esquinas.Todas.MinBy(x => Rectangulos.Distancia(Rectangulos.Medio(hueco), Rectangulos.Medio(Rectangulos.Cuadrante(x, area))));
            suya = new Miembro { Ventana = h, Esquina = e, Original = Rectangulos.Cuadrante(e, area) };
            Miembros.Add(suya);
        }

        suya.Propio = hueco;
        FormasDe = (area, Miembros.Count);
        Rellena = true;
    }

    /// <summary>Todas vuelven a ir donde diga la distribución.</summary>
    public void OlvidarFormas()
    {
        CentroPropio = null;
        Rellena = false;
        foreach (var m in Miembros)
        {
            m.Propio = null;
        }
    }

    /// <summary>Si ha entrado o salido alguna ventana, o ha cambiado la pantalla, el sitio se reparte de nuevo.</summary>
    public void RevisarFormas(Rectangle area)
    {
        if (FormasDe != (area, Miembros.Count))
        {
            FormasDe = (area, Miembros.Count);
            OlvidarFormas();
        }
    }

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

    /// <summary>¿Hay más ventanas que esquinas? Entonces algunas comparten esquina.</summary>
    public bool Compartida => Miembros.Count > EsquinasLlenas;

    /// <summary>¿Le cabe otra ventana sin quitar ninguna?</summary>
    public bool CabeOtra => Miembros.Count < Maximo;

    /// <summary>
    /// Con cuatro ventanas o más, ninguna esquina se queda vacía ni con dos más que otra: la última de la más llena pasa a la
    /// más vacía. Mejor no la <paramref name="activa"/>, que es la que el usuario acaba de colocar.
    /// </summary>
    public void Equilibrar(nint activa)
    {
        if (Incompleta)
        {
            return;
        }

        var porEsquina = Esquinas.Todas.ToDictionary(e => e, e => Miembros.Where(m => m.Esquina == e).ToList());
        while (true)
        {
            var (vacia, pocas) = porEsquina.MinBy(x => x.Value.Count);
            var muchas = porEsquina.Values.MaxBy(l => l.Count)!;
            if (muchas.Count - pocas.Count <= 1)
            {
                return;
            }

            var m = muchas.OrderBy(x => x.Ventana == activa).ThenByDescending(muchas.IndexOf).First();
            muchas.Remove(m);
            pocas.Add(m);
            m.Esquina = vacia;
        }
    }

    /// <summary>Esquinas con alguna ventana: de cuántas sean depende la forma en L (ver <see cref="Formas"/>).</summary>
    public IReadOnlySet<Esquina> Ocupadas => Miembros.Select(m => m.Esquina).ToHashSet();

    /// <summary>El miembro de esa ventana, o null.</summary>
    public Miembro? Miembro(nint h) => Miembros.FirstOrDefault(m => m.Ventana == h);

    /// <summary>Al arrastrarla ha dejado de estar acoplada: si al soltarla lo está, es que el usuario la ha acoplado otra vez.</summary>
    public void Desacoplada(nint h)
    {
        CentroYaAcoplado &= Centro != h;
        if (Miembro(h) is { } m)
        {
            m.YaAcoplada = false;
        }
    }

    /// <summary>¿Es la central o una de las de alrededor?</summary>
    public bool Contiene(nint h) => Centro == h || Miembro(h) != null;

    /// <summary>Lleva el miembro a otra esquina. Si está ocupada, se cambian el sitio y también a dónde vuelven al soltar.</summary>
    public void Mudar(Miembro m, Esquina destino, Rectangle area)
    {
        if (Miembros.FirstOrDefault(o => o.Esquina == destino && o != m) is { } otro)
        {
            otro.Esquina = m.Esquina;
            (otro.Original, m.Original) = (m.Original, otro.Original);
            (otro.Propio, m.Propio) = (m.Propio, otro.Propio);
        }
        else if (destino != m.Esquina)
        {
            m.Original = Rectangulos.Cuadrante(destino, area);
            OlvidarFormas(); // su sitio se lo quedan otras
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
