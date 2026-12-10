namespace HyperWindows.Nucleo.Juego;

/// <summary>Cuenta toques seguidos: avisa al llegar a <paramref name="hacenFalta"/> sin pausas largas entre ellos.</summary>
/// <param name="hacenFalta">Toques que abren la sorpresa.</param>
/// <param name="pausaMaximaMs">Si pasa más tiempo entre dos toques, se empieza a contar otra vez.</param>
public sealed class ToquesSeguidos(int hacenFalta = 5, long pausaMaximaMs = 700)
{
    int cuenta;
    long ultimo = long.MinValue;

    /// <summary>Un toque en el momento <paramref name="ms"/>. True cuando completa la serie (y vuelve a empezar).</summary>
    public bool Tocar(long ms)
    {
        cuenta = ultimo != long.MinValue && ms - ultimo <= pausaMaximaMs ? cuenta + 1 : 1;
        ultimo = ms;
        if (cuenta < hacenFalta)
        {
            return false;
        }

        cuenta = 0;
        ultimo = long.MinValue;
        return true;
    }
}
