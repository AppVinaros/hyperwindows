# HyperWindows

Adapta las ventanas de detrás a la que pones en el centro. Para Windows 11. Creado por [App Vinaròs](https://appvinaros.com).

Con una ventana en cada esquina y otra en el centro, las cuatro de detrás toman forma de L alrededor de la central. También hay otras dos distribuciones: molinete y columnas.

## Uso

| Gesto | Qué hace |
| --- | --- |
| Arrastrar una ventana del grupo | Se ilumina el hueco donde va a caer; si está ocupado, se cambian el sitio |
| Mayús + arrastrar | Mete en la distribución una ventana que no estaba |
| Ctrl + arrastrar | La deja justo donde la sueltes |
| Ratón sobre el botón de maximizar | Muestra los huecos para elegir uno |
| Ctrl+Alt+C | Centra o suelta la ventana activa |
| Ctrl+Alt+D | Pasa a la siguiente distribución |

El tutorial sale la primera vez que se abre. Los ajustes están en el icono junto al reloj.

## Qué hace con cada aplicación

- **Windows Terminal y la terminal propia**: el texto rodea a la ventana central. En Windows Terminal se ve con 16 colores y no funciona con paneles divididos.
- **Chrome, Brave, Spotify y similares**: se doblan en L. La parte que queda junto a la central se ve más estrecha, pero entera, y responde al ratón.
- **El resto** (Explorador, correo…): se corta en L; lo que cae bajo la central no se ve. En los ajustes se puede dejar en rectángulo.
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

## Código

| Archivo | Contenido |
| --- | --- |
| `src/Distribucion.cs` | Geometría: qué rectángulo le toca a cada ventana |
| `src/Motor.cs` | Sigue los movimientos de las ventanas y las coloca |
| `src/Guia.cs`, `PanelAcople.cs`, `Tirador.cs`, `Fondo.cs` | Hueco iluminado, panel de maximizar, barra para redimensionar y contorno |
| `src/Terminal/`, `src/web/` | Terminal propia y capa que recoloca el texto de Windows Terminal |
| `src/Ajustes/` | Ventana de ajustes y tutorial |

## Publicar una versión

Cambia `<Version>` en `src/HyperWindows.csproj`, escribe las novedades en `NOTAS.md` y sube la etiqueta. GitHub compila el instalador y lo pone en Releases.

```powershell
git tag v1.0.1
git push origin main v1.0.1
```
