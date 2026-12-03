using System.IO;
using static HyperWindows.Distribucion;
namespace HyperWindows;

class Miembro
{
    public nint H;
    public Esquina Esquina;
    public Rectangle Original;   // a dónde vuelve al soltar
    public Rectangle Esperado;   // dónde quedó tras colocarla; si cambia, la ha movido el usuario
}

class Sesion
{
    public required string Monitor;
    public nint Centro;
    public Modo Modo;
    public Rectangle Libre;      // rectángulo que el usuario dio a la central
    public Rectangle EsperadoCentro;
    public List<Miembro> Miembros = [];
    public Fondo? Fondo;         // solo en L
    public Dictionary<nint, Doblez> Dobleces = []; // en L: la franja estrechada de cada aplicación
    public int[]? Lados;         // en L: a qué lado de la central está cada esquina (ver Encajar)
}

class Motor : IDisposable
{
    const uint PRIMER_PLANO = 0x3, INI_MOVER = 0xA, FIN_MOVER = 0xB, MINIMIZA = 0x16, RESTAURA = 0x17, DESTRUYE = 0x8001, ESCONDE = 0x8003, UBICACION = 0x800B;

    public Modo Modo { get; private set; }
    bool activo = true;
    /// En pausa, todo vuelve a su sitio y no se toca ninguna ventana.
    public bool Activo
    {
        get => activo;
        set
        {
            if (activo == value) return;
            activo = value;
            Reiniciar();
        }
    }
    /// Suelta todo y vuelve a empezar con los ajustes de ahora.
    public void Reiniciar()
    {
        foreach (var s in sesiones.ToList()) Soltar(s);
        sueltas.Clear(); tocadas.Clear(); porColocar.Clear(); porMirar.Clear();
        moviendo = 0;
        if (activo) Automatico = automatico;
    }
    /// Recoloca lo que ya está en la estructura (separación, contorno…).
    public void Refrescar()
    {
        foreach (var (h, c) in cortes) Win32.MarcarCorte(h, c);
        foreach (var s in sesiones) Colocar(s);
    }
    public int Colocadas => sesiones.Sum(s => 1 + s.Miembros.Count);
    public bool Huecos { get => guia.Activa; set => guia.Activa = value; }

    bool automatico;
    public bool Automatico
    {
        get => automatico;
        set { automatico = value; if (value && activo) { porMirar.UnionWith(Win32.Ventanas()); Programar(); } } // lo que ya esté colocado también cuenta
    }
    public Action<string> Aviso = _ => { };

    readonly List<Sesion> sesiones = [];
    readonly HashSet<nint> tocadas = [];
    readonly HashSet<nint> porMirar = []; // candidatas a central sin que nadie las haya arrastrado
    readonly HashSet<nint> sueltas = [];  // el usuario las soltó a propósito: no volver a cogerlas hasta que las mueva
    readonly System.Windows.Forms.Timer reloj = new() { Interval = 120 };
    readonly Win32.EventoProc proc; // referencia viva: si la recoge el GC, Windows llama a memoria liberada
    readonly List<nint> hooks = [];
    readonly Guia guia;
    readonly Dictionary<nint, (Screen Pantalla, Modo Modo, Esquina? Esquina)> porColocar = []; // soltadas sobre un hueco iluminado
    nint moviendo;
    long asentarHasta;
    bool porAnotar;

    public Motor(Modo modo)
    {
        Modo = modo;
        proc = AlEvento;
        guia = new Guia(this);
        Win32.LimpiarRestos();
        foreach (var (a, b) in new[] { (PRIMER_PLANO, PRIMER_PLANO), (INI_MOVER, FIN_MOVER), (MINIMIZA, RESTAURA), (DESTRUYE, DESTRUYE), (ESCONDE, ESCONDE), (UBICACION, UBICACION) })
            hooks.Add(Win32.SetWinEventHook(a, b, 0, proc, 0, 0, 0));
        reloj.Tick += (_, _) => Tic();
    }

