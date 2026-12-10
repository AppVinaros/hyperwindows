using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using HyperWindows.Nucleo.Actualizaciones;

namespace HyperWindows;

/// <summary>Lo que la ventana de ajustes puede pedir sobre las versiones.</summary>
internal interface IActualizaciones
{
    /// <summary>La versión nueva que se encontró en la última comprobación, si la hay.</summary>
    VersionPublicada? Nueva { get; }

    /// <summary>Pregunta a GitHub. Nunca falla: sin conexión devuelve <see cref="Situacion.NoSeSabe"/>.</summary>
    Task<Comprobacion> Comprobar();

    /// <summary>Descarga el instalador, comprueba su huella y lo abre. El instalador cierra el programa y lo vuelve a abrir.</summary>
    Task<ResultadoInstalar> Instalar(VersionPublicada v);
}

/// <summary>Cómo ha ido el intento de actualizar.</summary>
/// <param name="Instalando">Si el instalador ya está en marcha (el programa se cerrará enseguida).</param>
/// <param name="Mensaje">Lo que se le dice al usuario.</param>
internal sealed record ResultadoInstalar(bool Instalando, string Mensaje);

/// <summary>La última versión, según la API de GitHub.</summary>
internal sealed class FuenteGitHub(HttpClient http) : IFuenteVersiones
{
    /// <summary>Repositorio de donde salen las versiones.</summary>
    public const string Repositorio = "AppVinaros/hyperwindows";

    static readonly Uri Ultima = new($"https://api.github.com/repos/{Repositorio}/releases/latest");

    public Task<string> UltimaPublicada(CancellationToken ct) => http.GetStringAsync(Ultima, ct);

    /// <summary>El cliente HTTP del programa: se presenta como HyperWindows y no envía nada más.</summary>
    public static HttpClient Cliente()
    {
        var h = new HttpClient { Timeout = Timeout.InfiniteTimeSpan }; // cada petición lleva su propio límite
        h.DefaultRequestHeaders.UserAgent.ParseAdd($"HyperWindows/{LectorVersiones.Texto(Version())}");
        h.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
        return h;
    }

    /// <summary>La versión que está funcionando.</summary>
    public static Version Version() => typeof(FuenteGitHub).Assembly.GetName().Version ?? new Version(0, 0, 0);
}

/// <summary>Busca versiones nuevas al arrancar y una vez al día, y las instala si el usuario lo pide.</summary>
internal sealed class Actualizador(HttpClient http, Comprobador comprobador) : IActualizaciones, IDisposable
{
    static readonly TimeSpan LimiteConsulta = TimeSpan.FromSeconds(20);
    static readonly TimeSpan LimiteDescarga = TimeSpan.FromMinutes(15);
    const int PrimeraVez = 60_000; // un minuto después de arrancar, para no frenar el inicio de Windows
    const int CadaDia = 24 * 60 * 60 * 1000;

    readonly AvisoVersiones aviso = new();
    readonly System.Windows.Forms.Timer reloj = new();
    bool preparado;

    /// <summary>Se ha encontrado sola una versión nueva (una vez por versión).</summary>
    public event EventHandler<VersionPublicada>? Disponible;

    public VersionPublicada? Nueva { get; private set; }

    /// <summary>Enciende o apaga la comprobación diaria.</summary>
    public void Vigilar(bool si)
    {
        if (!preparado)
        {
            preparado = true;
            reloj.Tick += async (_, _) => await AlTocar().ConfigureAwait(true);
        }

        reloj.Stop();
        if (si)
        {
            reloj.Interval = PrimeraVez;
            reloj.Start();
        }
    }

    async Task AlTocar()
    {
        reloj.Interval = CadaDia;
        var c = await Comprobar().ConfigureAwait(true);
        if (aviso.Toca(c))
        {
            Disponible?.Invoke(this, c.Version!);
        }
    }

    public async Task<Comprobacion> Comprobar()
    {
        using var limite = new CancellationTokenSource(LimiteConsulta);
        var c = await comprobador.Comprobar(limite.Token).ConfigureAwait(true);
        if (c.Situacion != Situacion.NoSeSabe)
        {
            Nueva = c.Situacion == Situacion.Nueva ? c.Version : null;
        }

        return c;
    }

    public async Task<ResultadoInstalar> Instalar(VersionPublicada v)
    {
        ArgumentNullException.ThrowIfNull(v);
        if (v.Sha256 == null)
        {
            Abrir(v.Pagina); // sin huella no se puede comprobar el instalador: que lo descargue el usuario
            return new ResultadoInstalar(false, "Se ha abierto la página de la versión nueva para que descargues el instalador.");
        }

        var ruta = Path.Combine(Path.GetTempPath(), $"HyperWindows-Instalador-{LectorVersiones.Texto(v.Numero)}.exe");
        try
        {
            await Descargar(v.Instalador, ruta).ConfigureAwait(true);
            if (!Coincide(ruta, v.Sha256))
            {
                File.Delete(ruta);
                return new ResultadoInstalar(false, "El instalador descargado no es el que se publicó, así que no se ha instalado. Prueba otra vez más tarde.");
            }

            // /ABRIR hace que el instalador vuelva a abrir el programa; !inicio deja el arranque con Windows como estaba.
            Process.Start(new ProcessStartInfo(ruta, "/SILENT /SUPPRESSMSGBOXES /NORESTART /MERGETASKS=\"!inicio,!escritorio\" /ABRIR") { UseShellExecute = true })?.Dispose();
            return new ResultadoInstalar(true, "Instalando… HyperWindows se cerrará y volverá a abrirse solo, con tus ajustes.");
        }
        catch (Exception e) when (e is HttpRequestException or IOException or OperationCanceledException or UnauthorizedAccessException or Win32Exception)
        {
            return new ResultadoInstalar(false, "No se ha podido descargar la versión nueva. Mira tu conexión a internet y prueba otra vez.");
        }
    }

    async Task Descargar(Uri origen, string ruta)
    {
        using var limite = new CancellationTokenSource(LimiteDescarga);
        using var r = await http.GetStreamAsync(origen, limite.Token).ConfigureAwait(true);
        using var f = File.Create(ruta);
        await r.CopyToAsync(f, limite.Token).ConfigureAwait(true);
    }

    static bool Coincide(string ruta, string sha256)
    {
        using var f = File.OpenRead(ruta);
        return Huellas.Coincide(f, sha256);
    }

    static void Abrir(Uri pagina) => Process.Start(new ProcessStartInfo(pagina.AbsoluteUri) { UseShellExecute = true })?.Dispose();

    public void Dispose()
    {
        reloj.Dispose();
        http.Dispose();
    }
}
