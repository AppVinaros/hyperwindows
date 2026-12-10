using System.Drawing;
using HyperWindows.Nucleo.Geometria;
using HyperWindows.Nucleo.Plataforma;
using static HyperWindows.Nucleo.Geometria.Rectangulos;

namespace HyperWindows.Nucleo.Grupos;

/// <summary>Forma los grupos solo: al ver una ventana en el centro de un monitor con las cuatro esquinas ocupadas.</summary>
public sealed class Detector(IVentanas ventanas, Distribucion distribucion, EstadoGrupos estado, Capas capas, Colocador colocador, Vecindario vecindario)
{
    readonly HashSet<nint> porMirar = []; // candidatas a central sin que nadie las haya arrastrado

    /// <summary>Si está apagado, los grupos solo se forman a petición del usuario.</summary>
    public bool Automatico { get; set; }

    /// <summary>Apunta una ventana para mirarla en la próxima revisión (por ejemplo, porque ha pasado a primer plano).</summary>
    public void Mirar(nint h) => porMirar.Add(h);

    /// <summary>Apunta todas las que se ven: lo que ya esté colocado también cuenta.</summary>
    public void MirarTodas() => porMirar.UnionWith(ventanas.Visibles());

    /// <summary>Olvida lo apuntado.</summary>
    public void Olvidar() => porMirar.Clear();

    /// <summary>Prueba con las movidas y las apuntadas, de la de más arriba a la de más abajo.</summary>
    public void Revisar(IReadOnlyCollection<nint> movidas)
    {
        var candidatas = movidas.Concat(ventanas.Visibles().Where(porMirar.Contains)).Distinct().ToList();
        porMirar.Clear();
        foreach (var h in estado.Sueltas.Where(h => !ventanas.Existe(h)).ToList())
        {
            estado.Sueltas.Remove(h);
        }

        if (!Automatico)
        {
            return;
        }

        foreach (var h in candidatas)
        {
            bool movida = movidas.Contains(h);
            if (!estado.Sueltas.Contains(h) || VuelveAlCentro(h, movida))
            {
                estado.Sueltas.Remove(h);
                Probar(h, movida);
            }
        }
    }

    /// <summary>Una ventana soltada a propósito solo vuelve a contar si el usuario la lleva otra vez al centro.</summary>
    bool VuelveAlCentro(nint h, bool movida) =>
        movida && ventanas.Existe(h) && EnZonaCentral(ventanas.Marco(h), capas.PantallaDe(h).Area);

    /// <summary>Si la ventana puede ser la central de un grupo nuevo, lo crea.</summary>
    public void Probar(nint h, bool movida)
    {
        if (!ventanas.Gestionable(h) || !capas.EnSuSitio(h))
        {
            return;
        }

        var p = capas.PantallaDe(h);
        if (estado.DeMonitor(p.Nombre) != null || estado.Contiene(h))
        {
            return;
        }

        var r = ventanas.Marco(h);
        if (!Vale(r, p.Area, movida))
        {
            return;
        }

        var vecinas = vecindario.Vecinas(h, p);
        if (Esquinas.CuatroOcupadas(vecinas.Values, p.Area))
        {
            colocador.Crear(h, p, r, vecinas, estado.Modo);
        }
    }

    /// <summary>En el centro vale si deja sitio; fuera, solo en L, si la ha llevado el usuario y caben las demás.</summary>
    bool Vale(Rectangle r, Rectangle area, bool movida) =>
        EnZonaCentral(r, area) ? Distribucion.DejaSitio(r, area) : movida && Distribuciones.Encima(estado.Modo) && distribucion.CabeEnL(area, r);
}