    void AlEvento(nint hook, uint ev, nint h, int obj, int hijo, uint hilo, uint t)
    {
        if (!activo || h == 0 || obj != 0 || hijo != 0) return;
        if (ev == PRIMER_PLANO) { foreach (var s in sesiones) Superponer(s); porMirar.Add(h); Programar(); return; }
        if (ev == INI_MOVER) 
        {
            moviendo = h;
            guia.Empezar(h);
            if (sesiones.FirstOrDefault(x => x.Miembros.Any(m => m.H == h)) is { } suya) { Superponer(suya); Recortar(); } // va entera y por encima
            return;
        }
        if (ev == FIN_MOVER) 
        {
            moviendo = 0;
            if (guia.Terminar(h) is { } d) porColocar[h] = d;
            tocadas.Add(h);
            Programar();
            return;
        }
        if (ev == RESTAURA) { tocadas.Add(h); Programar(); return; }
        if (ev == UBICACION && (cortes.ContainsKey(h) || cortes.ContainsValue(h))) Recortar();
        if (sesiones.Any(s => s.Centro == h || s.Miembros.Any(m => m.H == h))) Programar();
    }

    void Programar() { reloj.Stop(); reloj.Start(); }

    void Tic()
    {
        if (moviendo != 0 && Win32.IsWindow(moviendo)) return; // se adapta al soltar, no mientras se arrastra
        moviendo = 0;
        if (Environment.TickCount64 < asentarHasta) return;
        reloj.Stop();
        if (porAnotar)
        {
            porAnotar = false;
            foreach (var s in sesiones)
            {
                if (!tocadas.Contains(s.Centro)) s.EsperadoCentro = Win32.Marco(s.Centro);
                foreach (var m in s.Miembros) if (!tocadas.Contains(m.H)) m.Esperado = Win32.Marco(m.H);
            }
        }
        var movidas = tocadas.ToList();
        tocadas.Clear();
        if (porColocar.Count > 0)
        {
            var l = porColocar.ToList();
            porColocar.Clear();
            foreach (var (h, d) in l) ColocarEn(h, d.Pantalla, d.Modo, d.Esquina);
            MarcarCortes();
            Programar();
            return;
        }
        foreach (var s in sesiones.ToList()) Revisar(s, movidas);
        MarcarCortes();
        var candidatas = movidas.Concat(Win32.Ventanas().Where(porMirar.Contains)).Distinct().ToList(); // de arriba abajo
        porMirar.Clear();
        sueltas.RemoveWhere(h => !Win32.IsWindow(h));
        if (Automatico) foreach (var h in candidatas)
        {
            bool movida = movidas.Contains(h);
            if (sueltas.Contains(h))
            {
                if (!movida || !Win32.IsWindow(h) || !EnZonaCentral(Win32.Marco(h), Pantalla(h).WorkingArea)) continue;
                sueltas.Remove(h); // la ha vuelto a llevar al centro
            }
            ProbarAutomatico(h, movida);
        }
    }

    readonly Dictionary<nint, nint> cortes = [];
    void MarcarCortes()
    {
        var ahora = new Dictionary<nint, nint>();
        foreach (var s in sesiones.Where(s => s.Modo == Modo.EnL)) foreach (var m in s.Miembros) ahora[m.H] = s.Centro;
        foreach (var h in cortes.Keys.Where(h => !ahora.ContainsKey(h)).ToList()) 
        {
            if (Win32.IsWindow(h)) { Win32.MarcarCorte(h, 0); if (formas.ContainsKey(h)) Win32.Recortar(h, Rectangle.Empty); }
            cortes.Remove(h);
            QuitarEspejo(h);
            formas.Remove(h);
        }
        foreach (var (h, c) in ahora)
            if (cortes.GetValueOrDefault(h) != c) { Win32.MarcarCorte(h, c); cortes[h] = c; }
        Recortar();
        PonerEspejos();
    }

