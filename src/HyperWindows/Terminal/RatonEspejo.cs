using System.Runtime.InteropServices;
using HyperWindows.Nucleo.Terminal;

namespace HyperWindows.Terminal;

/// <summary>
/// El botón izquierdo sobre una Windows Terminal en L no le llega a ella: lo retiene este gancho y se lo da al espejo,
/// para elegir el texto tal como se ve recolocado. La terminal elegiría el de su sitio original, que es otro.
/// Solo mira y retiene clics: no mueve el ratón. El clic derecho (pegar) y la rueda siguen llegando a la terminal.
/// </summary>
internal sealed class RatonEspejo : IDisposable
{
    const int GanchoRaton = 14, Mueve = 0x200, BajaIzquierdo = 0x201, SubeIzquierdo = 0x202;

    delegate nint Llamada(int codigo, nint mensaje, nint datos);

    [StructLayout(LayoutKind.Sequential)]
    struct DatosRaton
    {
        public Point Punto;
        public uint Rueda, Banderas, Hora;
        public nint Extra;
    }

    [DllImport("user32.dll", SetLastError = true)]
    static extern nint SetWindowsHookExW(int id, Llamada llamada, nint modulo, uint hilo);

    [DllImport("user32.dll")]
    static extern bool UnhookWindowsHookEx(nint gancho);

    [DllImport("user32.dll")]
    static extern nint CallNextHookEx(nint gancho, int codigo, nint mensaje, nint datos);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    static extern nint GetModuleHandleW(string? nombre);

    readonly Llamada llamada; // se guarda: si el recolector se la llevara, Windows llamaría a la nada
    readonly nint gancho;
    readonly Func<Point, bool> sobreTexto;
    readonly Action<EventoRaton, Point, int> avisar;
    bool retenido;
    uint horaAnterior;
    Point puntoAnterior;

    /// <param name="sobreTexto">¿Ese punto de la pantalla cae sobre el texto del espejo (y no sobre otra ventana)?</param>
    /// <param name="avisar">Qué ha pasado, dónde (en la pantalla) y cuántos clics seguidos. Se llama en el hilo de la ventana.</param>
    public RatonEspejo(Func<Point, bool> sobreTexto, Action<EventoRaton, Point, int> avisar)
    {
        this.sobreTexto = sobreTexto;
        this.avisar = avisar;
        llamada = Recibir;
        gancho = SetWindowsHookExW(GanchoRaton, llamada, GetModuleHandleW(null), 0);
    }

    // Windows quita el gancho si tarda: aquí solo se decide; el trabajo lo hace quien recibe el aviso.
    nint Recibir(int codigo, nint mensaje, nint datos)
    {
        if (codigo >= 0 && Retener((int)mensaje, Marshal.PtrToStructure<DatosRaton>(datos)))
        {
            return 1;
        }

        return CallNextHookEx(0, codigo, mensaje, datos);
    }

    bool Retener(int mensaje, DatosRaton d)
    {
        switch (mensaje)
        {
            case BajaIzquierdo when sobreTexto(d.Punto):
                retenido = true;
                avisar(EventoRaton.Abajo, d.Punto, Clics(d));
                return true;
            case Mueve when retenido:
                avisar(EventoRaton.Mueve, d.Punto, 1);
                return false; // un movimiento retenido dejaría el puntero quieto
            case SubeIzquierdo when retenido:
                retenido = false;
                avisar(EventoRaton.Arriba, d.Punto, 1);
                return true;
            default:
                return false;
        }
    }

    int Clics(DatosRaton d)
    {
        var margen = SystemInformation.DoubleClickSize;
        bool doble = d.Hora - horaAnterior <= (uint)SystemInformation.DoubleClickTime
            && Math.Abs(d.Punto.X - puntoAnterior.X) <= margen.Width / 2 && Math.Abs(d.Punto.Y - puntoAnterior.Y) <= margen.Height / 2;
        (horaAnterior, puntoAnterior) = doble ? (0u, Point.Empty) : (d.Hora, d.Punto); // el tercero vuelve a ser uno
        return doble ? 2 : 1;
    }

    public void Dispose()
    {
        if (gancho != 0)
        {
            UnhookWindowsHookEx(gancho);
        }
    }
}
