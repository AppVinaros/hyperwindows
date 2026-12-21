using System.Drawing;
using HyperWindows.Nucleo.Geometria;
using static HyperWindows.Nucleo.Geometria.Rectangulos;

namespace HyperWindows.Nucleo.Grupos;

/// <summary>Movimientos que el usuario ha hecho desde la última revisión.</summary>
/// <param name="Tocadas">Ventanas movidas, estiradas o restauradas.</param>
/// <param name="Arrastradas">De esas, las que ha llevado a mano (no solo restauradas).</param>
public sealed record Movimientos(IReadOnlyCollection<nint> Tocadas, IReadOnlySet<nint> Arrastradas);

/// <summary>Tras cada movimiento decide qué ha querido hacer el usuario con el grupo: seguir, cambiar huecos o soltarlo.</summary>
public sealed class Revisor(Plataforma.IVentanas ventanas, Distribucion distribucion, EstadoGrupos estado, Capas capas, Colocador colocador)
{
    const int Holgura = 2; // redondeos de los marcos

    enum Central { Igual, Cambia, Soltada }

    /// <summary>Revisa un grupo y lo recoloca si ha cambiado algo.</summary>
    public void Revisar(Sesion s, Movimientos movimientos)
    {
        if (capas.Area(s) is not { } area)
        {
            colocador.Olvidar(s); // monitor desconectado
            return;
        }

        if (!ventanas.Existe(s.Centro) || !ventanas.Visible(s.Centro) || ventanas.Minimizada(s.Centro))
        {
            colocador.Soltar(s);
            return;
        }

        if (ventanas.EnOtroEscritorio(s.Centro) || ventanas.Maximizada(s.Centro))
        {
            return;
        }

        var central = RevisarCentral(s, area, movimientos);
        if (central == Central.Soltada)
        {
            return;
        }

        RevisarMiembros(s, area, movimientos, central == Central.Cambia);
    }

    Central RevisarCentral(Sesion s, Rectangle area, Movimientos movimientos)
    {
        var c = ventanas.Marco(s.Centro);
        if (c == s.EsperadoCentro)
        {
            s.CentroYaAcoplado = ventanas.AcopladaPorWindows(s.Centro);
            return Central.Igual;
        }

        // Con el grupo a medias, si Windows la acopla es que el usuario quiere colocarla él.
        if (s.Incompleta && LaHaAcoplado(s.Centro, s.EsperadoCentro, s.CentroYaAcoplado, movimientos))
        {
            estado.Sueltas.Add(s.Centro);
            colocador.Soltar(s);
            return Central.Soltada;
        }

        if (SeHaIdo(s, c, area))
        {
            colocador.Soltar(s);
            return Central.Soltada;
        }

        s.Libre = Rectangulos.Libre(s.Modo, c, s.Libre);
        return Central.Cambia;
    }

    /// <summary>¿La ha llevado a otro sitio? Si solo la ha estirado, sigue siendo la central.</summary>
    bool SeHaIdo(Sesion s, Rectangle c, Rectangle area)
    {
        bool mismoMonitor = capas.MonitorDe(s.Centro) == s.Monitor;
        if (!mismoMonitor)
        {
            return true;
        }

        if (s.Modo == Modo.AlLado)
        {
            return false; // va pegada a un lado: solo deja de ser la central si cambia de monitor
        }

        if (Distribuciones.Encima(s.Modo))
        {
            return !EnZonaCentral(c, area) && !distribucion.CabeEnL(area, c); // en L vale cualquier sitio mientras quede hueco para las demás
        }

        return !EnZonaCentral(c, area) && (c.Size == s.EsperadoCentro.Size || PegadaAlBorde(c, area));
    }

    static bool PegadaAlBorde(Rectangle c, Rectangle area) => c.Left <= area.Left + 2 || c.Right >= area.Right - 2;

    void RevisarMiembros(Sesion s, Rectangle area, Movimientos movimientos, bool cambia)
    {
        int antes = s.Miembros.Count;
        foreach (var m in s.Miembros.Where(m => !ventanas.Existe(m.Ventana) || !ventanas.Visible(m.Ventana)).ToList())
        {
            s.Miembros.Remove(m);
        }

        cambia |= s.Miembros.Count < antes; // en L, las que quedan se quedan su sitio (ver Formas)
        foreach (var m in s.Miembros.ToList())
        {
            cambia |= RevisarMiembro(s, m, area, movimientos);
        }

        if (s.Miembros.Count == 0 && antes > 0)
        {
            colocador.Soltar(s); // se han ido todas: no queda grupo
        }
        else if (cambia)
        {
            colocador.Colocar(s);
        }
        else
        {
            capas.Superponer(s);
        }
    }

