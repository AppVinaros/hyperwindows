# Calidad

Todo esto se comprueba con un solo comando, en local y en GitHub:

```powershell
./herramientas/calidad.ps1            # formato, análisis, pruebas y cobertura (un par de minutos)
./herramientas/calidad.ps1 -Mutacion  # además, pruebas de mutación (unos minutos más)
```

Hace falta el SDK de .NET 10 y Node.js 22 o posterior. Las herramientas (Stryker.NET y ReportGenerator) se instalan solas desde `dotnet-tools.json`. Los informes quedan en `artefactos/`.

## Tipado estricto

En `Directory.Build.props`, para todos los proyectos:

- `Nullable=enable`, con los avisos de nulos tratados como errores: el compilador no deja pasar un posible `null` sin comprobar.
- `TreatWarningsAsErrors`: cualquier aviso rompe la compilación.
- Tipos sellados (`sealed`) e internos (`internal`) salvo lo que de verdad es público.

## Análisis estático

- Analizadores de .NET con `AnalysisMode=Recommended` y `AnalysisLevel=latest`: liberación de recursos, globalización, rendimiento, seguridad e interoperabilidad.
- Estilo de código de `.editorconfig`, aplicado al compilar (`EnforceCodeStyleInBuild`) y comprobado con `dotnet format --verify-no-changes`.
- [CodeQL](../.github/workflows/codeql.yml) con las consultas `security-and-quality`, para C# y JavaScript, en cada cambio y cada semana.
- [Dependabot](../.github/dependabot.yml) avisa de versiones nuevas de paquetes, acciones y SDK.

## Métricas de mantenibilidad

Umbrales en `CodeMetricsConfig.txt`. Si se pasan, no compila:

| Regla | Métrica | Umbral |
| --- | --- | --- |
| CA1502 | Complejidad ciclomática por método | 10 como máximo |
| CA1505 | Índice de mantenibilidad | 40 como mínimo |
| CA1506 | Acoplamiento entre clases | 40 por método, 80 por tipo |

Una complejidad de 10 obliga a partir los métodos largos en funciones con nombre propio, que se leen y se prueban por separado.

## Pruebas unitarias

`pruebas/unitarias/HyperWindows.Nucleo.Pruebas`, con xUnit. Hay más de 400 pruebas en cinco bloques:

| Carpeta | Qué prueba |
| --- | --- |
| `Geometria/` | Regiones de cada distribución, encaje sin huecos ni solapes, contorno en L, estiramiento con el tirador. |
| `Grupos/` | Escenarios completos sobre un escritorio simulado: formar, deshacer, arrastrar, intercambiar, minimizar, monitores, pausa, panel, atajos… |
| `Configuracion/` | Lectura y escritura de ajustes (incluido el formato antiguo), atajos y arranque con Windows. |
| `Terminal/`, `Arranque/` | Mensajes con la página de la terminal, texto de consola y línea de órdenes. |

El JavaScript de la terminal (`src/HyperWindows/web/flujo.js`) se prueba con el ejecutor de Node: `npm test`.

## Cobertura

- Núcleo: se mide con coverlet. **Mínimo del 95 % de líneas y del 90 % de ramas.** Si baja, `calidad.ps1` falla. Informe HTML en `artefactos/cobertura/index.html`.
- JavaScript: mínimo del 95 % de líneas, 90 % de ramas y 100 % de funciones (en `package.json`).

La parte de Windows (`src/HyperWindows`) no tiene pruebas unitarias: es una capa fina sobre Win32 y WPF que se cubre con las pruebas de integración.

## Pruebas de mutación

[Stryker.NET](https://stryker-mutator.io/docs/stryker-net/introduction/) cambia el código del núcleo a propósito: cambia `<` por `<=`, quita una llamada, invierte una condición… Cada cambio es un **mutante**, y si ninguna prueba falla, el mutante **sobrevive**: hay un comportamiento que ninguna prueba comprueba.

- Configuración: `pruebas/unitarias/HyperWindows.Nucleo.Pruebas/stryker-config.json`.
- Umbrales: alto 90 %, bajo 80 %, y **por debajo del 80 % falla**.
- Se pasa cada lunes en GitHub y a mano con `-Mutacion`. Informe en `artefactos/mutacion/reports/mutation-report.html`.

Algunos mutantes supervivientes son equivalentes y no se pueden matar, porque el cambio no altera el resultado. Por ejemplo, dar más vueltas de las necesarias a un bucle que ya ha convergido, o `Append` frente a `Prepend` antes de un `Max`.

## Pruebas de integración

`pruebas/integracion` abre ventanas de verdad, lanza HyperWindows y comprueba dónde acaba cada una. Para no tocar el escritorio de quien las pasa, se ejecutan en un **escritorio de Windows oculto** con `pruebas/oculto.py`:

```powershell
dotnet publish src/HyperWindows/HyperWindows.csproj -c Release -o artefactos/app
dotnet build pruebas/integracion/Pruebas.csproj -c Release -o artefactos/pruebas
python pruebas/oculto.py artefactos/enl.txt artefactos/pruebas/Pruebas.exe artefactos/app/HyperWindows.exe EnLR
$env:ESQ = 3; python pruebas/oculto.py artefactos/encaje.txt artefactos/pruebas/Pruebas.exe artefactos/app/HyperWindows.exe EnLR
$env:ESQ = 1; python pruebas/oculto.py artefactos/esquinas.txt artefactos/pruebas/Pruebas.exe artefactos/app/HyperWindows.exe EnL
Remove-Item env:ESQ; python pruebas/oculto.py artefactos/molinete.txt artefactos/pruebas/Pruebas.exe artefactos/app/HyperWindows.exe Molinete
```

Hace falta un segundo monitor. Cada línea `OK` es una comprobación superada, y la última línea dice cuántos fallos ha habido. `pruebas/instalador.ps1` prueba a instalar, actualizar y desinstalar.

## Procedimiento para cada cambio

1. Rama nueva desde `main`.
2. Cambio con sus pruebas: primero la que falla, luego el código.
3. `./herramientas/calidad.ps1` sin errores. Si el cambio toca el motor o la geometría, también `-Mutacion` y las pruebas de integración.
4. Al subir, GitHub repite las comprobaciones; `main` solo admite cambios con el flujo «Calidad» en verde.
5. Para publicar, se sube la versión y la etiqueta `vX.Y.Z` (ver el README).
