# HyperWindows

[![Descargas](https://img.shields.io/github/downloads/AppVinaros/hyperwindows/total?label=descargas)](https://github.com/AppVinaros/hyperwindows/releases) [![Última versión](https://img.shields.io/github/v/release/AppVinaros/hyperwindows?label=versi%C3%B3n)](https://github.com/AppVinaros/hyperwindows/releases/latest)

Pon una ventana en el centro y las de detrás se adaptan a su forma, para que no pierdas ninguna de vista. Para Windows 11 de 64 bits.

![Una ventana entra en el centro y las cuatro de las esquinas toman forma de L a su alrededor](docs/adaptar.gif)

**[Descargar la última versión](https://github.com/AppVinaros/hyperwindows/releases/latest)**: abre `HyperWindows-Instalador.exe`. No pide permisos de administrador. Como no lleva firma digital, Windows puede avisar de «editor desconocido»: pulsa «Más información» y «Ejecutar de todas formas».

## Cómo se usa

Coloca una ventana en cada esquina y lleva otra al centro con la tecla Mayús pulsada: se adaptan solas. A partir de ahí puedes cambiarlas de sitio.

**Mayús es la clave**: arrastrando con ella, coloca HyperWindows; sin ella, arrastrar es lo de siempre en Windows.

### Menos de cuatro ventanas

Cada número de ventanas alrededor de la central tiene sus propias formas. Al pasar el ratón por el botón de maximizar de la central, el panel enseña solo las que encajan con su grupo. La que elijas se recuerda para la próxima vez que haya ese número.

Si no has elegido ninguna para ese número, se usa la distribución que tengas puesta, adaptada a las ventanas que haya: en columnas y en filas, las que quedan se reparten a los dos lados de la central; el molinete pasa a columnas; y con una sola ventana, las dos quedan una al lado de la otra. Al cambiar la distribución en los ajustes, en la bandeja o con el atajo, cambian todos los grupos, tengan las ventanas que tengan.

| Alrededor | Formas |
| --- | --- |
| 1 | Detrás, a pantalla entera; o al lado, con la central pegada al otro lado |
| 2 | Lado a lado o arriba y abajo, en L; tres columnas; tres filas |
| 3 | Una fila entera o una columna entera, en L; columnas; filas; abanico (izquierda, arriba y derecha) |
| 4 | En L, molinete, columnas y filas |

Las líneas que quedarían dentro de una sola ventana desaparecen.

### Arrastrar con Mayús para cambiar de hueco

Al mover una ventana del grupo con Mayús pulsada se ilumina el hueco donde va a caer. Si está ocupado, las dos se cambian el sitio.

![La ventana central se arrastra a la esquina de arriba a la derecha y se cambia con la que había](docs/arrastrar.gif)

### Añadir una ventana al grupo

Con menos de cuatro ventanas alrededor, arrastra la nueva con Mayús: se ilumina el hueco donde va a caer y, al soltarla, el grupo pasa a la forma que tengas para una ventana más. Si el hueco está ocupado, la que estaba se aparta.

Con cuatro ya colocadas también puedes seguir añadiendo, hasta ocho: la nueva comparte el hueco donde la sueltas y las demás se reparten solas para que ninguna quede más apretada que otra. Al cerrar o sacar una, se vuelven a repartir. Para sustituir a la que haya en un hueco en vez de compartirlo, mantén pulsadas Mayús y Ctrl. Para sacar una del grupo, arrástrala sin Mayús.

![Una ventana suelta se arrastra a la esquina de abajo a la izquierda, la que ocupaba toda la fila le deja sitio y quedan cuatro alrededor de la central](docs/anadir.gif)

### Seguir acoplando con Windows

Sin Mayús, todo funciona como siempre: la ventana se queda donde la sueltes, o donde la acople Windows si la llevas a un borde, usas Windows + flechas o eliges uno de sus diseños. No entra en el grupo y, si estaba en él, sale. La central puedes moverla sin Mayús y las demás se siguen adaptando a ella; si la sacas del centro o la acoplas, el grupo se suelta.

### Elegir el hueco desde el botón de maximizar

Deja el ratón encima del botón y pulsa en el dibujo el hueco que quieras.

![Al dejar el ratón en el botón de maximizar sale un dibujo con los huecos, y al pulsar uno la ventana se coloca](docs/maximizar.gif)

### Elegir el hueco desde arriba

Al arrastrar una ventana a la parte de arriba de la pantalla, debajo de los diseños de Windows salen también los de HyperWindows. Suéltala en el hueco que quieras; aquí no hace falta Mayús.

### Mover las líneas entre ventanas

Acerca el ratón al centro de la línea que separa dos ventanas del grupo y aparece una barra: arrástrala para repartir el sitio de otra forma, como en la pantalla partida de Windows.

- En los bordes de la ventana central, la barra le cambia el tamaño.
- En L, la cruz donde se juntan las cuatro ventanas se puede llevar a otro sitio, por encima, por debajo o a los lados de la central.
- En columnas, cada columna se puede partir a la altura que quieras; en filas, cada fila por donde quieras.

Doble clic en una línea entre ventanas para devolverla a su sitio. Lo que muevas se mantiene aunque muevas la central.

### Dar a una ventana la forma que quieras

Estira cualquier ventana del grupo por su borde, como siempre en Windows: se queda como la dejes y las que tocan ese borde se adaptan a ella. Si una ya no puede encoger más (cada aplicación tiene su tamaño mínimo), el borde se para ahí. Las demás no se mueven, así que cada una puede tener su propio tamaño. En L, estirar la central solo mueve el corte.

Las barras del centro de las líneas mueven la distribución entera y dejan de salir en cuanto estiras una ventana. Si al estirar queda un hueco, arrastra otra ventana hasta él con Mayús: se ilumina y, al soltarla, lo ocupa justo. Las demás conservan el tamaño que les hayas dado. Sirve para una de fuera y, con cuatro o más alrededor, también para una del grupo.

El grupo vuelve a la distribución cuando sale una ventana o entra otra fuera de un hueco libre, al elegir otra, o al soltarlo y volver a centrar la ventana con el atajo (Ctrl+Alt+C dos veces).

### Bordes a tu gusto

En Ajustes, «Bordes», con una vista previa a tamaño real:

- **Dibujo**: continuo, doble, rayas, puntos, degradado, diagonales, cuadros o zigzag.
- **Patrones propios**: «Crear patrón» abre una cuadrícula para pintarlo con dos colores y ponerle nombre. Se guardan hasta doce.
- **Color**: el del borde, un segundo color para los huecos del dibujo, el de la separación y el de la barra para arrastrar.
- **Forma**: grosor (de 1 a 12 px), esquinas redondeadas (hasta 32 px), separación entre ventanas, si el borde da también la vuelta a las esquinas (de serie va solo por los lados rectos) y si la central lleva borde.
- **Movimiento**: el dibujo avanza alrededor de la ventana, late, cambia de color o lo recorre una luz, a la velocidad que elijas. Si tienes apagados los efectos de animación de Windows, el borde se queda quieto.

El borde se ve entero en los cuatro lados de cada ventana, también en el canto de la pantalla. La central conserva las esquinas de Windows.

### En la barra de tareas

Cada grupo tiene su propio botón en la barra de tareas, con el dibujo de su distribución. Al pasar el ratón por encima se ve el grupo entero tal como está, con la central y la forma en L; al pulsarlo, todas sus ventanas vienen al frente. Al activar cualquier ventana del grupo, las demás suben con ella, así que ninguna otra aplicación asoma entre las líneas.

En Ajustes, «Distribución», hay además una opción experimental: «Formar también un grupo de Windows». Mete las ventanas de alrededor en un grupo de los de Windows 11, el que sale al pasar el ratón por el icono de cualquiera de ellas. La central solo entra en columnas: Windows no admite en sus grupos una ventana que flota encima de otras. Usa una función interna de Windows sin documentar, así que puede dejar de funcionar con una actualización de Windows.

### Distribuciones con cuatro ventanas

En L, molinete, columnas y filas. Se cambian en los ajustes, en el botón de maximizar o con Ctrl+Alt+D.

![Las mismas cinco ventanas en L, en molinete y en columnas](docs/distribuciones.gif)

### Atajos

| Gesto | Qué hace |
| --- | --- |
| Mayús + arrastrar | Coloca la ventana en el hueco que se ilumina |
| Mayús + Ctrl + arrastrar | Lo mismo, pero sustituye a la que haya en vez de compartir el hueco |
| Arrastrar | Lo de siempre en Windows |
| Ctrl+Alt+C | Centra o suelta la ventana activa |
| Ctrl+Alt+D | Pasa a la siguiente distribución |

Los ajustes están en el icono junto al reloj. En «Inicio» puedes ver estas animaciones paso a paso y repetir el tutorial.

## Qué hace con cada aplicación

- **Windows Terminal y la terminal propia**: el texto rodea a la ventana central. En Windows Terminal se ve con 16 colores y no funciona con paneles divididos.
- **El resto** (navegador, Explorador, correo…): se corta en L; lo que cae bajo la central no se ve. En los ajustes se puede dejar en rectángulo.
- **Ventanas abiertas como administrador**: Windows no deja moverlas.

## Preguntas frecuentes

**¿Envía algo a internet?** No. No tiene telemetría ni cuentas. Lo único que hace es preguntar a GitHub cuál es la última versión publicada, al arrancar y una vez al día, sin enviar ningún dato tuyo. Se puede apagar en Ajustes, «Acerca de». Guarda tus ajustes en `%LOCALAPPDATA%\HyperWindows\ajustes.json` y, si algo falla, una línea en `%LOCALAPPDATA%\HyperWindows\registro.log`.

**¿Cómo se actualiza?** Cuando hay una versión nueva, avisa junto al reloj. En Ajustes, «Acerca de», el botón «Comprobar actualizaciones» la busca en el momento y, si la hay, la descarga, comprueba que el instalador es el publicado en GitHub y la instala. El programa se cierra un momento y vuelve a abrirse con tus ajustes.

**¿Por qué no coloca una ventana?** Las de programas abiertos como administrador no se pueden mover desde un programa normal (es una protección de Windows), y se dejan en paz. Tampoco se tocan las ventanas que no se pueden redimensionar, los diálogos ni las ventanas de herramientas. En Ajustes, «Aplicaciones», puedes excluir las que quieras.

**¿Cómo lo quito?** Desde «Configuración → Aplicaciones → Aplicaciones instaladas», como cualquier otro programa. Al desinstalar se borra también el arranque con Windows.

## Código abierto

HyperWindows es software libre con [licencia MIT](LICENSE): puedes leer el código, compilarlo, modificarlo y usarlo para lo que quieras. El repositorio es de solo lectura: no se aceptan cambios ni incidencias de fuera (ver [CONTRIBUTING.md](CONTRIBUTING.md)). Si encuentras un fallo de seguridad, lee [SECURITY.md](SECURITY.md).

### Compilar

Hace falta Windows 10 u 11, el [SDK de .NET 10](https://dotnet.microsoft.com/download) y, para el instalador, [Inno Setup 6](https://jrsoftware.org/isdl.php).

```powershell
dotnet build HyperWindows.slnx -c Release   # compila todo con el análisis estricto
.\crear-instalador.ps1                      # deja salida\HyperWindows-Instalador.exe
```

### Cómo está hecho

El programa se divide en dos proyectos:

| Proyecto | Qué contiene |
| --- | --- |
| `src/HyperWindows.Nucleo` | Toda la lógica: geometría de las distribuciones, motor de grupos, ajustes, línea de órdenes y texto de la terminal. No depende de Windows y se prueba entera sin abrir ventanas. |
| `src/HyperWindows` | La parte de Windows: llamadas a Win32, bandeja, ventanas de ajustes (WPF), dibujos flotantes y la terminal (WebView2). Implementa las interfaces que pide el núcleo y lo monta todo con inyección de dependencias en `Composicion.cs`. |

Los detalles, con un diagrama de las piezas, están en [docs/ARQUITECTURA.md](docs/ARQUITECTURA.md).

### Calidad

Cada cambio pasa por estas comprobaciones, en local con `./herramientas/calidad.ps1` y en GitHub con el flujo «Calidad»:

- **Tipado estricto**: tipos que aceptan nulos activados y cualquier aviso del compilador rompe la compilación.
- **Análisis estático**: analizadores de .NET en modo recomendado, estilo de `.editorconfig` y CodeQL para seguridad.
- **Métricas de mantenibilidad**: complejidad ciclomática de 10 como máximo por método, índice de mantenibilidad y acoplamiento con umbral (`CodeMetricsConfig.txt`).
- **Pruebas unitarias**: más de 370 pruebas del núcleo con xUnit, sobre un escritorio simulado en memoria, y pruebas del JavaScript de la terminal con el ejecutor de Node.
- **Cobertura**: mínimo del 95 % de líneas y 90 % de ramas; informe HTML con ReportGenerator.
- **Pruebas de mutación**: Stryker.NET cambia el código a propósito y comprueba que alguna prueba lo detecta. Se pasan cada semana.
- **Pruebas de integración**: abren ventanas de verdad en un escritorio oculto de Windows y comprueban dónde acaba cada una.

Qué mide cada cosa y cómo se lanza: [docs/CALIDAD.md](docs/CALIDAD.md).

### Animaciones del README

Se sacan con el mismo dibujo del tutorial, en un escritorio oculto. Hace falta Python con Pillow.

```powershell
dotnet build pruebas/animaciones -c Release -o artefactos/animaciones
python pruebas/oculto.py artefactos/animaciones.txt artefactos/animaciones/Animaciones.exe artefactos/cuadros
python pruebas/animaciones/gif.py artefactos/cuadros docs
```

### Publicar una versión

Cambia `<Version>` en `src/HyperWindows/HyperWindows.csproj`, escribe las novedades en `NOTAS.md` y sube la etiqueta. GitHub compila el instalador y lo pone en Releases.

```powershell
git tag v1.3.0
git push origin main v1.3.0
```

Creado por [App Vinaròs](https://appvinaros.com). Licencia [MIT](LICENSE).
