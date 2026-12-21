# UE Archive Explorer Mobile

Herramienta Android para inspeccionar archivos de Unreal Engine 4 y 5 directamente desde el teléfono. Interfaz .NET MAUI; lectura y conversión mediante CUE4Parse y CUE4Parse-Conversion.

## Versión 0.6.0 diagnostic

### Incluido
- Explorador interno del teléfono con selección múltiple, filtro de formatos compatibles y accesos a carpetas comunes.\n- Importación que conserva las subcarpetas originales para evitar colisiones y mantener juntos los archivos PAK/IoStore relacionados.\n- Montaje explícito de contenedores sin cifrar y montaje de los contenedores para los que el usuario aporta una clave AES válida.
- Diagnóstico de IoStore: estado de cada UTOC/PAK, contenedores registrados, GUID AES requeridos, tamaños de los archivos y errores de lectura del UTOC/UCAS.
- Detección automática del GUID AES cuando solo se ha encontrado uno y el usuario introduce su clave autorizada.\n- Diagnóstico de archivos importados, contenedores montados y paquetes indexados.\n- Importación de archivos PAK, UTOC, UCAS, SIG, UASSET, UMAP, UEXP, UBULK, UPTNL, TFC, UPROJECT, USMAP, INI y archivos auxiliares admitidos.
- Selector de versiones UE 4.27 y UE 5.0–5.6.
- Soporte de un mapa .usmap importado.
- Clave AES opcional y GUID del contenedor opcional.
- Resumen de espacio usado y botones separados para vaciar importaciones y exportaciones.
- Exploración del índice de paquetes y búsqueda por ruta.
- Apertura de paquetes y lista de objetos/exports.
- Inspección de propiedades públicas y metadatos disponibles.
- Exportación individual y por lote (hasta 100 objetos compatibles por operación).
- Texturas compatibles a PNG.
- Mallas estáticas y esqueléticas compatibles a GLB.
- Animaciones compatibles a UEFormat.
- Vista previa PNG, compartir archivos y visor GLB Android.
- Visor 3D con transformaciones de nodos, color base, texturas incrustadas, órbita y zoom.
- Icono, pantalla inicial y una sola salida APK firmada en el workflow de GitHub Actions.

## Límites actuales
- La compatibilidad con GALVÁN no está confirmada hasta probar archivos reales del juego y su versión exacta de Unreal Engine. La versión 0.6.0 añade diagnóstico para identificar si el UTOC se puede abrir, si encuentra el UCAS compañero o si el contenedor exige una clave autorizada.
- Se admite una clave AES y un GUID por montaje. Algunos juegos pueden necesitar varias claves y GUID distintos; la versión diagnóstica muestra los GUID que el propio contenedor declara, pero no obtiene ni elude claves.
- El visor 3D está pensado para GLB con geometría estática. No reproduce animaciones ni poses del esqueleto; formatos especiales de malla pueden no mostrarse.
- Las texturas externas de archivos glTF separados no se cargan en el visor; preferir GLB con texturas incrustadas.
- La exportación de CUE4Parse depende de que el recurso esté soportado y de que se disponga de los archivos auxiliares necesarios.
- Oodle en Android sigue sin estar validado. Un índice puede montarse y aun así algunos paquetes comprimidos no abrirse.
- El listado visual se limita a 1,500 resultados por búsqueda; la exportación por lote tiene un límite de 100 objetos.
- Los archivos se guardan en el almacenamiento privado de la app, conservando su estructura de carpetas. Compartir el último archivo exportado permite enviarlo a otra app o gestor de archivos.
- La compilación produce APK ARM64. El APK no es una versión publicada en Google Play.

## Compilar
El workflow `.github/workflows/build-ue-archive-explorer.yml` genera el APK ARM64 firmado con GitHub Actions. Se ejecuta manualmente desde Actions o automáticamente cuando se cambia esta carpeta.

## Base técnica y licencias
No es un port directo de FModel de escritorio. Es una app MAUI independiente que reutiliza la biblioteca CUE4Parse.
- CUE4Parse: https://github.com/FabianFG/CUE4Parse (Apache-2.0).
- FModel: https://github.com/4sval/FModel (GPL-3.0).
- Snooper: https://github.com/FModel/Snooper.

Usa únicamente archivos que tengas derecho a inspeccionar y claves que estés autorizado a usar.