    // Windows Terminal no sabe escribir en L: una capa por ventana copia su texto y lo recoloca.
    readonly Dictionary<nint, System.Diagnostics.Process> espejos = [];
    bool adaptarTexto = true;
    public bool AdaptarTexto
    {
        get => adaptarTexto;
        set { adaptarTexto = value; if (value) PonerEspejos(); else foreach (var h in espejos.Keys.ToList()) QuitarEspejo(h); }
    }
    void PonerEspejos()
    {
        if (!adaptarTexto) return;
        foreach (var h in cortes.Keys)
        {
            if (espejos.ContainsKey(h) || Win32.Clase(h) != "CASCADIA_HOSTING_WINDOW_CLASS") continue;
            try { espejos[h] = System.Diagnostics.Process.Start(Environment.ProcessPath!, $"--espejo {h}"); }
            catch (System.ComponentModel.Win32Exception) { adaptarTexto = false; Aviso("No se ha podido adaptar el texto de las terminales; las ventanas sí se adaptan."); return; }
        }
    }
    void QuitarEspejo(nint h)
    {
        if (!espejos.Remove(h, out var p)) return;
        try { if (!p.HasExited) p.Kill(); } catch (Exception e) when (e is InvalidOperationException or System.ComponentModel.Win32Exception) { }
        p.Dispose();
    }

    readonly Dictionary<nint, (Size, Rectangle)> formas = []; // forma puesta a cada ventana, relativa a ella

    void PonerFondo(Sesion s)
    {
        if (s.Modo != Modo.EnL || Area(s) is not { } area) { QuitarFondo(s); return; }
        var vecinas = s.Miembros.Where(m => m.H != moviendo && Win32.IsWindowVisible(m.H) && !Win32.IsIconic(m.H) && !Win32.IsZoomed(m.H) && !Win32.Oculta(m.H))
            .Select(m => Win32.Marco(m.H)).ToList();
        (s.Fondo ??= new Fondo()).Seguir(s.Centro, vecinas, Separacion, area, vecinas.Count >= 4 && moviendo == 0);
        PonerDobleces(s);
    }
    static void QuitarFondo(Sesion s)
    {
        s.Fondo?.Dispose(); s.Fondo = null;
        foreach (var d in s.Dobleces.Values) d.Dispose();
        s.Dobleces.Clear();
    }

    /// Cómo se dobla una ventana ahora mismo, o null si no toca.
    (Rectangle Origen, Rectangle Destino)? Doblada(nint h, nint centro) => !doblarOtras || !Win32.Doblable(h) ? null
        : Doblar(Win32.Marco(h), Rectangle.Inflate(Win32.Marco(centro), Separacion, Separacion));

    /// Las capas van justo debajo del fondo, una detrás de otra.
    void PonerDobleces(Sesion s)
    {
        nint tras = s.Fondo!.Handle;
        var puestas = new HashSet<nint>();
        if (s.Fondo.Visible)
            foreach (var m in s.Miembros)
            {
                if (m.H == moviendo || !Win32.IsWindowVisible(m.H) || Win32.IsIconic(m.H) || Win32.IsZoomed(m.H) || Win32.Oculta(m.H) || Doblada(m.H, s.Centro) is not { } d) continue;
                if (!s.Dobleces.TryGetValue(m.H, out var capa)) s.Dobleces[m.H] = capa = new Doblez(m.H);
                capa.Seguir(Win32.Marco(m.H), d.Origen, d.Destino, tras);
                tras = capa.Handle;
                puestas.Add(m.H);
            }
        foreach (var h in s.Dobleces.Keys.Where(h => !puestas.Contains(h)).ToList()) { s.Dobleces[h].Dispose(); s.Dobleces.Remove(h); }
    }

    /// Quita a cada vecina el trozo que ocupa la central. Se llama también mientras se arrastra: no cambia tamaños.
    void Recortar()
    {
        foreach (var (h, centro) in cortes)
        {
            if (!Win32.IsWindow(h) || !Win32.IsWindow(centro) || Win32.IsIconic(h) || Win32.IsIconic(centro)) continue;
            var w = Win32.Ventana(h);
            var hueco = Rectangle.Inflate(Win32.Marco(centro), Separacion, Separacion);
            if (h == moviendo || Win32.IsZoomed(h) || Win32.IsZoomed(centro) || !hueco.IntersectsWith(w) || Doblada(h, centro) != null) hueco = Rectangle.Empty; // doblada se ve entera
            var forma = hueco.IsEmpty ? (Size.Empty, Rectangle.Empty) : (w.Size, new Rectangle(hueco.X - w.X, hueco.Y - w.Y, hueco.Width, hueco.Height));
            if (formas.GetValueOrDefault(h) == forma) continue;
            if (Win32.Recortar(h, hueco)) formas[h] = forma;
        }
        foreach (var s in sesiones) PonerFondo(s);
    }

