# Continuar NexusDesk Desktop 0.3.0

**Estado al 14 de diciembre de 2026 · Código fuente, sin compilar**

La solicitud más reciente es conservar la experiencia de escritorio, dejar el proyecto sin compilar y explicar el trabajo pendiente. Esta entrega contiene código y pruebas preparadas. Todavía no existe un ejecutable verificado de la versión 0.3.0.

[Repositorio privado](https://github.com/TitoJLMD/NexusDesk) · [Rama desktop-0.3-sin-compilar](https://github.com/TitoJLMD/NexusDesk/tree/desktop-0.3-sin-compilar) · [Base de la versión 0.2](https://github.com/TitoJLMD/NexusDesk/commit/d94af0d23bfcb07e0d2a18fbe9fe39f35ebec133)

## Qué recibes

Una aplicación de escritorio para Windows x64 en C# 5 y WPF. Se diseñó para abrirse a pantalla completa en una sesión de Windows a la que ya tienes acceso. Se puede volver a ventana con F11 y salir desde la barra inferior. Windows mantiene su propio escritorio. Las aplicaciones externas siguen siendo ventanas de Windows.

| Área | Implementación en el código | Qué falta verificar |
| --- | --- | --- |
| Escritorio | Iconos, arrastre a una cuadrícula, menú contextual, reloj y calendario | Posiciones al reiniciar, cambiar de perfil y redimensionar |
| Inicio y barra inferior | Búsqueda, accesos del perfil y botones de las herramientas | Ratón, teclado, foco y ventanas minimizadas |
| Ventanas | Movimiento, tamaño, minimizar, maximizar, restaurar, cerrar y mostrar escritorio | Límites, escalas de pantalla y comportamiento con varias ventanas |
| Archivos | Unidades locales, carpetas, filtro, historial, creación de carpetas y copia sin sobrescribir | Permisos, rutas largas, discos extraíbles y carpetas grandes |
| Personalización | Tres paisajes integrados, foto local por perfil y reloj opcional | Imágenes grandes, archivo ausente y traslado a otro equipo |
| Notas | Editor, guardado local y aviso ante cambios pendientes | Cierre con cambios y recuperación después de reiniciar |
| Panel anterior | Aplicaciones, perfiles, copias, diagnóstico y preferencias | Compatibilidad con una copia de datos de la 0.2 |
| Entrega | Recursos, icono, guía, créditos y licencia integrados en la definición de compilación | Producir un EXE x64 y validarlo en una carpeta vacía cuando se solicite |

## Qué se comprobó y qué sigue pendiente

Se revisó la sintaxis de los archivos C# y PowerShell y se comprobó la estructura XML del XAML y del manifiesto. Esta revisión no comprueba la resolución de tipos, la carga de WPF, el aspecto visual ni la ejecución. Las 35 pruebas superadas anteriormente corresponden a la versión 0.2.

1. Mantén la rama separada. Revisa los cambios de `src/Program.cs`, `src/Workspace.cs`, `src/DeskBar.cs`, `src/DesktopIcons.cs`, `src/Horizon.cs` y `src/FileDesk.cs`. La primera comprobación pendiente es que la ventana principal pueda alojar y reabrir el panel anterior sin perder los controles.
2. Mientras se mantenga la instrucción de dejar el proyecto sin compilar, evita ejecutar el script de construcción, las pruebas de ejecución o GitHub Actions. La rama `main` tiene un flujo automático para cada envío. Fusionar ahí activaría la compilación.
3. Cuando el propietario solicite compilar, usa Windows 10 u 11 de 64 bits, .NET Framework 4.8 o posterior y una sesión interactiva. Ejecuta el comando siguiente desde la raíz del código. El script usa el compilador de Framework64 y no necesita NuGet.

```powershell
.\build.ps1 -Test -Package
```

4. Revisa la salida de las pruebas de `tests/Suite.cs` y las capturas de escritorio, Inicio y ventanas en `build`. Corrige los errores antes de considerar la entrega lista. Comprueba también 1366 × 768 y 1920 × 1080, escalas de 100 %, 125 % y 150 %, y una ventana de 805 × 550.
5. Copia solo el futuro `build\NexusDesk.exe` a una carpeta vacía de escritura. Confirma que se inicia sin archivos auxiliares, muestra la guía y la licencia sin conexión, guarda cambios, se cierra y conserva los datos al reabrir. Comprueba que los programas abiertos con Windows permanecen intactos.
6. Prueba la migración con copias de los perfiles. Protege los datos originales de la 0.2. Los archivos JSON guardan preferencias y referencias a imágenes. Copia la carpeta `Datos` completa para trasladar notas y fotos. Las rutas de programas son absolutas.
7. Una vez validado, verifica las huellas de integridad y decide cómo distribuirlo. No se ha firmado el programa, publicado una descarga web ni creado una versión pública.

## Límites y decisiones

- La barra controla las ventanas internas. Para cambiar entre programas externos se utiliza la barra de Windows o Alt + Tab.
- El explorador limita cada vista a 300 resultados y examina hasta 5001 entradas visibles de la carpeta. Para el resto de operaciones permite abrir la carpeta en el Explorador de Windows.
- Las notas son compartidas por los perfiles de la misma instalación. No constituyen cuentas de usuario independientes. Los perfiles, rutas, registros, notas y fotos deben quedar fuera de Git.
- El EXE previsto usa .NET Framework y crea una carpeta local para datos. El actualizador admite paquetes manuales con verificación SHA-256. No hay servicio de descargas o actualizaciones remotas.
- El proyecto deriva parcialmente de SalsaNOW. Conserva la licencia PolyForm Noncommercial 1.0.0 y los créditos del proyecto original.

## Funciones que no voy a implementar

El alcance es un escritorio dentro de una sesión autorizada de Windows. Quedan excluidos el acceso no autorizado al escritorio de GeForce NOW, la sustitución de un juego aprobado por otro programa, la intervención en Steam o en los procesos de la sesión para sortear controles y la interferencia con sistemas antitrampas. No hay integración verificada con GTA VI, XSEmu ni Vodka. Estas exclusiones no son tareas técnicas para completar la versión.

## Texto para retomar el trabajo en otro chat

> Continúa NexusDesk Desktop 0.3.0 desde la rama privada desktop-0.3-sin-compilar. Lee CONTINUAR_NEXUSDESK.md, README.md y el estado real de Git. Conserva el escritorio a pantalla completa, Inicio, barra de tareas, ventanas, explorador, notas y personalización. Revisa primero el alojamiento y la reapertura del panel anterior y la preservación de perfiles. Mantén el código sin compilar hasta que te pida expresamente una compilación. No actives GitHub Actions ni publiques archivos mientras tanto. Informa por separado qué has revisado, qué has probado en ejecución y qué sigue pendiente. Limita el trabajo a equipos y escritorios de Windows donde tenga autorización.
