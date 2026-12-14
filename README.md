# NexusDesk

**0.2.0 beta · Windows x64 · Español**

NexusDesk reúne aplicaciones, accesos directos y carpetas en perfiles portátiles. Funciona en equipos y escritorios Windows autorizados. El paquete usa .NET Framework 4.8 y WPF. El gestor trabaja sin conexión y se ejecuta con los permisos del usuario.

## Uso

Descarga el paquete de Windows desde el artefacto de una compilación correcta en Actions. Extrae el ZIP interior completo en una carpeta de escritura. Abre `NexusDesk.exe`. Consulta [la guía](LEEME.txt) para las operaciones de importación y recuperación.

- Arrastra programas, accesos directos o carpetas y usa la estrella para fijarlos.
- Pulsa Ctrl + F para filtrar por nombre o ruta. Ctrl + N abre el selector de programas.
- Crea, duplica o cambia de perfil. El menú de cada acceso permite elegir qué programa se propondrá al abrir NexusDesk.
- Guarda una copia manual, transfiere ajustes por JSON o restaura una de las diez copias automáticas.
- Revisa los accesos rotos en Diagnóstico. Exporta el informe si lo necesitas.
- Elige entre los acentos menta y lavanda. Puedes pedir confirmación antes de abrir cualquier programa.

## Compilar en Windows

Desde PowerShell en esta carpeta, con .NET Framework 4.8 o posterior instalado, ejecuta

```powershell
.\build.ps1 -Test -Package
```

Se usa el compilador de C# 5 de Framework64. No se necesitan paquetes NuGet ni un SDK adicional. El script crea el icono, incrusta la interfaz, genera el ejecutable x64, ejecuta la comprobación de recursos y compila el programa de ejemplo y la batería de pruebas. Para la parte gráfica usa una sesión con WPF disponible. Las pruebas escriben en un directorio temporal y generan capturas locales en `build`. El ZIP final contiene solo los cinco archivos destinados al usuario.

```powershell
Get-FileHash .\build\NexusDesk-0.2.0-win-x64.zip -Algorithm SHA256
.\build\NexusDesk.exe
```

Cada compilación produce su propia huella. Usa la huella del mismo artefacto que descargas. No se incluyen certificados de firma de código.

## Estructura

| Archivo | Función |
| --- | --- |
| src/Program.cs | Inicio, instancia única y registro rotativo local |
| src/JumpIntoAction.cs | Validación y apertura de destinos elegidos |
| src/Profiles.cs | Perfiles, escritura atómica, copias y recuperación |
| src/Main.xaml, Shell.cs y Scenery.cs | Ventana, estilos, navegación e ilustración vectorial |
| src/Library.cs y Pages.cs | Favoritos, búsqueda, controles de perfiles, diagnóstico y ajustes |
| src/Health.cs | Comprobaciones de entorno y preparación de versiones verificadas |
| tests/ | Pruebas de interfaz, proceso de ejemplo, configuración y actualización |
| tools/Icon.ps1 | Construcción del icono propio |
| .github/workflows/windows.yml | Compilación de main y ejecución manual en Windows |

## Datos y límites

Cada instalación crea `Datos/perfiles.json`, `Datos/Copias` y `Datos/NexusDesk.log`. El formato 1 admite 16 perfiles y 150 accesos por perfil con un límite total de 2 MB. Las rutas son absolutas. Las copias pueden contener rutas privadas. No las publiques. El registro refleja solicitudes de apertura y no garantiza que un programa externo haya terminado de cargar.

Las actualizaciones se preparan de forma manual en un directorio nuevo. El gestor comprueba una huella SHA-256 facilitada por el usuario, el contenido permitido, la versión y la arquitectura. Confirma la procedencia del paquete por un canal fiable. Un hash suministrado por un origen no confiable no acredita la identidad del autor. El instalador no lanza la nueva versión. La migración copia los perfiles activos y deja en la carpeta anterior el historial de copias y registros.

Para futuras versiones actualiza AssemblyVersion, AssemblyFileVersion, AssemblyInformationalVersion y Program.Version en Program.cs, la identidad del manifiesto, la versión en Main.xaml y la documentación. Usa una versión en tres partes como 0.2.1. Ejecuta todas las pruebas y conserva la huella que genera ese mismo paquete.

## Origen y licencia

Derivación parcial del código de SalsaNOW con una aplicación WPF independiente. [Créditos y alcance de la adaptación](CREDITOS.md). Uso no comercial bajo [PolyForm Noncommercial 1.0.0](LICENSE). No incorpora los componentes propietarios, la intervención en procesos, el manejo de Steam, el cierre de servicios ni la modificación de restricciones de plataformas externas.
