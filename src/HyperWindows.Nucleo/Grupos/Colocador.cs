using System.Drawing;
using HyperWindows.Nucleo.Geometria;
using HyperWindows.Nucleo.Plataforma;

namespace HyperWindows.Nucleo.Grupos;

/// <summary>Coloca cada grupo en su sitio, lo crea y lo suelta.</summary>
public sealed class Colocador(
    IVentanas ventanas, IOrdenVentanas orden, Distribucion distribucion, Encaje encaje, EstadoGrupos estado,
    Planificador plan, Capas capas, Cortes cortes)
{
    // Una tira demasiado baja o estrecha no sirve: entonces se queda en L.
    static readonly Size MinimoTira = new(280, 240);

    /// <summary>Las aplicaciones que no saben escribir en L se ajustan al mayor hueco libre, para que no se les tape nada.</summary>
    public bool AjustarOtras { get; set; } = true;

    /// <summary>Lleva la central y sus vecinas a su sitio, recorta y espera a que se asienten.</summary>
    public void Colocar(Sesion s)
    {
        if (capas.Area(s) is not { } area)
        {
            return;
        }

        var centro = Rectangulos.Centro(area, s.Libre, s.Modo);
        if (ventanas.Marco(s.Centro) != centro)
        {
            ventanas.Mover(s.Centro, centro);
        }

        var sitios = Encajar(s, area, centro);
        foreach (var g in s.Miembros.GroupBy(m => m.Esquina))
        {
            ColocarEsquina(s, g.Key, [.. g], area, centro, sitios);
        }

        cortes.Marcar();
        capas.Superponer(s, forzar: s.EsperadoCentro.IsEmpty); // recién creado: lo acaba de pedir el usuario
        plan.Asentar();
    }

    void ColocarEsquina(Sesion s, Esquina esquina, List<Miembro> l, Rectangle area, Rectangle centro, Dictionary<Esquina, Rectangle>? sitios)
    {
        var region = distribucion.Region(esquina, area, centro, s.Modo, s.Divisiones, s.Ocupadas);
        for (int i = 0; i < l.Count; i++)
        {
            var h = l[i].Ventana;
            if (capas.EnSuSitio(h))
            {
                ventanas.Mover(h, sitios?[esquina] ?? Sitio(s, h, Rectangulos.Trozo(region, i, l.Count), centro));
            }
        }
    }

    /// <summary>Sitio de una ventana suelta en su región: entera, o en el mayor hueco libre si no sabe ponerse en L.</summary>
    Rectangle Sitio(Sesion s, nint h, Rectangle r, Rectangle centro)
    {
        if (s.Modo != Modo.EnL || !AjustarOtras || ventanas.SabeFluir(h))
        {
            return r;
        }

        return Rectangulos.MayorLibre(r, distribucion.Hueco(centro), MinimoUtil(h)) ?? r;
    }

    Size MinimoUtil(nint h)
    {
        var m = ventanas.Minimo(h);
        return new Size(Math.Max(m.Width, MinimoTira.Width), Math.Max(m.Height, MinimoTira.Height));
    }

    /// <summary>Con una ventana en cada esquina, el brazo de la L que no usa una aplicación se lo quedan sus vecinas. Si falta alguna, null.</summary>
    Dictionary<Esquina, Rectangle>? Encajar(Sesion s, Rectangle area, Rectangle centro)
    {
        var l = s.Miembros.OrderBy(m => m.Esquina).ToList();
        if (!SePuedeEncajar(s, l))
        {
            return null;
        }

        var piezas = l.Select(m => Pieza(m, area, centro, s)).ToList();
        var reparto = encaje.Encajar(piezas, area, centro, s.Lados);
        s.Lados = reparto.Lados;
        return l.Select((m, i) => (m.Esquina, Sitio: reparto.Sitios[i])).ToDictionary(x => x.Esquina, x => x.Sitio);
    }

    bool SePuedeEncajar(Sesion s, List<Miembro> l) =>
        s.Modo == Modo.EnL && AjustarOtras && l.Count == Sesion.EsquinasLlenas
        && l.DistinctBy(m => m.Esquina).Count() == Sesion.EsquinasLlenas && !l.Any(m => ventanas.Minimizada(m.Ventana));

    Pieza Pieza(Miembro m, Rectangle area, Rectangle centro, Sesion s)
    {
        bool rigida = !ventanas.SabeFluir(m.Ventana);
        return new Pieza(distribucion.Region(m.Esquina, area, centro, s.Modo, s.Divisiones), rigida, rigida ? MinimoUtil(m.Ventana) : Size.Empty);
    }

    /// <summary>Crea un grupo con <paramref name="h"/> en el centro y las vecinas en la esquina más cercana, y lo coloca.</summary>
    public Sesion Crear(nint h, Pantalla p, Rectangle libre, IReadOnlyDictionary<nint, Rectangle> vecinas, Modo modo)
    {
        var esquinas = Esquinas.Asignar(vecinas, p.Area);
        var s = new Sesion { Monitor = p.Nombre, Centro = h, Libre = libre, Modo = modo };
        foreach (var (v, r) in vecinas)
        {
            s.Miembros.Add(new Miembro { Ventana = v, Esquina = esquinas[v], Original = r });
        }

        estado.Sesiones.Add(s);
        Colocar(s);
        return s;
    }

    /// <summary>Deshace el grupo: cada vecina vuelve a donde estaba y la central deja de ir encima.</summary>
    public void Soltar(Sesion s)
    {
        estado.Sesiones.Remove(s);
        s.QuitarFondo();
        orden.Desfijar(s.Centro);
        foreach (var m in s.Miembros.Where(m => ventanas.Existe(m.Ventana) && capas.EnSuSitio(m.Ventana)))
        {
            ventanas.Mover(m.Ventana, m.Original);
        }

        // La central vuelve al alto que tenía si el modo columnas la había estirado.
        if (s.Modo == Modo.Columnas && ventanas.Existe(s.Centro) && capas.EnSuSitio(s.Centro) && ventanas.Marco(s.Centro) == s.EsperadoCentro)
        {
            ventanas.Mover(s.Centro, s.Libre);
        }

        cortes.Marcar();
    }

    /// <summary>Quita el grupo sin mover nada (su monitor ya no está).</summary>
    public void Olvidar(Sesion s)
    {
        s.QuitarFondo();
        orden.Desfijar(s.Centro);
        estado.Sesiones.Remove(s);
    }
}