    static Screen Pantalla(nint h) => Screen.FromRectangle(Win32.Marco(h));
    static Rectangle? Area(Sesion s) => Screen.AllScreens.FirstOrDefault(p => p.DeviceName == s.Monitor)?.WorkingArea;

    void Revisar(Sesion s, List<nint> movidas)
    {
        if (Area(s) is not { } area) { QuitarFondo(s); Win32.Desfijar(s.Centro); sesiones.Remove(s); return; } // monitor desconectado
        if (!Win32.IsWindow(s.Centro) || !Win32.IsWindowVisible(s.Centro) || Win32.IsIconic(s.Centro)) { Soltar(s); return; }
        if (Win32.Oculta(s.Centro) || Win32.IsZoomed(s.Centro)) return;

        bool cambia = false;
        var c = Win32.Marco(s.Centro);
        if (c != s.EsperadoCentro)
        {
            if (s.Modo == Modo.EnL && Pantalla(s.Centro).DeviceName == s.Monitor)
            {
                // En L vale cualquier sitio de la pantalla mientras quede hueco para las demás.
                if (!EnZonaCentral(c, area) && !CabeEnL(area, c)) { Soltar(s); return; }
            }
            else
            if (Pantalla(s.Centro).DeviceName != s.Monitor || (!EnZonaCentral(c, area) && (c.Size == s.EsperadoCentro.Size || c.Left <= area.Left + 2 || c.Right >= area.Right - 2)))
            {
                Soltar(s); // la ha llevado a otro sitio; si solo la ha estirado, sigue siendo la central
                return;
            }
            s.Libre = s.Modo == Modo.Columnas ? new Rectangle(c.X, s.Libre.Y, c.Width, s.Libre.Height) : c;
            cambia = true;
        }
        s.Miembros.RemoveAll(m => !Win32.IsWindow(m.H) || !Win32.IsWindowVisible(m.H));
        foreach (var m in s.Miembros.ToList())
        {
            if (Win32.IsIconic(m.H) || Win32.IsZoomed(m.H) || Win32.Oculta(m.H)) continue;
            var r = Win32.Marco(m.H);
            if (r == m.Esperado) continue;
            if (Pantalla(m.H).DeviceName != s.Monitor) { s.Miembros.Remove(m); continue; }
            cambia = true;
            if (!movidas.Contains(m.H) || r.Size != m.Esperado.Size) continue; // redimensionada: vuelve a su sitio
            var destino = Enum.GetValues<Esquina>().MinBy(e => Distancia(Medio(r), Medio(Region(e, area, s.Libre, s.Modo))));
            if (destino == m.Esquina) continue;
            if (s.Miembros.FirstOrDefault(o => o.Esquina == destino) is { } otro)
            {
                otro.Esquina = m.Esquina;
                (otro.Original, m.Original) = (m.Original, otro.Original);
            }
            else m.Original = Cuadrante(destino, area);
            m.Esquina = destino;
        }
        if (cambia) Colocar(s); else Superponer(s);
    }

    /// En L: la central va por encima de sus vecinas, pero solo mientras se trabaja con ese grupo.
    void Superponer(Sesion s, bool forzar = false)
    {
        if (s.Modo != Modo.EnL) { Win32.Desfijar(s.Centro); QuitarFondo(s); return; }
        var activa = Win32.GetForegroundWindow();
        bool delGrupo = activa == s.Centro || (s.Miembros.Any(m => m.H == activa) && !Win32.IsZoomed(activa));
        if (s.Miembros.Any(m => m.H == moviendo)) Win32.Desfijar(s.Centro, moviendo);
        else if (delGrupo || forzar) Win32.Fijar(s.Centro);
        else if (activa != 0 && !Win32.SiempreEncima(activa) && Pantalla(activa).DeviceName == s.Monitor) Win32.Desfijar(s.Centro, activa);
        PonerFondo(s);
    }

