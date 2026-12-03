namespace HyperWindows;

/// Mientras se arrastra una ventana, ilumina el hueco de la estructura en el que va a caer.
class Guia : Form
{
    const int SalirDelCentro = 100; // cuánto hay que alejarse para que mover la central no sea solo recolocarla

    readonly Motor motor;
    readonly System.Windows.Forms.Timer reloj = new() { Interval = 30 };
    nint ventana;
    Rectangle inicio, anterior;
    bool mueve; // la lleva de un lado a otro, no la está estirando
    string clave = "";

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool Activa { get; set; } = true;

    /// Hueco iluminado ahora mismo; null si al soltar no hay que colocarla.
    public (Screen Pantalla, Modo Modo, Esquina? Esquina)? Destino { get; private set; }

    public Guia(Motor m)
    {
        motor = m;
        Text = "HyperWindows.Guia";
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        AutoScaleMode = AutoScaleMode.None;
        BackColor = SystemColors.Highlight;
        Opacity = 0.35;
        reloj.Tick += (_, _) => Mirar();
    }

    protected override bool ShowWithoutActivation => true;
    protected override CreateParams CreateParams
    {
        get { var c = base.CreateParams; c.ExStyle |= 0x08000000 | 0x80 | 0x8 | 0x80000 | 0x20; return c; }
    }

    public void Empezar(nint h)
    {
        if (!Activa || !Win32.Gestionable(h)) return;
        ventana = h;
        inicio = anterior = Win32.Marco(h);
        mueve = false;
        Destino = null;
        reloj.Start();
    }

    /// Devuelve el hueco elegido al soltar.
    public (Screen Pantalla, Modo Modo, Esquina? Esquina)? Terminar(nint h)
    {
        if (h != ventana) return null;
        Mirar();
        reloj.Stop();
        var d = Destino;
        Quitar();
        ventana = 0;
        return d;
    }

    void Quitar() { Destino = null; clave = ""; if (Visible) Hide(); }

    void Mirar()
    {
        if (!Win32.IsWindow(ventana)) { reloj.Stop(); Quitar(); return; }
        var r = Win32.Marco(ventana);
        if (r.Location != anterior.Location && r.Size == anterior.Size) mueve = true;
        anterior = r;
        if (!mueve) return;
        var p = Cursor.Position;
        var pantalla = Screen.FromPoint(p);
        bool mayus = ModifierKeys.HasFlag(Keys.Shift), ctrl = ModifierKeys.HasFlag(Keys.Control);
        var g = motor.Estructura(pantalla, ventana);
        // Las del grupo se guían solas; una ventana de fuera, solo con Mayús, para no estorbar al moverla por la pantalla.
        if (ctrl || !pantalla.WorkingArea.Contains(p) || (!g.DelGrupo && !mayus)) { Quitar(); return; }
        if (g.EsCentro && !mayus && Rectangle.Inflate(inicio, SalirDelCentro, SalirDelCentro).Contains(p)) { Quitar(); return; }

        Esquina? e = null;
        var hueco = g.Centro;
        if (!g.Centro.Contains(p))
        {
            e = Enum.GetValues<Esquina>().MinBy(x => Distribucion.Hasta(p, Distribucion.Region(x, pantalla.WorkingArea, g.Centro, g.Modo)));
            hueco = Distribucion.Region(e.Value, pantalla.WorkingArea, g.Centro, g.Modo);
        }
        Destino = (pantalla, g.Modo, e);
        var nueva = $"{hueco}{g.Centro}{e}";
        if (nueva != clave)
        {
            clave = nueva;
            Bounds = hueco;
            var forma = new Region(new Rectangle(Point.Empty, hueco.Size));
            if (e != null)
            {
                var c = Rectangle.Inflate(g.Centro, Distribucion.Separacion, Distribucion.Separacion);
                c.Offset(-hueco.X, -hueco.Y);
                forma.Exclude(c);
            }
            var vieja = Region;
            Region = forma;
            vieja?.Dispose();
        }
        if (!Visible) Show();
    }
}