    /// <summary>Devuelve si hay que recolocar el grupo por culpa de este miembro.</summary>
    bool RevisarMiembro(Sesion s, Miembro m, Rectangle area, Movimientos movimientos)
    {
        var h = m.Ventana;
        if (!capas.EnSuSitio(h) || ventanas.EnOtroEscritorio(h))
        {
            return false;
        }

        if (ventanas.Marco(h) == m.Esperado)
        {
            m.YaAcoplada = ventanas.AcopladaPorWindows(h);
            return false;
        }

        if (capas.MonitorDe(h) != s.Monitor)
        {
            s.Miembros.Remove(m);
            return false;
        }

        if (LaHaEstirado(m, movimientos))
        {
            Estirar(s, m, area);
            return true;
        }

        if (SeQuedaDondeEsta(s, m, movimientos))
        {
            s.Miembros.Remove(m); // se queda donde la ha puesto
            estado.Sueltas.Add(h);
            return true;
        }

        var r = ventanas.Marco(h);
        if (movimientos.Tocadas.Contains(h) && r.Size == m.Esperado.Size)
        {
            // Movida sin cambiar de tamaño: va al hueco más cercano.
            var destino = Esquinas.Todas.MinBy(e => Distancia(Medio(r), Medio(distribucion.Region(e, area, s.Libre, s.Modo, s.Divisiones))));
            if (destino != m.Esquina)
            {
                s.Mudar(m, destino, area);
            }
        }

        return true;
    }

    bool LaHaEstirado(Miembro m, Movimientos movimientos) =>
        movimientos.Arrastradas.Contains(m.Ventana) && !LaHaAcoplado(m.Ventana, m.Esperado, m.YaAcoplada, movimientos) && Estiramiento.EsEstirada(m.Esperado, ventanas.Marco(m.Ventana));

    /// <summary>
    /// El usuario ha estirado una vecina: la línea que toca se va con ella, como en la pantalla partida de Windows. Si es un borde
    /// de la central, cambia la central; si está entre dos vecinas, se reparten de otra forma. Por un borde de la pantalla, vuelve a su sitio.
    /// </summary>
    void Estirar(Sesion s, Miembro m, Rectangle area)
    {
        var centro = Rectangulos.Centro(area, s.Libre, s.Modo, s.Ocupadas);
        var barras = Barras.De(distribucion, area, centro, s.Modo, s.Divisiones, s.Ocupadas);
        foreach (var (barra, cuanto) in Estiramiento.Lineas(m.Esperado, ventanas.Marco(m.Ventana), barras, distribucion.Separacion + Holgura))
        {
            if (barra.Borde is { } borde)
            {
                centro = Estiramiento.Estirar(centro, area, borde, cuanto);
                s.Libre = Rectangulos.Libre(s.Modo, centro, s.Libre);
            }
            else if (barra.Divisor is { } divisor)
            {
                s.Divisiones = s.Divisiones.Con(divisor, barra.Posicion + cuanto, area, centro);
            }
        }
    }

    /// <summary>Con el grupo a medias, lo que el usuario acopla con Windows o lleva a mano se respeta.</summary>
    bool SeQuedaDondeEsta(Sesion s, Miembro m, Movimientos movimientos) =>
        s.Incompleta && (LaHaAcoplado(m.Ventana, m.Esperado, m.YaAcoplada, movimientos) || movimientos.Arrastradas.Contains(m.Ventana));

    /// <summary>
    /// ¿La ha acoplado el usuario con Windows? No si ya lo estaba (los grupos de Windows las acoplan todas) y solo la han estirado:
    /// el usuario por un borde, o Windows a la vez que otra que el usuario estira.
    /// </summary>
    bool LaHaAcoplado(nint h, Rectangle antes, bool yaAcoplada, Movimientos movimientos) =>
        ventanas.AcopladaPorWindows(h)
        && !(yaAcoplada && movimientos.Arrastradas.Count > 0 && Estiramiento.EsEstirada(antes, ventanas.Marco(h)));
}