    void Colocar(Sesion s)
    {
        if (Area(s) is not { } area) return;
        var centro = Centro(area, s.Libre, s.Modo);
        if (Win32.Marco(s.Centro) != centro) Win32.Mover(s.Centro, centro);
        var encaje = Encaje(s, area, centro);
        foreach (var g in s.Miembros.GroupBy(m => m.Esquina))
        {
            var region = Region(g.Key, area, centro, s.Modo);
            var l = g.ToList();
            for (int i = 0; i < l.Count; i++)
                if (!Win32.IsIconic(l[i].H) && !Win32.IsZoomed(l[i].H)) Win32.Mover(l[i].H, encaje?[g.Key] ?? Sitio(s, l[i].H, Trozo(region, i, l.Count), centro));
        }
        MarcarCortes();
        Superponer(s, forzar: s.EsperadoCentro.IsEmpty); // recién creada: la acaba de pedir el usuario
        Asentar();
    }

    bool doblarOtras;
    /// Los navegadores y similares ocupan su L entera, con la franja de al lado de la central estrechada.
    public bool DoblarOtras
    {
        get => doblarOtras;
        set { if (doblarOtras == value) return; doblarOtras = value; Refrescar(); }
    }

    bool ajustarOtras = true;
    /// Las aplicaciones que no saben escribir en L se ajustan al mayor hueco libre, para que no se les tape nada.
    public bool AjustarOtras
    {
        get => ajustarOtras;
        set { if (ajustarOtras == value) return; ajustarOtras = value; Refrescar(); }
    }

    Rectangle Sitio(Sesion s, nint h, Rectangle r, Rectangle centro)
    {
        if (s.Modo != Modo.EnL || Win32.EsTerminal(h) || (doblarOtras && Win32.Doblable(h) && Doblar(r, Rectangle.Inflate(centro, Separacion, Separacion)) != null) || !ajustarOtras) return r;
        return MayorLibre(r, Rectangle.Inflate(centro, Separacion, Separacion), MinimoUtil(h)) ?? r;
    }

    // Una tira demasiado baja o estrecha no sirve: entonces se queda en L.
    static Size MinimoUtil(nint h) { var m = Win32.Minimo(h); return new Size(Math.Max(m.Width, 280), Math.Max(m.Height, 240)); }

    /// Con una ventana en cada esquina, el brazo de la L que no usa una aplicación se lo quedan sus vecinas. Si falta alguna, null.
    Dictionary<Esquina, Rectangle>? Encaje(Sesion s, Rectangle area, Rectangle centro)
    {
        var l = s.Miembros.OrderBy(m => m.Esquina).ToList();
        if (s.Modo != Modo.EnL || doblarOtras || !ajustarOtras || l.Count != 4 || l.DistinctBy(m => m.Esquina).Count() != 4 || l.Any(m => Win32.IsIconic(m.H))) return null;
        var piezas = l.Select(m =>
        {
            bool rigida = !Win32.EsTerminal(m.H);
            return new Pieza(Region(m.Esquina, area, centro, s.Modo), rigida, rigida ? MinimoUtil(m.H) : Size.Empty);
        }).ToArray();
        var (sitios, lados) = Encajar(piezas, area, centro, s.Lados);
        s.Lados = lados;
        return l.Select((m, i) => (m.Esquina, sitios[i])).ToDictionary(x => x.Esquina, x => x.Item2);
    }

    // Las apps tardan en aplicar el tamaño (y algunas imponen un mínimo): se anota dónde acaban de verdad.
    void Asentar() { porAnotar = true; asentarHasta = Environment.TickCount64 + 350; Programar(); }

    void Soltar(Sesion s)
    {
        sesiones.Remove(s);
        QuitarFondo(s);
        Win32.Desfijar(s.Centro);
        foreach (var m in s.Miembros)
            if (Win32.IsWindow(m.H) && !Win32.IsIconic(m.H) && !Win32.IsZoomed(m.H)) Win32.Mover(m.H, m.Original);
        // La central vuelve al alto que tenía si el modo columnas la había estirado.
        if (s.Modo == Modo.Columnas && Win32.IsWindow(s.Centro) && !Win32.IsIconic(s.Centro) && !Win32.IsZoomed(s.Centro)
            && Win32.Marco(s.Centro) == s.EsperadoCentro)
            Win32.Mover(s.Centro, s.Libre);
        MarcarCortes();
    }

