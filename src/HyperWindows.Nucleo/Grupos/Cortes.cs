using System.Drawing;
using HyperWindows.Nucleo.Geometria;
using HyperWindows.Nucleo.Plataforma;

namespace HyperWindows.Nucleo.Grupos;

/// <summary>
/// Da forma de L a las vecinas de cada central en L, y les pone espejo a las Windows Terminal para que su texto rodee el corte.
/// También deja apuntado en cada ventana adónde vuelve, para que tras un cierre de golpe todo quede como al salir bien.
/// </summary>
public sealed class Cortes(IVentanas ventanas, IFormas formas, IEspejos espejos, IAvisos avisos, Distribucion distribucion, EstadoGrupos estado, Capas capas)
{
    /// <summary>Texto del aviso cuando no se pueden poner los espejos.</summary>
    public const string AvisoSinEspejo = "No se ha podido adaptar el texto de las terminales; las ventanas sí se adaptan.";

    readonly Dictionary<nint, nint> cortes = [];                          // ventana cortada → central que la corta
    readonly Dictionary<nint, (Size Ventana, Rectangle Hueco, int Radio)> puestas = []; // forma puesta a cada ventana, relativa a ella
    readonly Dictionary<nint, Rectangle> vueltas = [];                    // adónde vuelve cada ventana al soltar su grupo
    bool adaptarTexto = true;

    /// <summary>Hace fluir el texto de las Windows Terminal cortadas. Al apagarlo se quitan los espejos.</summary>
    public bool AdaptarTexto
    {
        get => adaptarTexto;
        set
        {
            adaptarTexto = value;
            if (value)
            {
                PonerEspejos();
            }
            else
            {
                espejos.QuitarTodos();
            }
        }
    }

    /// <summary>¿Es la ventana una cortada o la central que corta a otras?</summary>
    public bool Afecta(nint h) => cortes.ContainsKey(h) || cortes.ContainsValue(h);

    /// <summary>Vuelve a dejar la marca en cada ventana cortada (por ejemplo, al cambiar la separación).</summary>
    public void Remarcar()
    {
        foreach (var (h, c) in cortes)
        {
            formas.MarcarCorte(h, c, distribucion.Separacion);
        }
    }

    /// <summary>Pone al día qué ventanas se cortan: marca las nuevas, devuelve su forma a las que salen y recorta.</summary>
    public void Marcar()
    {
        AnotarVueltas();
        var ahora = new Dictionary<nint, nint>();
        foreach (var s in estado.Sesiones.Where(s => Distribuciones.Recorta(s.Modo)))
        {
            foreach (var m in s.Miembros)
            {
                ahora[m.Ventana] = s.Centro;
            }
        }

        foreach (var h in cortes.Keys.Where(h => !ahora.ContainsKey(h)).ToList())
        {
            Quitar(h);
        }

        foreach (var (h, c) in ahora.Where(x => cortes.GetValueOrDefault(x.Key) != x.Value))
        {
            formas.MarcarCorte(h, c, distribucion.Separacion);
            cortes[h] = c;
        }

        Recortar();
        PonerEspejos();
    }

    void AnotarVueltas()
    {
        var ahora = new Dictionary<nint, Rectangle>();
        foreach (var s in estado.Sesiones)
        {
            foreach (var m in s.Miembros)
            {
                ahora[m.Ventana] = m.Original;
            }

            if (Distribuciones.EstiraCentral(s.Modo) && !s.Libre.IsEmpty)
            {
                ahora[s.Centro] = s.Libre; // la distribución la estira: vuelve a su tamaño
            }
        }

        foreach (var h in vueltas.Keys.Where(h => !ahora.ContainsKey(h)).ToList())
        {
            if (ventanas.Existe(h))
            {
                formas.RecordarVuelta(h, Rectangle.Empty);
            }

            vueltas.Remove(h);
        }

        foreach (var (h, r) in ahora.Where(x => vueltas.GetValueOrDefault(x.Key) != x.Value))
        {
            formas.RecordarVuelta(h, r);
            vueltas[h] = r;
        }
    }

    void Quitar(nint h)
    {
        if (ventanas.Existe(h))
        {
            formas.MarcarCorte(h, 0, 0);
            if (puestas.ContainsKey(h))
            {
                formas.Recortar(h, Rectangle.Empty, 0);
            }
        }

        cortes.Remove(h);
        espejos.Quitar(h);
        puestas.Remove(h);
    }

    /// <summary>Quita a cada vecina el trozo que ocupa la central. Se llama también mientras se arrastra: no cambia tamaños.</summary>
    public void Recortar()
    {
        foreach (var (h, centro) in cortes.Where(x => Vivas(x.Key, x.Value)))
        {
            var w = ventanas.Exterior(h);
            var hueco = Hueco(h, centro, w);
            var forma = hueco.IsEmpty ? default : (w.Size, new Rectangle(hueco.X - w.X, hueco.Y - w.Y, hueco.Width, hueco.Height), distribucion.RadioCorte);
            if (puestas.GetValueOrDefault(h) != forma && formas.Recortar(h, hueco, distribucion.RadioCorte))
            {
                puestas[h] = forma;
            }
        }

        foreach (var s in estado.Sesiones)
        {
            capas.PonerFondo(s);
        }
    }

    bool Vivas(nint h, nint centro) =>
        ventanas.Existe(h) && ventanas.Existe(centro) && !ventanas.Minimizada(h) && !ventanas.Minimizada(centro);

    /// <summary>Trozo a quitar, en coordenadas de pantalla. Vacío mientras se arrastra, si alguna está maximizada o si no se tocan.</summary>
    Rectangle Hueco(nint h, nint centro, Rectangle exterior)
    {
        var hueco = distribucion.Hueco(ventanas.Marco(centro));
        bool entera = h == estado.Moviendo || ventanas.Maximizada(h) || ventanas.Maximizada(centro) || !hueco.IntersectsWith(exterior);
        return entera ? Rectangle.Empty : hueco;
    }

    // Windows Terminal no sabe escribir en L: una capa por ventana copia su texto y lo recoloca.
    void PonerEspejos()
    {
        if (!adaptarTexto)
        {
            return;
        }

        foreach (var h in cortes.Keys.Where(ventanas.EsWindowsTerminal))
        {
            if (!espejos.Poner(h))
            {
                adaptarTexto = false;
                avisos.Avisar(AvisoSinEspejo);
                return;
            }
        }
    }
}
