using System.IO;
using HyperWindows.Nucleo.Actualizaciones;
using HyperWindows.Nucleo.Arranque;
using HyperWindows.Nucleo.Configuracion;
using HyperWindows.Nucleo.Geometria;
using HyperWindows.Nucleo.Grupos;
using HyperWindows.Nucleo.Plataforma;
using HyperWindows.Plataforma;
using Microsoft.Extensions.DependencyInjection;

namespace HyperWindows;

/// <summary>
/// Raíz de composición: el único sitio que sabe qué clase concreta hay detrás de cada pieza.
/// Todo lo demás recibe sus dependencias por el constructor, y por eso el motor se puede probar con un escritorio simulado.
/// </summary>
internal static class Composicion
{
    static readonly string RutaAjustes =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HyperWindows", "ajustes.json");

    /// <summary>Registra todas las piezas. <paramref name="prueba"/> no es null en las pruebas de integración.</summary>
    public static ServiceProvider Montar(ModoPrueba? prueba, RegistroErrores errores)
    {
        var s = new ServiceCollection();
        s.AddSingleton(errores);
        s.AddSingleton(new OpcionesArranque(prueba != null));
        s.AddSingleton(new FiltroVentanas { Prefijo = prueba?.Prefijo });
        Plataforma(s);
        Configuracion(s, prueba);
        Motor(s);
        Interfaz(s);
        return s.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
    }

    /// <summary>El programa, con todo lo que necesita ya creado.</summary>
    public static Programa Programa(IServiceProvider servicios) => servicios.GetRequiredService<Programa>();

    static void Plataforma(IServiceCollection s)
    {
        s.AddSingleton<Procesos>();
        s.AddSingleton<VentanasWin32>();
        s.AddSingleton<IVentanas>(p => p.GetRequiredService<VentanasWin32>());
        s.AddSingleton<IOrdenVentanas>(p => p.GetRequiredService<VentanasWin32>());
        s.AddSingleton<IFormas>(p => p.GetRequiredService<VentanasWin32>());
        s.AddSingleton<IPantallas, PantallasWinForms>();
        s.AddSingleton<IReloj, RelojSistema>();
        s.AddSingleton<ITemporizador, TemporizadorWinForms>();
        s.AddSingleton<IEventosVentanas, EventosWin32>();
        s.AddSingleton<IEspejos, EspejosProcesos>();
        s.AddSingleton<Bandeja>();
        s.AddSingleton<IAvisos>(p => p.GetRequiredService<Bandeja>());
        s.AddSingleton<Apariencia>();
        s.AddSingleton<IFabricaFondos, FabricaFondos>();
    }

    static void Configuracion(IServiceCollection s, ModoPrueba? prueba)
    {
        s.AddSingleton<IArchivos, ArchivosDelDisco>();
        s.AddSingleton<ITraductorTeclas, TeclasWinForms>();
        s.AddSingleton<IAlmacenAjustes>(p => new AlmacenAjustes(p.GetRequiredService<IArchivos>(), RutaAjustes, p.GetRequiredService<ITraductorTeclas>()));
        s.AddSingleton<IRegistroUsuario, RegistroWindows>();
        s.AddSingleton<IArranqueConWindows>(p => new ArranqueConWindows(p.GetRequiredService<IRegistroUsuario>(), Environment.ProcessPath!));
        s.AddSingleton(new NombresAtajo(TeclasWinForms.Nombre));

        // En las pruebas no se lee ni se guarda nada: así no se tocan los ajustes de quien las pasa.
        s.AddSingleton(p => prueba is { } m ? new Ajustes { Modo = m.Modo, Otras = m.Otras } : p.GetRequiredService<IAlmacenAjustes>().Leer());
    }

    static void Motor(IServiceCollection s)
    {
        s.AddSingleton<Distribucion>();
        s.AddSingleton<Encaje>();
        s.AddSingleton<EstadoGrupos>();
        s.AddSingleton<Planificador>();
        s.AddSingleton<Capas>();
        s.AddSingleton<Cortes>();
        s.AddSingleton<Colocador>();
        s.AddSingleton<Vecindario>();
        s.AddSingleton<Revisor>();
        s.AddSingleton<Detector>();
        s.AddSingleton<Acciones>();
        s.AddSingleton<IAccionesGrupos>(p => p.GetRequiredService<Acciones>());
        s.AddSingleton<IConsultaGrupos, ConsultaGrupos>();
        s.AddSingleton<PiezasMotor>();
        s.AddSingleton<Motor>();
        s.AddSingleton<IControlMotor>(p => p.GetRequiredService<Motor>());
    }

    static void Interfaz(IServiceCollection s)
    {
        s.AddSingleton<Guia>();
        s.AddSingleton<IGuia>(p => p.GetRequiredService<Guia>());
        s.AddSingleton<PanelAcople>();
        s.AddSingleton<Tirador>();
        s.AddSingleton<GruposWindows>();
        s.AddSingleton<BotonesGrupo>();
        s.AddSingleton<Atajos>();
        s.AddSingleton<AplicadorAjustes>();
        s.AddSingleton(_ => FuenteGitHub.Cliente());
        s.AddSingleton<IFuenteVersiones, FuenteGitHub>();
        s.AddSingleton(p => new Comprobador(p.GetRequiredService<IFuenteVersiones>(), FuenteGitHub.Version(), FuenteGitHub.Repositorio));
        s.AddSingleton<Actualizador>();
        s.AddSingleton<Servicios>();
        s.AddSingleton<Programa>();
    }
}
