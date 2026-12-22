using System.Drawing;
using HyperWindows.Nucleo.Geometria;
using HyperWindows.Nucleo.Plataforma;

namespace HyperWindows.Nucleo.Grupos;

/// <summary>Respuestas para la guía, el panel, el tirador y la ventana de ajustes.</summary>
public sealed class ConsultaGrupos(EstadoGrupos estado, IVentanas ventanas, IPantallas pantallas, Distribucion distribucion) : IConsultaGrupos
{
    /// <inheritdoc/>
    public event EventHandler<Preferencia>? Preferido
    {
        add => estado.Preferido += value;
        remove => estado.Preferido -= value;
    }

    /// <inheritdoc/>
    public int Colocadas => estado.Sesiones.Sum(s => 1 + s.Miembros.Count);

    /// <inheritdoc/>
    public Estructura Estructura(Pantalla p, nint h)
    {
        var s = estado.DeMonitor(p.Nombre);
        if (s == null)
        {
            return new Estructura(estado.Modo, Rectangulos.CentroHabitual(p.Area));
        }

        if (s.Incompleta && !s.Contiene(h))
        {
            var modo = estado.ModoPara(s.Miembros.Count + 1);
            return new Estructura(modo, Rectangulos.Centro(p.Area, Acciones.LibreAlCrecer(s, p.Area), modo, s.Ocupadas), s.Divisiones, Entra: true, Libres: LibresPara(s, p, h));
        }

        if (s.CabeOtra && !s.Contiene(h))
        {
            var cuantas = Esquinas.Todas.ToDictionary(e => e, e => s.Miembros.Count(m => m.Esquina == e));
            var modo = estado.ModoPara(s.Miembros.Count + 1);
            return new Estructura(modo, Rectangulos.Centro(p.Area, s.Libre, modo, s.Ocupadas), s.Divisiones, Entra: true, cuantas, LibresPara(s, p, h));
        }

        return new Estructura(s.Modo, Rectangulos.Centro(p.Area, s.Libre, s.Modo, s.Ocupadas), s.Divisiones, Libres: s.Miembro(h) == null ? null : LibresPara(s, p, h));
    }

    /// <summary>Los huecos donde cabe la ventana. Con alguna minimizada, ninguno: al volver no tendría sitio.</summary>
    IReadOnlyList<Rectangle> LibresPara(Sesion s, Pantalla p, nint h)
    {
        if (s.Miembros.Any(m => ventanas.Minimizada(m.Ventana)))
        {
            return [];
        }

        var m = ventanas.Minimo(h);
        var minimo = new Size(Math.Max(m.Width, Reajuste.Minimo.Width), Math.Max(m.Height, Reajuste.Minimo.Height));
        return Huecos.De(p.Area, [.. s.Miembros.Select(x => x.Esperado), s.EsperadoCentro], distribucion.Separacion, minimo);
    }

    /// <inheritdoc/>
    public Sitio? SitioDe(nint h)
    {
        foreach (var s in estado.Sesiones)
        {
            if (s.Centro == h)
            {
                return new Sitio(s.Modo, null, s.Miembros.Count, s.Ocupadas);
            }

            if (s.Miembro(h) is { } m)
            {
                return new Sitio(s.Modo, m.Esquina, s.Miembros.Count, s.Ocupadas);
            }
        }

        return null;
    }

    /// <inheritdoc/>
    public IReadOnlyList<GrupoVisible> Grupos() =>
        [.. estado.Sesiones.Select(s => new GrupoVisible(s.Centro, s.Modo, s.Miembros.Select(m => m.Ventana).Append(s.Fondo?.Ventana ?? 0).ToHashSet(), BarrasDe(s), s.Ocupadas))];

    /// <summary>Las barras del grupo donde está ahora la central (que puede estar estirándose). Sin monitor o con formas del usuario, ninguna.</summary>
    IReadOnlyList<Barra> BarrasDe(Sesion s)
    {
        // Si el usuario ha estirado alguna, las líneas ya no son las de la distribución: se mueven tirando de los bordes.
        return pantallas.Buscar(s.Monitor) is { } p && !s.TieneFormas
            ? Barras.De(distribucion, p.Area, ventanas.Marco(s.Centro), s.Modo, s.Divisiones, s.Ocupadas)
            : [];
    }
}
