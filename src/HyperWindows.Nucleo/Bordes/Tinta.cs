using HyperWindows.Nucleo.Configuracion;

namespace HyperWindows.Nucleo.Bordes;

/// <summary>Da color a cada píxel de una cinta según el dibujo, los colores y el momento de la animación.</summary>
public sealed class Tinta
{
    /// <summary>Lo que tapa el dibujo de un cuadro de la muestra que se repite: cuánto del color del borde y cuánto del segundo.</summary>
    readonly record struct Peso(byte Uno, byte Dos);

    // Vuelta: en cuántas partes se calcula el color a lo largo del borde. Finura: muestras por lado de cada cuadro, para suavizar.
    const int Vuelta = 1024, Finura = 3, Filas = 24, ColumnasMax = 256;
    const double Apagado = .22, Estela = .12, Frente = .008;

    readonly EstiloBorde e;
    readonly float largo;
    readonly float periodo;
    readonly int columnas;
    readonly Peso[] muestra;
    readonly int[] colores = new int[Vuelta];
    readonly byte[] luces = new byte[Vuelta];
    float avance;

    /// <summary>Prepara el dibujo para una cinta.</summary>
    public Tinta(EstiloBorde estilo, Cinta cinta)
    {
        ArgumentNullException.ThrowIfNull(estilo);
        ArgumentNullException.ThrowIfNull(cinta);
        (e, largo) = (estilo, cinta.Largo);
        float ideal = Math.Max(2, Proporcion(e.Trazo) * cinta.Grosor);
        periodo = largo / Math.Max(1, MathF.Round(largo / ideal)); // entero en la vuelta: no se nota dónde empieza
        columnas = Math.Clamp((int)(periodo * 2), 8, ColumnasMax);
        muestra = Muestrear();
        Poner(0);
    }

    /// <summary>Lo que mide el dibujo a lo largo antes de repetirse, en grosores.</summary>
    static float Proporcion(Trazo t) => t switch
    {
        Trazo.Rayas => 5,
        Trazo.Puntos or Trazo.Zigzag => 2,
        Trazo.Diagonales => 3,
        Trazo.Propio => (float)Patron.Columnas / Patron.Filas,
        _ => 1,
    };

    Peso[] Muestrear()
    {
        var m = new Peso[columnas * Filas];
        float r = Proporcion(e.Trazo);
        for (int i = 0; i < m.Length; i++)
        {
            int uno = 0, dos = 0;
            for (int k = 0; k < Finura * Finura; k++)
            {
                float x = (i % columnas + ((k % Finura + .5f) / Finura)) / columnas, y = (i / columnas + ((k / Finura + .5f) / Finura)) / Filas;
                bool pinta = e.Trazo == Trazo.Propio ? Celda(x, y) == 1 : Pinta(e.Trazo, x * r, y);
                uno += pinta ? 1 : 0;
                dos += !pinta && (e.Trazo != Trazo.Propio || Celda(x, y) == 2) ? 1 : 0;
            }

            const int Total = Finura * Finura;
            m[i] = new Peso((byte)(uno * 255 / Total), e.Segundo == null ? (byte)0 : (byte)(dos * 255 / Total));
        }

        return m;
    }

    int Celda(float x, float y) => Patron.Celda(e.Patron, (int)(y * Patron.Filas), (int)(x * Patron.Columnas));

    /// <summary>¿Lleva el color del borde ese punto? <paramref name="x"/> en grosores; <paramref name="y"/>, de 0 (fuera) a 1 (dentro).</summary>
    static bool Pinta(Trazo t, float x, float y) => t switch
    {
        Trazo.Rayas => x < 3,
        Trazo.Puntos => ((x - 1) * (x - 1)) + ((y - .5f) * (y - .5f)) < .25f,
        Trazo.Doble => Math.Abs(y - .5f) > .17f,
        Trazo.Diagonales => (x + y) % 3 < 1.5f,
        Trazo.Cuadros => x < .5f != y < .5f,
        Trazo.Zigzag => Math.Abs(y - (x < 1 ? x : 2 - x)) < .3f,
        _ => true,
    };

