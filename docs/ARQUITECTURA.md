# Arquitectura

HyperWindows vigila las ventanas del escritorio y, cuando hay una en el centro con otras alrededor, forma un **grupo**: la del centro es la **central** y las demás se colocan en las cuatro esquinas, recortadas en L o repartidas en molinete o columnas.

## Dos proyectos

```mermaid
flowchart LR
    subgraph App["src/HyperWindows (Windows)"]
        Main["Main.cs<br/>línea de órdenes"] --> Comp["Composicion.cs<br/>contenedor de dependencias"]
        Comp --> Prog["Programa<br/>bandeja, atajos, ajustes"]
        Win32["Plataforma/<br/>VentanasWin32, EventosWin32,<br/>PantallasWinForms…"]
        UI["Guia, PanelAcople, Tirador,<br/>Fondo, Ajustes (WPF)"]
        Term["Terminal/<br/>ConPTY + WebView2"]
    end
    subgraph Nucleo["src/HyperWindows.Nucleo (sin Windows)"]
        Geo["Geometria/<br/>Distribucion, Encaje,<br/>ContornoEnL…"]
        Bordes["Bordes/<br/>Marcos, Cinta, Tinta"]
        Grupos["Grupos/<br/>Motor, Detector, Revisor,<br/>Colocador, Acciones…"]
        Conf["Configuracion/<br/>Ajustes, Almacen, Arranque"]
        Abs["Plataforma/Abstracciones.cs<br/>IVentanas, IPantallas, IReloj…"]
    end
    Win32 -. implementa .-> Abs
    UI -. implementa .-> Grupos
    Grupos --> Abs
    Grupos --> Geo
    Comp --> Grupos
```

| Proyecto | Responsabilidad | Depende de |
| --- | --- | --- |
| `HyperWindows.Nucleo` | Qué hay que hacer: dónde va cada ventana, cuándo se forma o se deshace un grupo, cómo se guardan los ajustes. | Solo de .NET (`net10.0`). |
| `HyperWindows` | Cómo se hace en Windows: llamadas a Win32, ganchos de eventos, ventanas flotantes, bandeja, ajustes y terminal. | Del núcleo, WinForms, WPF y WebView2. |

El núcleo no sabe que existe Windows: pide lo que necesita por interfaces (`IVentanas`, `IOrdenVentanas`, `IFormas`, `IPantallas`, `IEventosVentanas`, `IReloj`, `ITemporizador`, `IFabricaFondos`, `IEspejos`, `IAvisos`, `IArchivos`, `IRegistroUsuario`…). Por eso se prueba entero contra un escritorio simulado en memoria (`pruebas/unitarias/.../Falsos/Escritorio.cs`), sin abrir ninguna ventana.

## Piezas del motor de grupos

| Pieza | Qué hace |
| --- | --- |
| `Motor` | Recibe los eventos de Windows (ventana movida, minimizada, en primer plano…) y decide qué revisar. Es lo único que escucha al sistema. |
| `Detector` | Descubre grupos nuevos: una ventana en el centro con otras alrededor. |
| `Revisor` | Revisa un grupo formado: si la central se ha ido, si una vecina se ha movido de hueco o ha salido del grupo. |
| `Colocador` | Calcula el sitio de cada ventana y la mueve. Crea, coloca, suelta y olvida grupos. |
| `Capas` | El orden de apilado: la central encima, el contorno de fondo y qué ventanas están en su sitio. |
| `Cortes` | El recorte en L de las vecinas y el espejo de texto de Windows Terminal. |
| `Acciones` | Lo que pide el usuario a mano: el atajo de centrar, el panel del botón de maximizar, elegir distribución y el tirador. |
| `Vecindario` | Qué ventanas se ven de verdad alrededor de una central (muestreo en rejilla de 10 × 10). |
| `EstadoGrupos` / `Planificador` | El estado compartido (grupos, ventanas tocadas, pausa) y cuándo volver a mirar. |

La geometría está aparte, en funciones puras: `Distribucion` (la región de cada esquina en cada modo), `Formas` (qué esquinas vacías se queda cada vecina cuando hay menos de cuatro), `Distribuciones` (qué formas hay para cada número de ventanas y cómo se adapta la elegida cuando hay menos), `Encaje` (reparto de ventanas que no pueden encogerse), `ContornoEnL`, `Estiramiento` y `Rectangulos`.

El contorno de las ventanas está en `Bordes/`, también sin Windows: `Marcos` decide por dónde va el de cada una, `Cinta` lo divide en lados y esquinas, y `Tinta` da color a cada píxel según el dibujo, el patrón y el momento de la animación. `PintorBordes` lo copia a la pantalla, igual en el escritorio que en la vista previa de los ajustes.

## Principios

- **Responsabilidad única**: cada clase hace una cosa; el antiguo `Motor` de más de mil líneas se partió en las piezas de arriba.
- **Abierto/cerrado e inversión de dependencias**: el núcleo depende de interfaces; para otra plataforma bastaría con implementarlas.
- **Segregación de interfaces**: las interfaces son pequeñas y por uso. Por ejemplo, `IConsultaGrupos` solo lee, `IAccionesGrupos` solo actúa, `IOrdenVentanas` solo cambia el apilado y `IFormas` solo recorta.
- **Sustitución de Liskov**: los falsos de las pruebas cumplen los mismos contratos que las implementaciones de Win32, y las pruebas de integración lo confirman.
- **Inyección de dependencias**: todo se recibe por el constructor y se monta en un único sitio, `Composicion.cs`, con `Microsoft.Extensions.DependencyInjection`. El contenedor valida al arrancar que no falta ninguna pieza (`ValidateOnBuild`) y libera los recursos en orden inverso al cerrar.

## Robustez

- **Ventanas que no se tocan**: las de programas con más permisos (Windows no deja moverlas), las que no se redimensionan, los diálogos, las de herramientas, las de otro escritorio virtual y las que el usuario excluye.
- **Errores**: un fallo en el gancho de eventos o en una ventana concreta se anota en `%LOCALAPPDATA%\HyperWindows\registro.log` (que rota a los 256 KB) y el programa sigue. Los fallos no previstos de toda la aplicación también se anotan antes de cerrarla.
- **Ajustes**: un archivo dañado no impide arrancar: se usan los valores por defecto.

## La terminal

`--terminal` abre una terminal propia: el programa corre en una pseudoconsola (ConPTY) y el texto se pinta en un WebView2 que sabe rodear la ventana central. Para Windows Terminal, otro proceso (`--espejo`) lee el texto de su consola y lo pinta encima, recolocado. El reparto del texto está en `src/HyperWindows/web/flujo.js` y tiene sus propias pruebas.

## Arranque

`Main.cs` interpreta la línea de órdenes (`LineaDeOrdenes`, en el núcleo y probada) y elige: abrir el programa, cerrarlo, abrir la terminal o hacer de espejo. Un mutex impide abrirlo dos veces; la segunda instancia avisa a la primera para que muestre los ajustes.
