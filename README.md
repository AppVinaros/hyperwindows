# HyperWindows

Pon una ventana en el centro y las de detrás se adaptan a su forma, para que no pierdas ninguna de vista. Para Windows 11 de 64 bits.

![Una ventana entra en el centro y las cuatro de las esquinas toman forma de L a su alrededor](docs/adaptar.gif)

**[Descargar la última versión](https://github.com/AppVinaros/hyperwindows/releases/latest)**: abre `HyperWindows-Instalador.exe`. No pide permisos de administrador. Como no lleva firma digital, Windows puede avisar de «editor desconocido»: pulsa «Más información» y «Ejecutar de todas formas».

## Cómo se usa

Coloca una ventana en cada esquina y otra en el centro: se adaptan solas. A partir de ahí puedes cambiarlas de sitio.

### Arrastrar para cambiar de hueco

Al mover una ventana del grupo se ilumina el hueco donde va a caer. Si está ocupado, las dos se cambian el sitio.

![La ventana central se arrastra a la esquina de arriba a la derecha y se cambia con la que había](docs/arrastrar.gif)

### Mayús + arrastrar para meter una ventana nueva

Si la ventana no está en el grupo, mantén pulsada Mayús mientras la arrastras. Sin la tecla no se ilumina ningún hueco.

![Con la tecla Mayús pulsada, una ventana suelta se arrastra al hueco libre y toma forma de L](docs/mayus.gif)

### Elegir el hueco desde el botón de maximizar

Deja el ratón encima del botón y pulsa en el dibujo el hueco que quieras.

![Al dejar el ratón en el botón de maximizar sale un dibujo con los huecos, y al pulsar uno la ventana se coloca](docs/maximizar.gif)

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

## Compilar

Hace falta el SDK de .NET 10 y, para el instalador, Inno Setup 6.

```powershell
.\crear-instalador.ps1   # deja salida\HyperWindows-Instalador.exe
```

## Pruebas

La geometría se prueba sin abrir ventanas: `dotnet run --project pruebas/geometria -c Release`. Para probar sin tocar el escritorio, ver `pruebas/oculto.py`.

Las demás mueven el ratón y abren ventanas en el monitor secundario, así que hay que dejar el PC quieto mientras duran.

```powershell
$env:RATON = 1   # sin esto no arrancan
dotnet build pruebas -c Release -o pruebas/bin/p
$exe = "$PWD\publicado\HyperWindows.exe"
pruebas\bin\p\Pruebas.exe $exe EnL
pruebas\bin\p\Pruebas.exe $exe Molinete
$env:ESQ = 1; pruebas\bin\p\Pruebas.exe $exe EnL   # la central en cualquier sitio de la pantalla
$env:ESQ = 2; pruebas\bin\p\Pruebas.exe $exe EnL   # arrastrar a los huecos
pruebas\instalador.ps1                             # instalar, actualizar y desinstalar
```

## Animaciones del README

Si cambia la miniatura del tutorial, hay que volver a sacarlas. Se graban en un escritorio oculto y hace falta Python con Pillow.

```powershell
dotnet build pruebas/animaciones -c Release -o pruebas/bin/animaciones
python pruebas/oculto.py pruebas/bin/animaciones.txt pruebas/bin/animaciones/Animaciones.exe pruebas/bin/cuadros
python pruebas/animaciones/gif.py pruebas/bin/cuadros docs
```

## Código

| Archivo | Contenido |
| --- | --- |
| `src/Distribucion.cs` | Geometría: qué rectángulo le toca a cada ventana |
| `src/Motor.cs` | Sigue los movimientos de las ventanas y las coloca |
| `src/Guia.cs`, `PanelAcople.cs`, `Tirador.cs`, `Fondo.cs` | Hueco iluminado, panel de maximizar, barra para redimensionar y contorno |
| `src/Terminal/`, `src/web/` | Terminal propia y capa que recoloca el texto de Windows Terminal |
| `src/Ajustes/` | Ventana de ajustes y tutorial |
| `pruebas/animaciones/` | Saca los GIF de `docs/` con el mismo dibujo del tutorial |

## Publicar una versión

Cambia `<Version>` en `src/HyperWindows.csproj`, escribe las novedades en `NOTAS.md` y sube la etiqueta. GitHub compila el instalador y lo pone en Releases.

```powershell
git tag v1.0.1
git push origin main v1.0.1
```

Creado por [App Vinaròs](https://appvinaros.com).
