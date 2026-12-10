using System.Drawing;
using HyperWindows.Nucleo.Geometria;
using HyperWindows.Nucleo.Plataforma;

namespace HyperWindows.Nucleo.Grupos;

/// <summary>Plancha de fondo de cada grupo y orden de apilado de la central.</summary>
public sealed class Capas(IVentanas ventanas, IPantallas pantallas, IOrdenVentanas orden, IFabricaFondos fondos, Distribucion distribucion, EstadoGrupos estado)
{
    /// <summary>Ajusta la plancha (separaciones y contornos, en cualquier distribución) a la central y a las vecinas que se ven.</summary>
    public void PonerFondo(Sesion s)
    {
        if (pantallas.Buscar(s.Monitor) is not { } pantalla)
        {
            s.QuitarFondo();
            return;
        }

        var vecinas = s.Miembros.Where(m => m.Ventana != estado.Moviendo && SeVe(m.Ventana)).Select(m => ventanas.Marco(m.Ventana)).ToList();
        (s.Fondo ??= fondos.Crear()).Seguir(s.Centro, vecinas, distribucion.Separacion, pantalla.Area, vecinas.Count >= Sesion.EsquinasLlenas && estado.Moviendo == 0);
    }

    /// <summary>¿Se ve en su sitio (ni escondida, ni minimizada, ni maximizada, ni en otro escritorio)?</summary>
    public bool SeVe(nint h) => ventanas.Visible(h) && EnSuSitio(h) && !ventanas.EnOtroEscritorio(h);

    /// <summary>¿Ni minimizada ni maximizada? Solo entonces se la puede colocar.</summary>
    public bool EnSuSitio(nint h) => !ventanas.Minimizada(h) && !ventanas.Maximizada(h);

    /// <summary>En L, la central va por encima de sus vecinas, pero solo mientras se trabaja con ese grupo.</summary>
    /// <param name="s">El grupo.</param>
    /// <param name="forzar">Ponerla encima aunque la activa sea otra (recién creado: lo acaba de pedir el usuario).</param>
    public void Superponer(Sesion s, bool forzar = false)
    {
        if (!Distribuciones.Encima(s.Modo))
        {
            orden.Desfijar(s.Centro); // fuera de L nadie tapa a nadie: la central no tiene que ir encima
            PonerFondo(s);
            return;
        }

        var activa = ventanas.Activa();
        if (s.Miembro(estado.Moviendo) != null)
        {
            orden.Desfijar(s.Centro, estado.Moviendo); // la que se arrastra va entera y por encima
        }
        else if (forzar || DelGrupo(s, activa))
        {
            orden.Fijar(s.Centro);
            Juntar(s, activa);
        }
        else if (DelanteEnSuMonitor(s, activa))
        {
            orden.Desfijar(s.Centro, activa);
        }

        PonerFondo(s);
    }

    /// <summary>
    /// Como en los grupos de Windows: al activar una del grupo, las demás suben detrás de ella, para que ninguna otra
    /// aplicación asome entre las vecinas. La central va encima (fijada) y la plancha justo debajo de ella.
    /// </summary>
    void Juntar(Sesion s, nint activa)
    {
        nint tras = s.Miembro(activa) != null ? activa : 0;
        foreach (var m in s.Miembros.Where(m => m.Ventana != activa && SeVe(m.Ventana)))
        {
            orden.PonerDetras(m.Ventana, tras);
            tras = m.Ventana;
        }
    }

    bool DelGrupo(Sesion s, nint activa) => activa == s.Centro || (s.Miembro(activa) != null && !ventanas.Maximizada(activa));

    bool DelanteEnSuMonitor(Sesion s, nint activa) =>
        activa != 0 && !ventanas.SiempreEncima(activa) && pantallas.De(ventanas.Marco(activa)).Nombre == s.Monitor;

    /// <summary>Monitor en el que está la ventana.</summary>
    public string MonitorDe(nint h) => pantallas.De(ventanas.Marco(h)).Nombre;

    /// <summary>Pantalla en la que está la ventana.</summary>
    public Pantalla PantallaDe(nint h) => pantallas.De(ventanas.Marco(h));

    /// <summary>Zona de trabajo del monitor del grupo, o null si se ha desconectado.</summary>
    public Rectangle? Area(Sesion s) => pantallas.Buscar(s.Monitor)?.Area;
}
