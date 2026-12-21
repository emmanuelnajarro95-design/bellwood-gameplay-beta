# Hoja de ruta y estado

## Implementado en la preview 0.2
- Importación de contenedores y paquetes Unreal desde el selector de Android.
- Selección manual de UE 4.27 / UE 5.0–5.6.
- Carga automática de un archivo `.usmap` importado.
- Campo de clave AES proporcionada por el usuario (un GUID por defecto).
- Lectura de índice y búsqueda por ruta.
- Apertura de paquetes y listado de exports.
- Inspección inicial de propiedades públicas.
- Exportación mediante CUE4Parse-Conversion:
  - Texturas compatibles a PNG.
  - Mallas estáticas y esqueléticas compatibles a GLB.
  - Animaciones compatibles a UEFormat.
- Vista previa PNG y compartir archivos.
- Visor WebGL2 experimental para geometría estática de GLB.

## Próximos pasos
1. Probar con contenedores reales de GALVÁN y confirmar UE version, cifrado, claves y códecs.
2. Añadir configuración de GUID para varias claves AES.
3. Mejorar memoria y rendimiento para archivos y modelos grandes.
4. Renderizar materiales y texturas en el visor 3D.
5. Añadir jerarquía de escena, transformaciones, esqueleto y controles de animación.
6. Mejorar exportación por lotes, carpetas, progreso y recuperación de errores.
7. Verificar Oodle en Android o implementar una ruta de compatibilidad legal/técnica.
8. Añadir vista de metadatos y filtrado por clase (Texture, StaticMesh, SkeletalMesh, Animation, Material, etc.).

## Límites técnicos
FModel de escritorio usa WPF y su visor no es reutilizable directamente en Android. Esta app tiene UI MAUI y un visor WebGL2 nuevo. No intenta saltarse cifrado: los contenedores protegidos requieren las claves válidas autorizadas por el usuario. Los formatos no compatibles pueden fallar en CUE4Parse o en los exportadores.
