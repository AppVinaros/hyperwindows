using HyperWindows.Nucleo.Grupos;
using HyperWindows.Nucleo.Plataforma;

namespace HyperWindows.Nucleo.Pruebas.Falsos;

public sealed class RelojFalso : IReloj
{
    public long Milisegundos { get; set; } = 1_000_000;
}

public sealed class TemporizadorFalso : ITemporizador
{
    public event EventHandler? Vencido;
    public bool EnMarcha { get; private set; }
    public int Reprogramaciones { get; private set; }

    public void Reprogramar()
    {
        EnMarcha = true;
        Reprogramaciones++;
    }

    public void Parar() => EnMarcha = false;

    public void Vencer() => Vencido?.Invoke(this, EventArgs.Empty);

    public bool TieneOyentes => Vencido != null;
}

public sealed class EventosFalsos : IEventosVentanas
{
    public event EventHandler<EventoVentana>? Cambio;

    public void Lanzar(TipoEvento tipo, nint h) => Cambio?.Invoke(this, new EventoVentana(tipo, h));

    public bool TieneOyentes => Cambio != null;
}

public sealed class GuiaFalsa : IGuia
{
    public bool Activa { get; set; } = true;
    public Destino? Proximo { get; set; }
    public List<nint> Empezadas { get; } = [];

    public void Empezar(nint h) => Empezadas.Add(h);

    public Destino? Terminar(nint h)
    {
        var d = Proximo;
        Proximo = null;
        return d;
    }
}

public sealed class FondoFalso : IFondo
{
    public nint Ventana { get; } = 9999;
    public bool Liberado { get; private set; }
    public (nint Centro, IReadOnlyList<Rectangle> Vecinas, int Separacion, Rectangle Area, bool Entero)? Ultimo { get; private set; }

    public void Seguir(nint centro, IReadOnlyList<Rectangle> vecinas, int separacion, Rectangle area, bool entero) =>
        Ultimo = (centro, vecinas, separacion, area, entero);

    public void Dispose() => Liberado = true;
}

public sealed class FondosFalsos : IFabricaFondos
{
    public List<FondoFalso> Creados { get; } = [];

    public IFondo Crear()
    {
        var f = new FondoFalso();
        Creados.Add(f);
        return f;
    }
}

public sealed class EspejosFalsos : IEspejos
{
    public HashSet<nint> Puestos { get; } = [];
    public bool Fallar { get; set; }

    public bool Poner(nint h)
    {
        if (Fallar)
        {
            return false;
        }

        Puestos.Add(h);
        return true;
    }

    public void Quitar(nint h) => Puestos.Remove(h);

    public void QuitarTodos() => Puestos.Clear();
}

public sealed class AvisosFalsos : IAvisos
{
    public List<string> Recibidos { get; } = [];

    public void Avisar(string texto) => Recibidos.Add(texto);
}