    /// Ventanas del monitor que se ven de verdad, ignorando la central. Lo que está tapado o maximizado detrás no se toca.
    static Dictionary<nint, Rectangle> Vecinas(nint centro, Screen p)
    {
        var res = new Dictionary<nint, Rectangle>();
        var encima = new List<Rectangle>();
        foreach (var h in Win32.Ventanas())
        {
            if (h == centro || Pantalla(h).DeviceName != p.DeviceName) continue;
            if (Win32.IsZoomed(h)) break; // tapa todo lo que haya debajo
            var r = Win32.Marco(h);
            int vistos = 0;
            for (int i = 0; i < 100; i++)
            {
                var pt = new Point(r.X + r.Width * (2 * (i % 10) + 1) / 20, r.Y + r.Height * (2 * (i / 10) + 1) / 20);
                if (!encima.Any(e => e.Contains(pt))) vistos++;
            }
            encima.Add(r);
            if (vistos >= 30) res[h] = r;
        }
        return res;
    }

    void ProbarAutomatico(nint h, bool movida)
    {
        if (!Win32.Gestionable(h) || Win32.IsIconic(h) || Win32.IsZoomed(h)) return;
        var p = Pantalla(h);
        if (sesiones.Any(s => s.Monitor == p.DeviceName || s.Centro == h || s.Miembros.Any(m => m.H == h))) return;
        var r = Win32.Marco(h);
        bool vale = EnZonaCentral(r, p.WorkingArea) ? DejaSitio(r, p.WorkingArea) : movida && Modo == Modo.EnL && CabeEnL(p.WorkingArea, r);
        if (!vale) return;
        var v = Vecinas(h, p);
        if (CuatroEsquinasOcupadas(v.Values, p.WorkingArea)) Crear(h, p, r, v, Modo);
    }

    void Crear(nint h, Screen p, Rectangle libre, Dictionary<nint, Rectangle> vecinas, Modo modo)
    {
        var esq = Asignar(vecinas, p.WorkingArea);
        var s = new Sesion { Monitor = p.DeviceName, Centro = h, Libre = libre, Modo = modo };
        s.Miembros.AddRange(vecinas.Select(v => new Miembro { H = v.Key, Esquina = esq[v.Key], Original = v.Value }));
        sesiones.Add(s);
        Colocar(s);
    }

    /// Atajo: centra la ventana activa; si ya era la central, suelta todo y cada una vuelve a su sitio.
    public void Alternar()
    {
        if (!activo) { Aviso("HyperWindows está en pausa. Actívalo desde su ventana."); return; }
        var h = Win32.GetForegroundWindow();
        if (!Win32.Gestionable(h) || Win32.IsIconic(h)) h = Win32.Ventanas().FirstOrDefault();
        if (h == 0) { Aviso("No hay ninguna ventana que se pueda centrar."); return; }
        if (sesiones.FirstOrDefault(x => x.Centro == h) is { } propia) { sueltas.Add(h); Soltar(propia); return; }
        Centrar(h, null);
    }

    /// Los huecos que hay (o habría) en una pantalla, para guiar el arrastre.
    public (Modo Modo, Rectangle Centro, bool DelGrupo, bool EsCentro) Estructura(Screen p, nint h)
    {
        var s = sesiones.FirstOrDefault(x => x.Monitor == p.DeviceName);
        var c = s == null ? CentroHabitual(p.WorkingArea) : Distribucion.Centro(p.WorkingArea, s.Libre, s.Modo);
        return (s?.Modo ?? Modo, c, s != null && (s.Centro == h || s.Miembros.Any(m => m.H == h)), s?.Centro == h);
    }

