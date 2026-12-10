# HyperWindows

Pon una ventana en el centro y las de detrás se adaptan a su forma, para que no pierdas ninguna de vista. Para Windows 11 de 64 bits.

![Una ventana entra en el centro y las cuatro de las esquinas toman forma de L a su alrededor](docs/adaptar.gif)

**[Descargar la última versión](https://github.com/AppVinaros/hyperwindows/releases/latest)**: abre `HyperWindows-Instalador.exe`. No pide permisos de administrador. Como no lleva firma digital, Windows puede avisar de «editor desconocido»: pulsa «Más información» y «Ejecutar de todas formas».

## Cómo se usa

Coloca una ventana en cada esquina y otra en el centro: se adaptan solas. A partir de ahí puedes cambiarlas de sitio.

### Menos de cuatro ventanas

En L, si cierras alguna o el grupo tiene menos de cuatro, las que quedan se reparten el sitio libre en vez de dejar esquinas vacías:

- Con tres, la que está junto al hueco ocupa toda su fila, arriba o abajo.
- Con dos, cada una se queda con una mitad: izquierda y derecha, o arriba y abajo si las dos estaban en el mismo lado.
- Con una, ocupa toda la pantalla detrás de la central.

Las líneas que quedarían dentro de una sola ventana desaparecen. Al volver a ser cuatro, cada una vuelve a su esquina.

### Arrastrar para cambiar de hueco

Al mover una ventana del grupo se ilumina el hueco donde va a caer. Si está ocupado, las dos se cambian el sitio.

![La ventana central se arrastra a la esquina de arriba a la derecha y se cambia con la que había](docs/arrastrar.gif)

### Mayús + arrastrar para meter una ventana nueva

Si la ventana no está en el grupo, mantén pulsada Mayús mientras la arrastras. Sin la tecla no se ilumina ningún hueco.

![Con la tecla Mayús pulsada, una ventana suelta se arrastra al hueco libre y toma forma de L](docs/mayus.gif)

### Elegir el hueco desde el botón de maximizar

Deja el ratón encima del botón y pulsa en el dibujo el hueco que quieras.

![Al dejar el ratón en el botón de maximizar sale un dibujo con los huecos, y al pulsar uno la ventana se coloca](docs/maximizar.gif)

### Mover las líneas entre ventanas

Acerca el ratón a la línea que separa dos ventanas del grupo y aparece una barra: arrástrala para repartir el sitio de otra forma, como en la pantalla partida de Windows.

- En los bordes de la ventana central, la barra le cambia el tamaño. En molinete y columnas se puede coger en cualquier punto de la línea, no solo junto a la central.
- En L, la cruz donde se juntan las cuatro ventanas se puede llevar a otro sitio, por encima, por debajo o a los lados de la central.
- En columnas, cada columna se puede partir a la altura que quieras.

Doble clic en una línea entre ventanas para devolverla a su sitio. Lo que muevas se mantiene aunque muevas la central.

### En la barra de tareas

Cada grupo tiene su propio botón en la barra de tareas, con el dibujo de su distribución. Al pasar el ratón por encima se ve el grupo entero tal como está, con la central y la forma en L; al pulsarlo, todas sus ventanas vienen al frente. Al activar cualquier ventana del grupo, las demás suben con ella, así que ninguna otra aplicación asoma entre las líneas.

En Ajustes, «Distribución», hay además una opción experimental: «Formar también un grupo de Windows». Mete las ventanas de alrededor en un grupo de los de Windows 11, el que sale al pasar el ratón por el icono de cualquiera de ellas. La central solo entra en columnas: Windows no admite en sus grupos una ventana que flota encima de otras. Usa una función interna de Windows sin documentar, así que puede dejar de funcionar con una actualización de Windows.

### Tres distribuciones

En L, molinete y columnas. Se cambian en los ajustes o con Ctrl+Alt+D.

![Las mismas cinco ventanas en L, en molinete y en columnas](docs/distribuciones.gif)

### Atajos

| Gesto | Qué hace |
| --- | --- |
| Ctrl + arrastrar | Deja la ventana central justo donde la sueltes |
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
