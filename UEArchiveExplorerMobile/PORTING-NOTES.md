# Estado del port Android

## Implementado en la 0.3.0 preview
- Importar contenedores, paquetes y archivos auxiliares Unreal.
- Seleccionar UE 4.27 / UE 5.0–5.6.
- Cargar un mapa .usmap y una clave AES con GUID opcional.
- Listar y buscar paquetes detectados.
- Abrir paquetes y listar exports.
- Mostrar metadatos y propiedades públicas.
- Exportar texturas a PNG y mallas compatibles a GLB.
- Exportar animaciones compatibles a UEFormat.
- Exportar un objeto o hasta 100 objetos compatibles de un paquete.
- Limpiar importaciones y exportaciones desde la interfaz.
- Previsualizar PNG, compartir resultados y abrir modelos GLB.
- Visor estático con transformaciones de nodos, materiales sencillos, texturas incrustadas, rotación y zoom.
- Branding de aplicación y workflow que conserva solo el APK firmado.

## Pendiente para una versión estable
1. Probar con archivos reales de GALVÁN: versión exacta, PAK/IoStore, mapas, claves, GUID y códecs.
2. Admitir varias claves AES y GUIDs por proyecto.
3. Confirmar y resolver la compresión Oodle en Android.
4. Añadir vista de jerarquía/esqueleto y reproducción de animaciones.
5. Ampliar soporte de materiales complejos, texturas externas, morph targets y formatos glTF especiales.
6. Añadir cancelación y progreso detallado de exportaciones por lote.
7. Probar modelos pesados y liberar memoria GPU al cerrar el visor.
8. Validar el APK en teléfonos Android reales y documentar errores con archivos de ejemplo no protegidos.

## Restricciones
FModel de escritorio usa WPF y su visor no se puede transportar directamente a Android. Esta app usa MAUI y un visor WebGL2 propio. No elimina cifrado ni busca claves: archivos protegidos requieren claves válidas proporcionadas por el usuario. La compatibilidad de Oodle y de determinados formatos depende de soporte nativo.