    /// Qué hueco ocupa una ventana, para marcarlo en el panel.
    public (Modo Modo, Esquina? Esquina)? SitioDe(nint h)
    {
        foreach (var s in sesiones)
        {
            if (s.Centro == h) return (s.Modo, null);
            if (s.Miembros.FirstOrDefault(m => m.H == h) is { } m) return (s.Modo, m.Esquina);
        }
        return null;
    }

    /// Pone una ventana en un hueco: una esquina o el centro (null). Si está ocupado, se cambian el sitio.
    public void ColocarEn(nint h, Screen p, Modo modo, Esquina? e)
    {
        if (!Win32.Gestionable(h)) return;
        Win32.SetForegroundWindow(h);
        Desmaximizar(h);
        sueltas.Remove(h);
        foreach (var o in sesiones.Where(x => x.Monitor != p.DeviceName).ToList())
            if (o.Centro == h) Soltar(o); else o.Miembros.RemoveAll(m => m.H == h);

        var area = p.WorkingArea;
        var s = sesiones.FirstOrDefault(x => x.Monitor == p.DeviceName);
        if (s == null)
        {
            var habitual = CentroHabitual(area);
            if (e == null)
            {
                var v = Vecinas(h, p);
                if (v.Count == 0) Win32.Mover(h, Distribucion.Centro(area, habitual, modo)); else Crear(h, p, habitual, v, modo);
                return;
            }
            // Todavía no hay estructura: ocupa su esquina y, si ya hay una ventana en el centro, se forma.
            var sitio = Region(e.Value, area, habitual, modo);
            var centro = Win32.Ventanas().FirstOrDefault(x => x != h && !Win32.IsZoomed(x) && Pantalla(x).DeviceName == p.DeviceName
                && EnZonaCentral(Win32.Marco(x), area) && DejaSitio(Win32.Marco(x), area));
            if (centro == 0) { Win32.Mover(h, modo == Modo.EnL ? sitio : Cuadrante(e.Value, area)); return; }
            var vecinas = Vecinas(centro, p);
            vecinas[h] = sitio;
            Crear(centro, p, Win32.Marco(centro), vecinas, modo);
            s = sesiones.First(x => x.Monitor == p.DeviceName);
            if (s.Miembros.First(m => m.H == h).Esquina == e) return;
        }

        s.Modo = modo;
        var yo = s.Miembros.FirstOrDefault(m => m.H == h);
        if (e == null)
        {
            if (s.Centro != h) CambiarCentro(s, h, area); else Colocar(s);
            return;
        }
        var otro = s.Miembros.FirstOrDefault(m => m.Esquina == e && m.H != h);
        if (s.Centro == h)
        {
            if (otro == null) { Soltar(s); Win32.Mover(h, Cuadrante(e.Value, area)); return; } // no queda nadie para el centro
            Win32.Desfijar(h);
            (s.Centro, otro.H) = (otro.H, h);
        }
        else if (yo != null)
        {
            if (otro != null) { otro.Esquina = yo.Esquina; (otro.Original, yo.Original) = (yo.Original, otro.Original); }
            else yo.Original = Cuadrante(e.Value, area);
            yo.Esquina = e.Value;
        }
        else
        {
            // Llega de fuera: la que estaba pasa a una esquina libre o, si no hay, se queda detrás.
            if (otro != null)
            {
                var libre = Enum.GetValues<Esquina>().Where(x => s.Miembros.All(m => m.Esquina != x)).Select(x => (Esquina?)x).FirstOrDefault();
                if (libre is { } l) { otro.Esquina = l; otro.Original = Cuadrante(l, area); } else s.Miembros.Remove(otro);
            }
            s.Miembros.Add(new Miembro { H = h, Esquina = e.Value, Original = Cuadrante(e.Value, area) });
        }
        Colocar(s);
    }

    void CambiarCentro(Sesion s, nint h, Rectangle area)
    {
        var m = s.Miembros.FirstOrDefault(x => x.H == h);
        if (m == null)
        {
            var e = Enum.GetValues<Esquina>().MinBy(q => s.Miembros.Count(x => x.Esquina == q));
            m = new Miembro { Esquina = e, Original = Cuadrante(e, area) };
            s.Miembros.Add(m);
        }
        Win32.Desfijar(s.Centro);
        m.H = s.Centro;
        s.Centro = h;
        Colocar(s);
    }

