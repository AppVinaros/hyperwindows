using System.Drawing;
using HyperWindows.Nucleo.Geometria;
using HyperWindows.Nucleo.Plataforma;
using static HyperWindows.Nucleo.Geometria.Rectangulos;

namespace HyperWindows.Nucleo.Grupos;

/// <summary>Lo que el usuario pide a mano: centrar, colocar en un hueco, elegir distribución o estirar la central.</summary>
public sealed class Acciones(
    IVentanas ventanas, IOrdenVentanas orden, IAvisos avisos, Distribucion distribucion, EstadoGrupos estado,
    Planificador plan, Capas capas, Colocador colocador, Vecindario vecindario) : IAccionesGrupos
{
    /// <summary>Aviso cuando se pide algo con el programa en pausa.</summary>
    public const string AvisoPausa = "HyperWindows está en pausa. Actívalo desde su ventana.";

    /// <summary>Aviso cuando no hay ninguna ventana que centrar.</summary>
    public const string AvisoSinVentana = "No hay ninguna ventana que se pueda centrar.";

    /// <summary>Aviso cuando no hay vecinas que adaptar.</summary>
    public const string AvisoSinVecinas = "No hay otras ventanas a la vista en este monitor para adaptar.";

    // Tras soltar el tirador, las demás se recolocan enseguida.
    const int EsperaTirador = 100;

    /// <inheritdoc/>
    public void Alternar()
    {
        if (!estado.Activo)
        {
            avisos.Avisar(AvisoPausa);
            return;
        }

        var h = ventanas.Activa();
        if (!ventanas.Gestionable(h) || ventanas.Minimizada(h))
        {
            var visibles = ventanas.Visibles();
            h = visibles.Count > 0 ? visibles[0] : 0;
        }

        if (h == 0)
        {
            avisos.Avisar(AvisoSinVentana);
        }
        else if (estado.ConCentro(h) is { } propia)
        {
            estado.Sueltas.Add(h);
            colocador.Soltar(propia);
        }
        else
        {
            Centrar(h, null);
        }
    }

    /// <inheritdoc/>
    public void ColocarEn(nint h, Pantalla p, Modo? modo, Esquina? e, bool sustituye = false)
    {
        if (!ventanas.Gestionable(h))
        {
            return;
        }

        Preparar(h);
        SacarDeOtros(h, p);
        var s = estado.DeMonitor(p.Nombre) ?? Formar(h, p, modo ?? estado.Modo, e);
        if (s == null)
        {
            return;
        }

        if (modo is { } elegido)
        {
            Preferir(s, h, elegido);
        }

        if (e is { } esquina)
        {
            if (AEsquina(s, h, esquina, p.Area, sustituye))
            {
                colocador.Colocar(s);
            }
        }
        else if (s.Centro != h)
        {
            CambiarCentro(s, h, p.Area);
        }
        else
        {
            colocador.Colocar(s);
        }
    }

    /// <inheritdoc/>
    public void Rellenar(nint h, Pantalla p, Rectangle hueco)
    {
        if (!ventanas.Gestionable(h) || estado.DeMonitor(p.Nombre) is not { } s || s.Centro == h || (s.Miembro(h) == null && !s.CabeOtra))
        {
            return;
        }

        Preparar(h);
        SacarDeOtros(h, p);
        s.Rellenar(h, hueco, p.Area);
        colocador.Colocar(s);
    }

    void SacarDeOtros(nint h, Pantalla p)
    {
        foreach (var o in estado.Sesiones.Where(x => x.Monitor != p.Nombre).ToList())
        {
            Sacar(o, h);
        }
    }

    /// <summary>Lo que se elige en el panel vale para los grupos con ese número de ventanas, contando con la que se coloca.</summary>
    void Preferir(Sesion s, nint h, Modo modo)
    {
        if (s.Rellena && modo == s.Modo)
        {
            return; // la guía repite la del grupo: no la ha elegido para ese número
        }

        int n = s.Miembros.Count + (s.Contiene(h) ? 0 : 1);
        estado.Preferir(n, modo == s.Modo ? modo : Distribuciones.Adaptar(modo, n)); // la del grupo no la ha elegido ahora: si no vale, no se apunta
        s.Modo = estado.ModoPara(s.Miembros.Count);
    }

    /// <summary>Sin grupo, el panel enseña las de cuatro ventanas: si hay menos, la elegida se adapta a las que haya.</summary>
    void Preferir(int vecinas, Modo modo) =>
        estado.Preferir(vecinas, vecinas < Sesion.EsquinasLlenas ? Distribuciones.Adaptar(modo, vecinas) : modo);

    void Preparar(nint h)
    {
        ventanas.Activar(h);
        ventanas.Desmaximizar(h);
        estado.Sueltas.Remove(h);
    }

    /// <summary>Saca la ventana del grupo de otro monitor.</summary>
    void Sacar(Sesion o, nint h)
    {
        if (o.Centro == h)
        {
            colocador.Soltar(o);
        }
        else if (o.Miembro(h) is { } m)
        {
            o.Miembros.Remove(m);
        }
    }

    /// <summary>Todavía no hay grupo en el monitor: se forma si se puede. Devuelve el grupo si aún falta colocar la ventana.</summary>
    Sesion? Formar(nint h, Pantalla p, Modo modo, Esquina? e)
    {
        var habitual = CentroHabitual(p.Area);
        if (e is not { } esquina)
        {
            var v = vecindario.Vecinas(h, p);
            if (v.Count == 0)
            {
                ventanas.Mover(h, Rectangulos.Centro(p.Area, habitual, modo));
            }
            else
            {
                Preferir(v.Count, modo);
                colocador.Crear(h, p, habitual, v, modo);
            }

            return null;
        }

        // Ocupa su esquina y, si ya hay una ventana en el centro, se forma el grupo.
        var sitio = distribucion.Region(esquina, p.Area, habitual, modo);
        var centro = vecindario.CentroEn(p, h);
        if (centro == 0)
        {
            ventanas.Mover(h, Distribuciones.Encima(modo) ? sitio : Cuadrante(esquina, p.Area));
            return null;
        }

        var vecinas = vecindario.Vecinas(centro, p);
        vecinas[h] = sitio;
        Preferir(vecinas.Count, modo);
        var s = colocador.Crear(centro, p, ventanas.Marco(centro), vecinas, modo);
        return s.Miembro(h)?.Esquina == esquina ? null : s;
    }

    /// <summary>Lleva la ventana a una esquina del grupo. Devuelve si hay que recolocar.</summary>
    bool AEsquina(Sesion s, nint h, Esquina e, Rectangle area, bool sustituye)
    {
        var otro = s.Miembros.FirstOrDefault(m => m.Esquina == e && m.Ventana != h);
        if (s.Centro == h)
        {
            return CentralAEsquina(s, h, otro, e, area);
        }

        if (s.Miembro(h) is { } yo)
        {
            s.Mudar(yo, e, area);
        }
        else
        {
            s.Libre = LibreAlCrecer(s, area);
            Entrar(s, h, sustituye || !s.CabeOtra || s.Incompleta ? otro : null, e, area);
        }

        return true;
    }

    /// <summary>La central se va a una esquina y la que estaba allí pasa al centro. Si no hay nadie, el grupo se deshace.</summary>
    bool CentralAEsquina(Sesion s, nint h, Miembro? otro, Esquina e, Rectangle area)
    {
        if (otro == null)
        {
            colocador.Soltar(s);
            ventanas.Mover(h, Cuadrante(e, area));
            return false;
        }

        orden.Desfijar(h);
        (s.Centro, otro.Ventana) = (otro.Ventana, h);
        return true;
    }

    /// <summary>
    /// Llega una de fuera: la que estaba (<paramref name="otro"/>) pasa a una esquina libre o, si no hay, sale del grupo y se queda detrás.
    /// Null: no hay ninguna, o comparten la esquina (ver <see cref="Sesion.Equilibrar"/>).
    /// </summary>
    static void Entrar(Sesion s, nint h, Miembro? otro, Esquina e, Rectangle area)
    {
        Rectangle? forma = null;
        if (otro != null)
        {
            // Mejor la de al lado de la suya, para que se aparte sin cambiar de lado de la central.
            var alLado = s.Modo == Modo.Filas ? Formas.Horizontal(e) : Formas.Vertical(e);
            var libres = Esquinas.Todas.Where(x => s.Miembros.All(m => m.Esquina != x)).OrderBy(x => x != alLado).ToList();
            if (libres.Count > 0)
            {
                otro.Esquina = libres[0];
                otro.Original = Cuadrante(libres[0], area);
            }
            else
            {
                forma = otro.Propio; // la sustituye: se queda con su sitio tal como estaba
                s.Miembros.Remove(otro);
            }
        }

        s.Miembros.Add(new Miembro { Ventana = h, Esquina = e, Original = Cuadrante(e, area), Propio = forma });
    }

    /// <summary>
    /// Rectángulo de la central cuando entra otra ventana. Con una sola al lado puede ser casi toda la pantalla:
    /// se centra y se estrecha para que quede sitio a los dos lados.
    /// </summary>
    internal static Rectangle LibreAlCrecer(Sesion s, Rectangle area)
    {
        if (s.Modo != Modo.AlLado || (s.Libre.Left >= area.Left + Distribucion.AnchoMin && s.Libre.Right <= area.Right - Distribucion.AnchoMin))
        {
            return s.Libre;
        }

        int ancho = Math.Min(s.Libre.Width, area.Width - (2 * Distribucion.AnchoMin));
        return new Rectangle(area.Left + ((area.Width - ancho) / 2), s.Libre.Y, ancho, s.Libre.Height);
    }

    /// <summary>La ventana pasa al centro y la central ocupa su sitio (o la esquina con menos ventanas, si venía de fuera).</summary>
    void CambiarCentro(Sesion s, nint h, Rectangle area)
    {
        var m = s.Miembro(h);
        if (m == null)
        {
            s.Libre = LibreAlCrecer(s, area);
            var e = Esquinas.Todas.MinBy(q => s.Miembros.Count(x => x.Esquina == q));
            m = new Miembro { Ventana = h, Esquina = e, Original = Cuadrante(e, area) };
            s.Miembros.Add(m);
        }

        orden.Desfijar(s.Centro);
        m.Ventana = s.Centro;
        s.Centro = h;
        colocador.Colocar(s);
    }

    /// <inheritdoc/>
    public void Elegir(nint h, Modo modo)
    {
        if (!ventanas.Gestionable(h))
        {
            return;
        }

        ventanas.Activar(h);
        if (estado.ConCentro(h) is not { } s)
        {
            Centrar(h, modo);
        }
        else if (s.Modo == modo && !ventanas.Maximizada(h))
        {
            estado.Sueltas.Add(h);
            colocador.Soltar(s);
        }
        else
        {
            ventanas.Desmaximizar(h);
            estado.Preferir(s.Miembros.Count, modo);
            s.Modo = modo;
            colocador.Colocar(s);
        }
    }

    /// <summary>Hace central a la ventana: con el grupo que ya hay en su monitor, o con un grupo nuevo.</summary>
    void Centrar(nint h, Modo? modo)
    {
        estado.Sueltas.Remove(h);
        var p = capas.PantallaDe(h);
        if (estado.DeMonitor(p.Nombre) is { } s)
        {
            ventanas.Desmaximizar(h); // ya hay una central: se cambian el sitio
            if (modo is { } m)
            {
                Preferir(s, h, m);
            }

            CambiarCentro(s, h, p.Area);
            return;
        }

        var vecinas = vecindario.Vecinas(h, p);
        if (vecinas.Count == 0)
        {
            avisos.Avisar(AvisoSinVecinas);
            return;
        }

        ventanas.Desmaximizar(h);
        var r = ventanas.Marco(h);
        if (!EnZonaCentral(r, p.Area) || !Distribucion.DejaSitio(r, p.Area))
        {
            r = CentroHabitual(p.Area);
        }

        if (modo is { } elegido)
        {
            Preferir(vecinas.Count, elegido);
        }

        colocador.Crear(h, p, r, vecinas, estado.ModoPara(vecinas.Count));
    }

    /// <inheritdoc/>
    public void EmpezarEstirar(nint h) => estado.Moviendo = h;

    /// <inheritdoc/>
    public Rectangle Estirar(nint h, Rectangle inicio, Borde b, int d)
    {
        if (estado.ConCentro(h) is not { } s || capas.Area(s) is not { } area)
        {
            return Rectangle.Empty;
        }

        var n = Estiramiento.Estirar(inicio, area, b, d);
        if (ventanas.Marco(h) != n)
        {
            ventanas.Mover(h, n);
        }

        return n;
    }

    /// <inheritdoc/>
    public void Dividir(nint h, Divisor d, int posicion)
    {
        if (estado.ConCentro(h) is { } s && capas.Area(s) is { } area)
        {
            Cambiar(s, s.Divisiones.Con(d, posicion, area, Rectangulos.Centro(area, s.Libre, s.Modo, s.Ocupadas)));
        }
    }

    /// <inheritdoc/>
    public void Restablecer(nint h, Divisor d)
    {
        if (estado.ConCentro(h) is { } s)
        {
            Cambiar(s, s.Divisiones.Sin(d));
        }
    }

    void Cambiar(Sesion s, Divisiones nuevas)
    {
        if (nuevas != s.Divisiones || s.TieneFormas)
        {
            s.Divisiones = nuevas;
            s.OlvidarFormas(); // las líneas son de todas
            colocador.Colocar(s);
        }
    }

    /// <inheritdoc/>
    public void TerminarEstirar(nint h)
    {
        estado.Moviendo = 0;
        estado.Tocadas.Add(h); // como si la hubiera movido: las demás se recolocan
        plan.Esperar(EsperaTirador);
    }
}
