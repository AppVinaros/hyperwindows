# Seguridad

## Versiones con soporte

Solo la última versión publicada en [Releases](https://github.com/AppVinaros/hyperwindows/releases/latest) recibe correcciones.

## Avisar de una vulnerabilidad

No la publiques. Usa el aviso privado de GitHub: pestaña **Security → Report a vulnerability** de este repositorio. Indica la versión, qué ocurre y cómo reproducirlo.

Se responde lo antes posible y, si se confirma, se publica una versión corregida y se reconoce el aviso en las notas, si quieres.

## Qué hace el programa y qué no

- Funciona solo con los permisos del usuario: no pide ser administrador ni instala servicios.
- Solo se conecta a internet para preguntar a la API de GitHub cuál es la última versión (al arrancar, una vez al día y al pulsar «Comprobar actualizaciones»). No envía ningún dato del usuario y se puede apagar.
- Al actualizar, descarga el instalador solo de las versiones de este repositorio y comprueba su huella SHA-256 con la que publica GitHub antes de abrirlo. Si no coincide, lo borra.
- Guarda los ajustes y un registro de errores en `%LOCALAPPDATA%\HyperWindows`.
- Mueve y recorta ventanas de otros programas con las funciones públicas de Windows. No inyecta código en ellos: el texto de Windows Terminal se lee con las funciones de consola de Windows desde un proceso aparte.
- No toca ventanas de programas que se ejecutan con más permisos.
