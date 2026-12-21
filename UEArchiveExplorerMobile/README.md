# UE Archive Explorer Mobile

Aplicación Android independiente para explorar archivos de Unreal Engine 4 y 5. La interfaz está hecha con .NET MAUI y el análisis/exportación se apoya en CUE4Parse y CUE4Parse-Conversion.

## Funciones incluidas en la versión 0.2 preview

- Importar archivos relacionados: `.pak`, `.utoc`, `.ucas`, `.sig`, `.uasset`, `.umap`, `.uproject` y `.usmap`.
- Elegir una versión de Unreal Engine (UE 4.27 y UE 5.0–5.6).
- Cargar un mapa `.usmap` local antes de montar los archivos.
- Campo opcional para una clave AES que el usuario ya tenga autorización para usar.
- Montar el índice y buscar rutas de paquetes.
- Abrir paquetes y enumerar sus objetos.
- Inspeccionar propiedades/metadatos legibles de un objeto.
- Exportar texturas compatibles a PNG.
- Exportar mallas estáticas/esqueléticas compatibles a glTF 2.0 binario (GLB).
- Exportar animaciones compatibles a UEFormat.
- Mostrar una previsualización PNG y compartir archivos exportados.
- Visor 3D Android experimental para geometría estática dentro de GLB, con rotación y zoom.

## Límites conocidos

- No se ha validado todavía con un archivo real del juego GALVÁN: la compatibilidad depende de la versión exacta, los contenedores y cómo estén cocinados los recursos.
- El visor GLB es preliminar: muestra geometría, pero aún no presenta correctamente materiales/texturas, jerarquías completas, esqueletos ni reproducción de animaciones.
- Las animaciones se exportan como UEFormat; todavía no hay reproductor de animaciones en la aplicación.
- El campo AES usa una clave proporcionada por el usuario y un GUID por defecto; algunos juegos/archivos pueden exigir GUID de clave específicos o varias claves.
- Los archivos protegidos necesitan claves válidas y autorizadas. La app no obtiene claves ni evita mecanismos de acceso.
- La compresión Oodle en Android no está confirmada. Algunos paquetes pueden fallar aunque el índice se monte.
- Los formatos, objetos o propiedades no compatibles se mostrarán como error de lectura/exportación.
- Los archivos importados y exportados se guardan dentro del almacenamiento privado de la aplicación.

## Compilar

El workflow `.github/workflows/build-ue-archive-explorer.yml` genera un APK ARM64 mediante GitHub Actions. El workflow puede ejecutarse manualmente desde Actions o se activa al modificar esta carpeta.

## Base técnica y licencias

No es un port directo del FModel de escritorio (WPF). Es una aplicación Android independiente que reutiliza CUE4Parse como biblioteca de lectura y conversión.

- CUE4Parse: https://github.com/FabianFG/CUE4Parse
- FModel: https://github.com/4sval/FModel
- Snooper: https://github.com/FModel/Snooper

CUE4Parse usa Apache-2.0 y FModel GPL-3.0. Revisa las licencias de dependencias y activos antes de redistribuir. Utiliza únicamente archivos que tengas derecho a inspeccionar.
