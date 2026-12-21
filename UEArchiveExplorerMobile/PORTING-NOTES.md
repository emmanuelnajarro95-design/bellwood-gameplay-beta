# Hoja de ruta

## Fase 1 — Lector Android
- Selector de archivos .pak, .utoc, .ucas, .sig, .uasset, .umap y .uproject.
- Copia por streams al almacenamiento privado.
- Selección de EGame.
- Listado de rutas de paquetes.

## Fase 2 — Compatibilidad GALVÁN
- Identificar la versión exacta de Unreal Engine.
- Probar el conjunto PAK o IoStore (UTOC + UCAS).
- Comprobar si los contenedores están cifrados y qué configuración de claves requiere el juego.
- Verificar códecs de compresión en Android, especialmente Oodle.

## Fase 3 — Inspección y exportación
- Búsqueda de paquetes.
- Metadatos y vista de objetos.
- Exportación de mallas estáticas/esqueléticas, texturas y animaciones cuando el formato sea compatible.

## Fase 4 — Visor 3D móvil
- Sustituir Snooper/OpenGL 4.6 por un renderizador compatible con Android (OpenGL ES o Vulkan).
- Órbita, zoom, desplazamiento, materiales, texturas, esqueleto y animaciones.

## Restricción principal
FModel de escritorio está configurado para Windows/WPF. CUE4Parse es la parte reutilizable como biblioteca .NET; la interfaz y el visor se tienen que sustituir para Android.
