using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using HyperWindows.Nucleo.Bordes;
using Boton = System.Windows.Controls.Button;
using Pincel = System.Windows.Media.Brush;
using Raton = System.Windows.Input.MouseEventArgs;

namespace HyperWindows;

/// <summary>Cuadrícula para dibujar un patrón: se pinta pulsando o arrastrando, y con el teclado, con las flechas y la barra espaciadora.</summary>
internal sealed class EditorPatron : UniformGrid
{
    static readonly string[] Nombres = ["hueco", "color del borde", "segundo color"];

    readonly Boton[] celdas = new Boton[Patron.Filas * Patron.Columnas];
    string dibujo = Patron.DeSerie;

    public EditorPatron()
    {
        (Rows, Columns) = (Patron.Filas, Patron.Columnas);
        KeyboardNavigation.SetTabNavigation(this, KeyboardNavigationMode.Once);
        KeyboardNavigation.SetDirectionalNavigation(this, KeyboardNavigationMode.Contained);
        for (int i = 0; i < celdas.Length; i++)
        {
            int cual = i;
            celdas[i] = new Boton();
            celdas[i].SetResourceReference(StyleProperty, "Celda");
            celdas[i].Click += (_, _) => Pintar(cual);
            Children.Add(celdas[i]);
        }

        PreviewMouseLeftButtonDown += (_, e) =>
        {
            CaptureMouse();
            Bajo(e);
            e.Handled = true;
        };
        MouseMove += (_, e) =>
        {
            if (IsMouseCaptured)
            {
                Bajo(e);
            }
        };
        MouseLeftButtonUp += (_, _) => ReleaseMouseCapture();
    }

    /// <summary>Con qué se pinta: 0 hueco, 1 color del borde, 2 segundo color.</summary>
    public int Tinta { get; set; } = 1;

    /// <summary>El usuario ha pintado una celda: el patrón entero.</summary>
    public event Action<string>? Cambiado;

    /// <summary>Enseña un patrón con esos tres colores (hueco, borde y segundo).</summary>
    public void Poner(string patron, Pincel[] colores)
    {
        dibujo = patron;
        for (int i = 0; i < celdas.Length; i++)
        {
            int v = Patron.Celda(patron, i / Columns, i % Columns);
            celdas[i].Background = colores[v];
            AutomationProperties.SetName(celdas[i], string.Create(CultureInfo.CurrentCulture, $"Fila {(i / Columns) + 1}, columna {(i % Columns) + 1}: {Nombres[v]}"));
        }
    }

    void Bajo(Raton e)
    {
        var p = e.GetPosition(this);
        int x = (int)Math.Floor(p.X / ActualWidth * Columns), y = (int)Math.Floor(p.Y / ActualHeight * Rows);
        if (x >= 0 && y >= 0 && x < Columns && y < Rows)
        {
            Pintar((y * Columns) + x);
        }
    }

    void Pintar(int i)
    {
        var nuevo = Patron.Con(dibujo, i / Columns, i % Columns, Tinta);
        if (nuevo != dibujo)
        {
            Cambiado?.Invoke(nuevo);
        }
    }
}
