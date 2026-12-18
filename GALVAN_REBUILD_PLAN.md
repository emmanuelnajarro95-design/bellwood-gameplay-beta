# Plan de reconstrucción — GALVAN 0.19 (Unity)

Rama de trabajo: `galvan-unity-rebuild`

La meta es reconstruir las mecánicas observables a partir de referencias y recursos utilizables legalmente. No hay código fuente ni proyecto original de GALVAN 0.19 en este repositorio; no se presenta como copia oficial.

## Base implementada

- Unity 2022.3.62f1 para Android ARM64.
- Control de tercera persona, cámara de seguimiento y controles táctiles.
- Pantalla inicial, opciones básicas y pausa.
- Escena urbana provisional generada por Editor.
- Selector del Omnitrix preparado para cargar seis prefabs desde `Assets/Resources/AlienForms/`.
- Workflow GitHub Actions para generar un APK mediante GameCI.

## Fases de desarrollo

1. **Base jugable:** completar pruebas de movimiento, cámara, menú, controles y pipeline de APK.
2. **Personajes:** modelo final de Ben, rigs, animaciones y transformaciones con prefabs autorizados.
3. **Mundo:** blockout de Bellwood, edificios, interiores, calles, navegación y puntos de interés.
4. **Contenido:** aliens, habilidades, NPCs, vehículos, misiones, coleccionables, audio y efectos, cotejados con referencias.
5. **Pulido Android:** optimización, calidad visual, rendimiento, memoria y pruebas en dispositivo.

## Faltantes importantes

- No hay todavía modelos definitivos de Ben ni alienígenas.
- La escena urbana actual es una zona de prueba, no un mapa fiel.
- El selector del Omnitrix no transforma hasta que se incorporen los prefabs.
- No hay sistema final de poderes, NPCs, vehículos ni misiones.
- Unity Editor y Play Mode no se han ejecutado desde este entorno.
- No hay un APK generado ni probado.

## Compilación

El workflow está en `.github/workflows/build-android.yml`. Requiere los secretos privados de Unity en GitHub Actions: `UNITY_LICENSE`, `UNITY_EMAIL` y `UNITY_PASSWORD`. No se deben compartir por chat ni subir al repositorio.

Consulta `CLOUD_BUILD.md` para lanzar la compilación y ver los requisitos.
