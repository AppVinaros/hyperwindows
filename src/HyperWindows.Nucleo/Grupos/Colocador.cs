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

        Ajustar(s);
        s.RevisarFormas(area);
        var centro = Rectangulos.Centro(area, s.Libre, s.Modo, s.Ocupadas);
        if (ventanas.Marco(s.Centro) != (s.CentroPropio ?? centro))
        {
            ventanas.Mover(s.Centro, s.CentroPropio ?? centro);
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

    /// <summary>
    /// La distribución depende de cuántas ventanas haya: la que el usuario eligió para ese número. Las que usan puestos fijos
    /// (el abanico) reparten a las ventanas de izquierda a derecha.
    /// </summary>
    void Ajustar(Sesion s)
    {
        s.Modo = estado.ModoPara(s.Miembros.Count);
        Repartir(s);
        if (Distribuciones.Puestos(s.Modo) is not { } puestos || s.Miembros.Count != puestos.Count || s.Ocupadas.SetEquals(puestos))
        {
            return;
        }

        // A igual altura de izquierda a derecha, la de más arriba primero.
        var deIzquierdaADerecha = s.Miembros.OrderBy(m => Rectangulos.Medio(ventanas.Marco(m.Ventana)).X).ThenBy(m => ventanas.Marco(m.Ventana).Y).ToList();
        for (int i = 0; i < puestos.Count; i++)
        {
            deIzquierdaADerecha[i].Esquina = puestos[i];
        }
    }

    /// <summary>
    /// En columnas y en filas, si han quedado todas al mismo lado de la central, una pasa al otro para que no quede vacío.
    /// Se mueve la de abajo (o la de la derecha), pero mejor no la activa: es la que el usuario acaba de colocar.
    /// </summary>
    void Repartir(Sesion s)
    {
        bool columnas = s.Modo == Modo.Columnas;
        if ((!columnas && s.Modo != Modo.Filas) || s.Miembros.Count < 2)
        {
            return;
        }

        Func<Esquina, bool> lado = columnas ? Rectangulos.EsDerecha : Rectangulos.EsAbajo, puesto = columnas ? Rectangulos.EsAbajo : Rectangulos.EsDerecha;
        if (s.Miembros.DistinctBy(m => lado(m.Esquina)).Count() > 1)
        {
            return;
        }

        var activa = ventanas.Activa();
        var otra = s.Miembros.OrderBy(m => m.Ventana == activa).ThenByDescending(m => puesto(m.Esquina)).First();
        otra.Esquina = columnas ? Formas.Horizontal(otra.Esquina) : Formas.Vertical(otra.Esquina);
    }

    void ColocarEsquina(Sesion s, Esquina esquina, List<Miembro> l, Rectangle area, Rectangle centro, Dictionary<Esquina, Rectangle>? sitios)
    {
        var region = distribucion.Region(esquina, area, centro, s.Modo, s.Divisiones, s.Ocupadas);
        for (int i = 0; i < l.Count; i++)
        {
            var h = l[i].Ventana;
            if (capas.EnSuSitio(h))
            {
                ventanas.Mover(h, l[i].Propio ?? sitios?[esquina] ?? Sitio(s, h, Rectangulos.Trozo(region, i, l.Count), centro));
            }
        }
    }

    /// <summary>Sitio de una ventana suelta en su región: entera, o en el mayor hueco libre si no sabe ponerse en L.</summary>
    Rectangle Sitio(Sesion s, nint h, Rectangle r, Rectangle centro)
    {
        if (!Distribuciones.Recorta(s.Modo) || !AjustarOtras || ventanas.SabeFluir(h))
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
        Distribuciones.Recorta(s.Modo) && AjustarOtras && l.Count == Sesion.EsquinasLlenas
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

        // La central vuelve al tamaño que tenía si la distribución la había estirado.
        if (Distribuciones.EstiraCentral(s.Modo) && ventanas.Existe(s.Centro) && capas.EnSuSitio(s.Centro) && ventanas.Marco(s.Centro) == s.EsperadoCentro)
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