    public Modo? ModoDe(nint h) => sesiones.FirstOrDefault(s => s.Centro == h)?.Modo;

    /// Desde el panel del botón de maximizar: elegir la distribución que ya tiene la suelta.
    public void Elegir(nint h, Modo modo)
    {
        if (!Win32.Gestionable(h)) return;
        Win32.SetForegroundWindow(h);
        if (sesiones.FirstOrDefault(x => x.Centro == h) is not { } s) { Centrar(h, modo); return; }
        if (s.Modo == modo && !Win32.IsZoomed(h)) { sueltas.Add(h); Soltar(s); return; }
        Desmaximizar(h);
        s.Modo = modo;
        Colocar(s);
    }

    static void Desmaximizar(nint h)
    {
        if (!Win32.IsZoomed(h)) return;
        Win32.Restaurar(h);
        for (int i = 0; i < 25 && Win32.IsZoomed(h); i++) Thread.Sleep(20); // los bordes cambian al restaurar
    }

    void Centrar(nint h, Modo? modo)
    {
        sueltas.Remove(h);
        var p = Pantalla(h);
        var area = p.WorkingArea;

        if (sesiones.FirstOrDefault(x => x.Monitor == p.DeviceName) is { } s)
        {
            // Ya hay una central: se cambian el sitio.
            Desmaximizar(h);
            s.Modo = modo ?? s.Modo;
            CambiarCentro(s, h, area);
            return;
        }

        var vecinas = Vecinas(h, p);
        if (vecinas.Count == 0) { Aviso("No hay otras ventanas a la vista en este monitor para adaptar."); return; }
        Desmaximizar(h);
        var r = Win32.Marco(h);
        if (!EnZonaCentral(r, area) || !DejaSitio(r, area))
            r = CentroHabitual(area);
        Crear(h, p, r, vecinas, modo ?? Modo);
    }

    public IEnumerable<(nint Centro, Modo Modo, HashSet<nint> Grupo)> Grupos() =>
        sesiones.Select(s => (s.Centro, s.Modo, s.Miembros.Select(m => m.H).Append(s.Fondo?.Handle ?? 0).Concat(s.Dobleces.Values.Select(d => d.Handle)).ToHashSet()));

    public void EmpezarEstirar(nint h) => moviendo = h;

    /// Mueve un borde de la central sin dejar a las vecinas por debajo de su mínimo.
    public Rectangle Estirar(nint h, Rectangle r, Borde b, int d)
    {
        if (sesiones.FirstOrDefault(x => x.Centro == h) is not { } s || Area(s) is not { } a) return Rectangle.Empty;
        const int minW = 360, minH = 200;
        static int Entre(int v, int min, int max) => Math.Max(min, Math.Min(v, max));
        int i = r.Left, t = r.Top, e = r.Right, f = r.Bottom;
        if (b == Borde.Izq) i = Entre(i + d, Math.Min(i, a.Left + AnchoMin), Math.Max(i, e - minW));
        if (b == Borde.Der) e = Entre(e + d, Math.Min(e, i + minW), Math.Max(e, a.Right - AnchoMin));
        if (b == Borde.Arriba) t = Entre(t + d, Math.Min(t, a.Top + AltoMin), Math.Max(t, f - minH));
        if (b == Borde.Abajo) f = Entre(f + d, Math.Min(f, t + minH), Math.Max(f, a.Bottom - AltoMin));
        var n = Rectangle.FromLTRB(i, t, e, f);
        if (Win32.Marco(h) != n) Win32.Mover(h, n);
        return n;
    }

    public void TerminarEstirar(nint h) { moviendo = 0; tocadas.Add(h); asentarHasta = Environment.TickCount64 + 100; Programar(); }

    public void CambiarModo(Modo m)
    {
        Modo = m;
        foreach (var s in sesiones) { s.Modo = m; Colocar(s); }
    }

    public void Dispose()
    {
        foreach (var h in hooks) Win32.UnhookWinEvent(h);
        reloj.Dispose();
        foreach (var s in sesiones.ToList()) Soltar(s);
    }
}