    /// <summary>Lleva la animación al segundo <paramref name="segundos"/>.</summary>
    public void Poner(double segundos)
    {
        double pixeles = 12 * Math.Pow(2, e.Velocidad - 1) * segundos;
        avance = e.Animacion == Animacion.Avanza ? (float)(pixeles % periodo) : 0;
        double giro = e.Animacion == Animacion.Avanza ? pixeles * 4 / largo : 0, cabeza = pixeles * 6 / largo % 1;
        double latido = Apagado + ((1 - Apagado) * (.5 + (.5 * Math.Cos(segundos * 2 * Math.PI / (5 - (.8 * e.Velocidad))))));
        for (int i = 0; i < Vuelta; i++)
        {
            double v = (double)i / Vuelta;
            colores[i] = Color(v, giro, segundos * e.Velocidad / 12);
            luces[i] = (byte)(255 * (e.Animacion switch
            {
                Animacion.Latido => latido,
                Animacion.Cometa => Apagado + ((1 - Apagado) * Math.Max(Math.Exp(-((cabeza - v + 1) % 1) / Estela), Math.Exp(-((v - cabeza + 1) % 1) / Frente))),
                _ => 1,
            }));
        }
    }

    int Color(double v, double giro, double tono)
    {
        int linea = e.Linea ?? e.Fondo;
        if (e.Animacion == Animacion.Arcoiris)
        {
            return Tono(v - tono);
        }

        if (e.Trazo != Trazo.Degradado)
        {
            return linea;
        }

        // Va y vuelve, para que las dos puntas casen y ningún lado se quede sin borde.
        double w = Resto(v - giro);
        return Mezclar(linea, e.Segundo ?? Mezclar(linea, e.Fondo, 150), (int)(255 * (1 - Math.Abs((2 * w) - 1))));
    }

    static double Resto(double x) => x - Math.Floor(x);

    /// <summary>Color puro del círculo cromático, algo aclarado para que se vea igual sobre claro y sobre oscuro.</summary>
    static int Tono(double vuelta)
    {
        int Canal(double fase) => (int)(40 + (215 * Math.Clamp(Math.Abs((Resto(vuelta + fase) * 6) - 3) - 1, 0, 1)));
        return (Canal(0) << 16) | (Canal(2 / 3.0) << 8) | Canal(1 / 3.0);
    }

    /// <summary>De <paramref name="a"/> (0) a <paramref name="b"/> (255).</summary>
    internal static int Mezclar(int a, int b, int cuanto)
    {
        int Canal(int d) => ((((a >> d) & 255) * (255 - cuanto)) + (((b >> d) & 255) * cuanto)) / 255;
        return (Canal(16) << 16) | (Canal(8) << 8) | Canal(0);
    }

    /// <summary>Colores (0xFFRRGGBB) de los píxeles del tramo, fila a fila. Fuera del borde, el de la separación; en el interior de la ventana, transparente (0x00RRGGBB).</summary>
    public void Pintar(Tramo t, Span<int> destino)
    {
        ArgumentNullException.ThrowIfNull(t);
        bool sinBorde = e.Linea == null || (t.Esquina && !e.Esquinas);
        for (int i = 0; i < t.Cobertura.Length; i++)
        {
            bool interior = t.Cobertura[i] == 0 && t.Fondo[i] != 0;
            destino[i] = interior ? e.Fondo : unchecked((int)0xFF000000) | (sinBorde || t.Cobertura[i] == 0 ? e.Fondo : Punto(t.Recorrido[i], t.Fondo[i], t.Cobertura[i]));
        }
    }

    int Punto(float s, byte fondo, byte cobertura)
    {
        float x = (s - avance + periodo) / periodo;
        var p = muestra[(fondo * Filas / 256 * columnas) + Math.Min(columnas - 1, (int)((x - MathF.Floor(x)) * columnas))];
        int i = Math.Clamp((int)(s / largo * Vuelta), 0, Vuelta - 1);
        int c = Mezclar(e.Fondo, colores[i], p.Uno);
        if (p.Dos > 0)
        {
            c = p.Uno == 0 ? Mezclar(e.Fondo, e.Segundo!.Value, p.Dos) : Mezclar(e.Segundo!.Value, colores[i], p.Uno);
        }

        int visto = luces[i] * cobertura / 255;
        return visto == 255 ? c : Mezclar(e.Fondo, c, visto);
    }
}
