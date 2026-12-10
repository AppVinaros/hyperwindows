namespace HyperWindows;

/// <summary>Estilos extendidos de Windows para las ventanas flotantes del programa.</summary>
[Flags]
internal enum Estilos
{
    /// <summary>Ninguno.</summary>
    Ninguno = 0,

    /// <summary>Siempre encima.</summary>
    Encima = 0x8,

    /// <summary>Transparente al ratón.</summary>
    Transparente = 0x20,

    /// <summary>Sin botón en la barra de tareas ni en Alt+Tab.</summary>
    Herramienta = 0x80,

    /// <summary>Por capas (admite opacidad).</summary>
    PorCapas = 0x80000,

    /// <summary>No se activa al pulsarla.</summary>
    NoActiva = 0x08000000,
}

/// <summary>Ventana sin marco que no roba el foco: la base del fondo, la guía, el panel, el tirador y el espejo.</summary>
internal class FormaFlotante : Form
{
    readonly Estilos estilos;

    protected FormaFlotante(string titulo, Estilos estilos)
    {
        this.estilos = estilos;
        Text = titulo;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        AutoScaleMode = AutoScaleMode.None;
    }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            var c = base.CreateParams;
            c.ExStyle |= (int)estilos;
            return c;
        }
    }
}
