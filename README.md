# NexusDesk Desktop 0.3.0

**Rama de desarrollo · Windows x64 · Fuentes sin compilar**

La primera pantalla es un escritorio de aplicación con Inicio, barra inferior, accesos, ventanas internas y explorador. El panel de la versión 0.2 sigue disponible desde Aplicaciones. La sesión de Windows y los procesos de terceros conservan su funcionamiento habitual.

Consulta [la guía de continuidad](CONTINUAR_NEXUSDESK.md) para conocer lo implementado, las verificaciones pendientes y las instrucciones de construcción futura. El último pedido fue dejar las fuentes sin compilar. La rama de desarrollo no activa el flujo automático destinado a `main`.

## Uso previsto

La opción de pantalla completa se activa al iniciar. Pulsa F11 para volver a ventana. Abre el menú Inicio con el símbolo de NexusDesk o con Ctrl + Espacio. El botón de salida está a la derecha de la barra inferior. La [guía de usuario](LEEME.txt) describe los accesos y la ubicación de los datos.

## Organización

| Archivos | Responsabilidad |
| --- | --- |
| src/Program.cs, src/app.manifest | Entrada de la aplicación, usuario actual, instancia única y registro local |
| src/Workspace.cs | Escritorio, composición del panel, capas y ciclo de vida de las ventanas internas |
| src/DeskBar.cs | Inicio, búsqueda, reloj, calendario, barra de tareas y menú contextual |
| src/DesktopIcons.cs, src/Horizon.cs | Iconos, posición, fondos vectoriales y fotografía local |
| src/FileDesk.cs | Navegador de archivos y notas locales |
| src/Main.xaml, src/Shell.cs, src/Scenery.cs | Estilos y panel de administración reutilizado de la versión 0.2 |
| src/Library.cs, src/JumpIntoAction.cs | Favoritos, historial y apertura de programas seleccionados |
| src/Profiles.cs, src/Pages.cs | Persistencia de ajustes, perfiles, copias y recuperación |
| src/Health.cs | Diagnóstico y actualización manual en una ubicación nueva |
| tools/Icon.ps1, build.ps1 | Icono, recursos, compilación x64 y empaquetado |
| tests/Example.cs, tests/Suite.cs | Programa de ejemplo y pruebas para ejecutar en el futuro |

## Datos

La instalación escribe en `Datos` junto a la aplicación. Se mantienen hasta diez copias automáticas de los perfiles, además de las copias manuales. Las notas de la instalación y las fotografías locales se guardan aparte. Para trasladar todo, conserva la carpeta completa. Los accesos son rutas absolutas. Revisa las rutas en el equipo de destino. Nunca subas tus datos personales al repositorio.

## Distribución prevista

La configuración prepara un único ejecutable para Windows x64 con .NET Framework 4.8, con licencia, créditos y guía integrados. El ZIP es una opción adicional para actualización manual. La verificación por huella requiere una fuente confiable para el SHA-256. El programa no está firmado.

[Créditos](CREDITOS.md) y [licencia PolyForm Noncommercial 1.0.0](LICENSE). Esta aplicación independiente funciona dentro de una sesión de Windows autorizada. No administra ni desbloquea servicios de terceros.
